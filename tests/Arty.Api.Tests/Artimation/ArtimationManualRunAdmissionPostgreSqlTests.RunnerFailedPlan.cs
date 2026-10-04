using System.Data.Common;
using Arty.Api.Data;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_observed_failed_plan_verifies_current_Manual_receipt_and_historical_Connection_then_replays_after_restart(bool legacy) => RunAsync(async (f, ct) =>
    {
        await using var run = await RunnerPostSaveHarness.CreateAsync(f, legacy, false, null, ct);
        var action = await ObserveRunnerFailedPlanAsync(f, run.Service, run.Request, run.Lease, run.Envelope, ct);
        await RetireRunnerFailedPlanAuthorityAsync(f, legacy, ct);
        var completed = await run.Service.CompleteAsync(run.Request, f.Target, run.Lease.JobId, run.Lease.AttemptId, run.Envelope, ct);
        Assert.Equal(ArtimationJobStates.Failed, completed.State);
        var history = await RunnerPostSaveHistoryAsync(f, ct);
        await using (var fresh = f.OpenTenant())
        {
            var job = await fresh.ArtimationJobs.AsNoTracking().SingleAsync(ct);
            var attempt = await fresh.ArtimationJobAttempts.AsNoTracking().SingleAsync(ct);
            var receipt = await fresh.ArtimationRunAdmissions.AsNoTracking().SingleAsync(ct);
            Assert.Equal("Manual", receipt.OperationKind); Assert.Null(receipt.ParentJobId);
            Assert.Equal(2, job.MaxAttempts); Assert.Null(job.NextAttemptAtUtc); Assert.False(attempt.Retryable);
            Assert.Equal(ArtimationAttemptStates.Failed, attempt.State); Assert.Equal(job.CompletedAtUtc, attempt.CompletedAtUtc);
            Assert.Equal(run.BindingId, attempt.WorkloadBindingId); Assert.Equal(run.IdentityFingerprint, attempt.WorkloadIdentityFingerprint);
            Assert.Equal(run.Lease.LeaseToken, attempt.LeaseToken);
            Assert.Equal(action.Request.InvocationId, (await fresh.ArtimationActionInvocations.AsNoTracking().SingleAsync(ct)).Id);
            var transition = Assert.Single(await fresh.ArtimationJobTransitions.Where(v => v.ReasonCode == "dispatch.workflow_failed").ToArrayAsync(ct));
            Assert.Equal(job.CompletedAtUtc, transition.OccurredAtUtc); Assert.Equal(attempt.Id, transition.AttemptId);
            Assert.Equal(run.Lease.RunnerInstanceId, transition.RunnerInstanceId);
            Assert.Equal(2, await fresh.ArtimationInvocationEvents.CountAsync(ct));
        }
        // Every operation opens fresh canonical scopes. The second call verifies persisted
        // microsecond timestamps and exact immutable request/runtime seals rather than tracked rows.
        Assert.Equal(completed, await run.Service.CompleteAsync(run.Request, f.Target,
            run.Lease.JobId, run.Lease.AttemptId, run.Envelope, ct));
        Assert.Equal(history, await RunnerPostSaveHistoryAsync(f, ct));
        Assert.NotNull((await RunnerPostSaveCapacityAsync(f, run.Lease, ct)).ReleasedAtUtc);
        await using var verify = f.OpenTenant();
        Assert.Single(await verify.ArtimationJobAttempts.ToArrayAsync(ct));
        Assert.Single(await verify.ArtimationJobTransitions.Where(v => v.ReasonCode == "dispatch.workflow_failed").ToArrayAsync(ct));
    });

    [Theory]
    [InlineData("grant")]
    [InlineData("registration")]
    public Task PostgreSql_current_authority_revocation_after_failed_settlement_Save_rolls_back_all_history_and_preserves_existing_capacity(string change) => RunAsync(async (f, ct) =>
    {
        var gate = new RunnerFailedPlanSavedGate();
        await using var run = await RunnerPostSaveHarness.CreateAsync(f, true, false, gate, ct);
        await ObserveRunnerFailedPlanAsync(f, run.Service, run.Request, run.Lease, run.Envelope, ct);
        await RetireRunnerFailedPlanAuthorityAsync(f, true, ct);
        var history = await RunnerPostSaveHistoryAsync(f, ct); var capacity = await RunnerPostSaveCapacityAsync(f, run.Lease, ct);
        gate.Armed = true;
        var pending = run.Service.CompleteAsync(run.Request, f.Target, run.Lease.JobId, run.Lease.AttemptId, run.Envelope, ct);
        try
        {
            await AwaitRunnerFailedPlanSavedAsync(gate, pending, ct);
            Assert.True(gate.HadOwnedTransaction); Assert.True(gate.SavedCount > 0);
            Assert.Equal(history, await RunnerPostSaveHistoryAsync(f, ct));
            await using var writer = await f.ControlPlanes.OpenAsync(ct);
            if (change == "grant") (await writer.Db.ThirdPartyAccessGrants.SingleAsync(v => v.Id == f.AccessGrantId, ct)).IsActive = false;
            else (await writer.Db.ArtimationRunnerRegistrations.SingleAsync(ct)).IsEnabled = false;
            await writer.Db.SaveChangesAsync(ct); gate.Release.TrySetResult(true);
            var denied = await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(() => pending);
            Assert.Equal(403, denied.StatusCode);
        }
        finally { gate.Release.TrySetResult(true); if (!pending.IsCompleted) { try { await pending; } catch (ArtimationRunnerWorkloadException) { } } }
        Assert.Equal(1, gate.Calls); Assert.Equal(history, await RunnerPostSaveHistoryAsync(f, ct));
        Assert.Equal(capacity, await RunnerPostSaveCapacityAsync(f, run.Lease, ct));
        await using var fresh = f.OpenTenant();
        Assert.Empty(await fresh.ArtimationJobTransitions.Where(v => v.ReasonCode == "dispatch.workflow_failed").ToArrayAsync(ct));
        Assert.Equal(ArtimationJobStates.Running, (await fresh.ArtimationJobs.AsNoTracking().SingleAsync(ct)).State);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_failed_settlement_physical_commit_fault_is_resolved_by_exact_private_proof_replay_without_new_attempt(bool afterCommit) => RunAsync(async (f, ct) =>
    {
        var fault = new RunnerFailedPlanCommitFault(afterCommit);
        await using var run = await RunnerPostSaveHarness.CreateAsync(f, false, false, fault, ct);
        await ObserveRunnerFailedPlanAsync(f, run.Service, run.Request, run.Lease, run.Envelope, ct);
        await RetireRunnerFailedPlanAuthorityAsync(f, false, ct);
        var history = await RunnerPostSaveHistoryAsync(f, ct); var capacity = await RunnerPostSaveCapacityAsync(f, run.Lease, ct);
        fault.Armed = true;
        await Assert.ThrowsAsync<InvalidOperationException>(() => run.Service.CompleteAsync(run.Request,
            f.Target, run.Lease.JobId, run.Lease.AttemptId, run.Envelope, ct));
        Assert.Equal(1, fault.Calls); Assert.Equal(capacity, await RunnerPostSaveCapacityAsync(f, run.Lease, ct));
        await using (var outside = f.OpenTenant())
        {
            Assert.Equal(afterCommit ? ArtimationJobStates.Failed : ArtimationJobStates.Running,
                (await outside.ArtimationJobs.AsNoTracking().SingleAsync(ct)).State);
            Assert.Equal(afterCommit ? 1 : 0, await outside.ArtimationJobTransitions.CountAsync(v => v.ReasonCode == "dispatch.workflow_failed", ct));
        }
        if (!afterCommit) Assert.Equal(history, await RunnerPostSaveHistoryAsync(f, ct));
        var durable = afterCommit ? await RunnerPostSaveHistoryAsync(f, ct) : null;
        var settled = await run.Service.CompleteAsync(run.Request, f.Target, run.Lease.JobId, run.Lease.AttemptId, run.Envelope, ct);
        Assert.Equal(ArtimationJobStates.Failed, settled.State);
        if (durable is not null) Assert.Equal(durable, await RunnerPostSaveHistoryAsync(f, ct));
        Assert.NotNull((await RunnerPostSaveCapacityAsync(f, run.Lease, ct)).ReleasedAtUtc);
        await using var fresh = f.OpenTenant();
        Assert.Single(await fresh.ArtimationJobAttempts.ToArrayAsync(ct));
        Assert.Single(await fresh.ArtimationJobTransitions.Where(v => v.ReasonCode == "dispatch.workflow_failed").ToArrayAsync(ct));
    });

    [Theory]
    [InlineData("policy")]
    [InlineData("runtime")]
    [InlineData("connection")]
    [InlineData("receipt")]
    [InlineData("outcome")]
    public Task PostgreSql_corrupted_persisted_approval_runtime_or_observation_cannot_be_settled_as_server_failure(string changed) => RunAsync(async (f, ct) =>
    {
        await using var run = await RunnerPostSaveHarness.CreateAsync(f, false, false, null, ct);
        var action = await ObserveRunnerFailedPlanAsync(f, run.Service, run.Request, run.Lease, run.Envelope, ct);
        // Test-owned parameterized SQL simulates persisted corruption. The production immutable
        // entity guards remain enabled, and no seal is recomputed to bypass the proof.
        await using (var corrupt = f.OpenTenant())
        {
            if (changed == "policy") await corrupt.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE artimation_jobs SET \"MaxAttempts\"=3 WHERE \"Id\"={run.Lease.JobId}", ct);
            else if (changed == "runtime") await corrupt.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE artimation_jobs SET \"InitialVariablesJson\"={"{\"corrupted\":true}"}::jsonb WHERE \"Id\"={run.Lease.JobId}", ct);
            else if (changed == "connection") await corrupt.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE artimation_connection_versions SET \"MetadataJson\"={"{\"corrupted\":true}"}::jsonb WHERE \"Id\"={f.RuntimeVersionId}", ct);
            else if (changed == "receipt") await corrupt.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE artimation_run_admissions SET \"RequestFingerprint\"={new string('b', 64)} WHERE \"JobId\"={run.Lease.JobId}", ct);
            else await corrupt.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE artimation_action_invocations SET \"OutcomeFingerprint\"={new string('b', 64)} WHERE \"Id\"={action.Request.InvocationId}", ct);
        }
        await RetireRunnerFailedPlanAuthorityAsync(f, false, ct);
        var history = await RunnerPostSaveHistoryAsync(f, ct); var capacity = await RunnerPostSaveCapacityAsync(f, run.Lease, ct);
        var denied = await Assert.ThrowsAsync<ArtimationJobTenantException>(() => run.Service.CompleteAsync(run.Request,
            f.Target, run.Lease.JobId, run.Lease.AttemptId, run.Envelope, ct));
        Assert.Equal(409, denied.StatusCode);
        Assert.Equal(changed == "runtime" ? "artimation.workflow.execution.runtime_context.invalid" : "artimation.workflow.execution.history.invalid", denied.Code);
        Assert.Equal(history, await RunnerPostSaveHistoryAsync(f, ct));
        Assert.Equal(capacity, await RunnerPostSaveCapacityAsync(f, run.Lease, ct));
        await using var verify = f.OpenTenant();
        Assert.Empty(await verify.ArtimationJobTransitions.Where(v => v.ReasonCode == "dispatch.workflow_failed").ToArrayAsync(ct));
    });

    [Fact]
    public Task PostgreSql_simultaneous_failure_settlement_serializes_original_Job_and_replays_one_terminal_transition() => RunAsync(async (f, ct) =>
    {
        var gate = new RunnerFailedPlanSavedGate();
        await using var run = await RunnerPostSaveHarness.CreateAsync(f, true, false, gate, ct);
        await ObserveRunnerFailedPlanAsync(f, run.Service, run.Request, run.Lease, run.Envelope, ct);
        gate.Armed = true;
        var first = run.Service.CompleteAsync(run.Request, f.Target, run.Lease.JobId, run.Lease.AttemptId, run.Envelope, ct);
        Task<ArtimationJobState>? second = null;
        try
        {
            await AwaitRunnerFailedPlanSavedAsync(gate, first, ct);
            await using var secondControl = await f.ControlPlanes.OpenAsync(ct);
            var secondTenants = new RunnerOperationTenants(f, null);
            var secondService = RunnerFailedPlanRequestService(f, secondControl.Db, secondTenants);
            var previousScopes = secondTenants.Created.Count;
            second = secondService.CompleteAsync(run.Request, f.Target, run.Lease.JobId, run.Lease.AttemptId, run.Envelope, ct);
            var bounded = DateTime.UtcNow.AddSeconds(15); int? pid = null;
            while (pid is null && DateTime.UtcNow < bounded)
            {
                foreach (var candidate in secondTenants.Created.Skip(previousScopes))
                    if (candidate.Database.CurrentTransaction is not null && candidate.Database.GetDbConnection() is NpgsqlConnection connection && connection.State == System.Data.ConnectionState.Open)
                        pid = connection.ProcessID;
                if (pid is null) { if (second.IsCompleted) await second; await Task.Delay(20, ct); }
            }
            Assert.NotNull(pid); await f.WaitForBlockingAsync(pid!.Value, ct); Assert.False(second.IsCompleted);
            gate.Release.TrySetResult(true);
            var results = await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(20), ct);
            Assert.Equal(results[0], results[1]); Assert.Equal(ArtimationJobStates.Failed, results[0].State);
        }
        finally { gate.Release.TrySetResult(true); if (!first.IsCompleted) await first; if (second is { IsCompleted: false }) await second; }
        await using var fresh = f.OpenTenant();
        Assert.Single(await fresh.ArtimationJobAttempts.ToArrayAsync(ct));
        Assert.Single(await fresh.ArtimationJobTransitions.Where(v => v.ReasonCode == "dispatch.workflow_failed").ToArrayAsync(ct));
        Assert.NotNull((await RunnerPostSaveCapacityAsync(f, run.Lease, ct)).ReleasedAtUtc);
    });

    [Fact]
    public Task PostgreSql_failed_Rerun_child_verifies_original_lineage_seal_without_rewriting_parent_or_resealing_refreshed_parent_token() => RunAsync(async (f, ct) =>
    {
        await using var run = await RunnerPostSaveHarness.CreateAsync(f, false, false, null, ct);
        await run.Service.StartAsync(run.Request, f.Target, run.Lease.JobId, run.Lease.AttemptId, run.Envelope, ct);
        await using (var db = f.OpenTenant())
        {
            var parent = await db.ArtimationJobs.AsNoTracking().SingleAsync(ct);
            await new ArtimationJobTenantService(f.Authority).CancelAsync(db, f.Target,
                new(parent.Id, parent.ConcurrencyToken, ArtimationRequestActorResolver.Require(f.Current, f.Target)), ct);
        }
        Assert.Equal(ArtimationJobStates.Cancelled, (await run.Service.CompleteAsync(run.Request, f.Target,
            run.Lease.JobId, run.Lease.AttemptId, run.Envelope, ct)).State);
        await GrantRunnerFailedPlanContinuationPermissionsAsync(f, ct);
        var current = ContinuationCurrent(f); ArtimationRunAdmissionResult child;
        await using (var db = f.OpenTenant())
        {
            var parent = await db.ArtimationJobs.AsNoTracking().SingleAsync(ct);
            child = await f.Service().AdmitRerunAsync(db, f.Target, new(parent.Id, parent.ConcurrencyToken, "failed-plan-rerun-child"), current, ct);
        }
        await using var central = await f.ControlPlanes.OpenAsync(ct);
        var workload = await WorkloadPinAsync(f, central.Db, (await SeededRunnerPrincipalAsync(central.Db, ct)), ct);
        await using var childDb = f.OpenTenant();
        var claimed = await run.Dispatcher.ClaimNextForWorkloadAsync(childDb, f.Target, workload, ct); Assert.NotNull(claimed);
        Assert.Equal(child.Job.Id, claimed!.JobId);
        var lease = new ArtimationInvocationLease(claimed.JobId, claimed.AttemptId, run.Lease.RunnerInstanceId, claimed.LeaseToken);
        var envelope = run.Envelope with { LeaseToken = claimed.LeaseToken };
        await ObserveRunnerFailedPlanAsync(f, run.Service, run.Request, lease, envelope, ct);
        await using (var db = f.OpenTenant())
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE artimation_jobs SET \"ConcurrencyToken\"={Guid.NewGuid()} WHERE \"Id\"={run.Lease.JobId}", ct);
        var parentHistory = await ReadContinuationHistoryAsync(f, run.Lease.JobId, ct);
        await RetireRunnerFailedPlanAuthorityAsync(f, false, ct);
        Assert.Equal(ArtimationJobStates.Failed, (await run.Service.CompleteAsync(run.Request, f.Target,
            lease.JobId, lease.AttemptId, envelope, ct)).State);
        var completeHistory = await RunnerPostSaveHistoryAsync(f, ct);
        Assert.Equal(ArtimationJobStates.Failed, (await run.Service.CompleteAsync(run.Request, f.Target,
            lease.JobId, lease.AttemptId, envelope, ct)).State);
        Assert.Equal(completeHistory, await RunnerPostSaveHistoryAsync(f, ct));
        Assert.Equal(parentHistory, await ReadContinuationHistoryAsync(f, run.Lease.JobId, ct));
        await using var verify = f.OpenTenant();
        var receipt = await verify.ArtimationRunAdmissions.AsNoTracking().SingleAsync(v => v.JobId == lease.JobId, ct);
        Assert.Equal("Rerun", receipt.OperationKind); Assert.Equal(run.Lease.JobId, receipt.ParentJobId);
        Assert.Equal(2, await verify.ArtimationRunAdmissions.CountAsync(ct)); Assert.Equal(2, await verify.ArtimationJobAttempts.CountAsync(ct));
        Assert.Single(await verify.ArtimationJobTransitions.Where(v => v.ReasonCode == "dispatch.workflow_failed").ToArrayAsync(ct));
        var capacity = await central.Db.ArtimationRunnerCapacityLeases.AsNoTracking().SingleAsync(v => v.AttemptId == lease.AttemptId, ct);
        Assert.NotNull(capacity.ReleasedAtUtc); Assert.Equal(lease.LeaseToken, capacity.LeaseToken);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_failed_proof_entry_preserves_rejected_dirty_or_caller_transaction_unit_of_work(bool transaction) => RunAsync(async (f, ct) =>
    {
        await using var run = await RunnerPostSaveHarness.CreateAsync(f, true, false, null, ct);
        await ObserveRunnerFailedPlanAsync(f, run.Service, run.Request, run.Lease, run.Envelope, ct);
        var history = await RunnerPostSaveHistoryAsync(f, ct); await using var db = f.OpenTenant();
        var audit = f.Audit("acceptance.failed-plan.caller-owned"); db.Add(audit);
        var caller = transaction ? await db.Database.BeginTransactionAsync(ct) : null;
        try
        {
            if (caller is not null) await db.SaveChangesAsync(ct);
            var workflow = new ArtimationWorkflowExecutionTenantService(new(f.Authority), TimeProvider.System, null, null, f.Authority);
            var guards = 0;
            Task Guard(CancellationToken _) { guards++; throw new InvalidOperationException("Caller-owned work cannot reach authority."); }
            var denied = await Assert.ThrowsAsync<ArtimationDispatchException>(() => run.Dispatcher.CompleteWorkflowAsync(db, run.Lease, workflow, Guard, ct));
            Assert.Equal("artimation.dispatch.unit_of_work.invalid", denied.Code); Assert.Equal(0, guards);
            Assert.Equal(transaction ? EntityState.Unchanged : EntityState.Added, db.Entry(audit).State);
            if (caller is not null) { Assert.Same(caller, db.Database.CurrentTransaction); await caller.RollbackAsync(ct); }
        }
        finally { if (caller is not null) await caller.DisposeAsync(); }
        Assert.Equal(history, await RunnerPostSaveHistoryAsync(f, ct)); Assert.Null((await RunnerPostSaveCapacityAsync(f, run.Lease, ct)).ReleasedAtUtc);
    });
}