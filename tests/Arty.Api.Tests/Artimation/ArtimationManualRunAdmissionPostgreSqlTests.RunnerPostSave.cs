using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Theory]
    [InlineData("start", false)]
    [InlineData("begin", false)]
    [InlineData("invocation-success", false)]
    [InlineData("workflow-success", false)]
    [InlineData("cancellation", false)]
    [InlineData("begin", true)]
    [InlineData("invocation-failure", true)]
    [InlineData("review", true)]
    public Task PostgreSql_original_actor_revoked_after_genuine_operation_Save_rolls_back_every_history_row_and_keeps_original_capacity(
        string operation, bool legacy) => RunAsync(async (f, ct) =>
    {
        var gate = new RunnerPostSaveGate(operation);
        await using var run = await RunnerPostSaveHarness.CreateAsync(f, legacy, operation == "review", gate, ct);
        var execute = await PreparePostSaveOperationAsync(f, run, operation, ct);
        var original = await RunnerPostSaveHistoryAsync(f, ct);
        var originalCapacity = await RunnerPostSaveCapacityAsync(f, run.Lease, ct);
        gate.Armed = true;
        var pending = execute();
        try
        {
            await AwaitRunnerPostSaveGateAsync(gate, pending, ct);
            Assert.Equal(1, gate.Calls); Assert.True(gate.HadOwnedTransaction);
            Assert.NotNull(gate.Context!.Database.CurrentTransaction); Assert.True(gate.SavedCount > 0);
            // PostgreSQL has executed the real Save. An independent reader must still see
            // only the old committed history while the accepted operation owns its transaction.
            Assert.Equal(original, await RunnerPostSaveHistoryAsync(f, ct));
            await using var writer = await f.ControlPlanes.OpenAsync(ct);
            var grant = await writer.Db.ThirdPartyAccessGrants.SingleAsync(value => value.Id == f.AccessGrantId, ct);
            grant.IsActive = false; grant.RevokedAtUtc = DateTime.UtcNow;
            await writer.Db.SaveChangesAsync(ct);
            gate.Release.TrySetResult(true);
            var denied = await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(() => pending);
            Assert.Equal(403, denied.StatusCode); Assert.Equal("artimation.runner.operation.denied", denied.Code);
        }
        finally
        {
            gate.Release.TrySetResult(true);
            if (!pending.IsCompleted) { try { await pending; } catch (ArtimationRunnerWorkloadException) { } }
        }
        Assert.Equal(original, await RunnerPostSaveHistoryAsync(f, ct));
        var capacity = await RunnerPostSaveCapacityAsync(f, run.Lease, ct);
        Assert.Equal(originalCapacity.Identity, capacity.Identity); Assert.Null(capacity.ReleasedAtUtc);
        Assert.Null(capacity.ReleaseReason); Assert.True(capacity.ExpiresAtUtc >= originalCapacity.ExpiresAtUtc);
        // No accepted mutation remains tracked after rejection; scopes clear only their owned work.
        foreach (var context in run.RuntimeScopes.Created)
        {
            try { Assert.Null(context.Database.CurrentTransaction); Assert.False(context.ChangeTracker.HasChanges()); }
            catch (ObjectDisposedException) { }
        }
        await using var restart = f.OpenTenant();
        var attempt = await restart.ArtimationJobAttempts.AsNoTracking().SingleAsync(ct);
        Assert.Equal(run.BindingId, attempt.WorkloadBindingId); Assert.Equal(run.IdentityFingerprint, attempt.WorkloadIdentityFingerprint);
        Assert.Equal(run.Lease.LeaseToken, attempt.LeaseToken); Assert.Equal(run.Lease.AttemptId, attempt.Id);
        Assert.Empty(await restart.ArtimationHumanReviewRequests.AsNoTracking().ToArrayAsync(ct));
        if (operation == "cancellation")
        {
            var job = await restart.ArtimationJobs.AsNoTracking().SingleAsync(ct);
            Assert.NotNull(job.CancellationRequestedAtUtc); Assert.Equal(ArtimationJobStates.Running, job.State);
            Assert.Equal(ArtimationAttemptStates.Running, attempt.State); Assert.Null(attempt.CompletedAtUtc);
        }
    });

    [Fact]
    public Task PostgreSql_original_grant_expiring_after_success_Save_denies_commit_without_success_or_capacity_release() => RunAsync(async (f, ct) =>
    {
        var gate = new RunnerPostSaveGate("workflow-success");
        await using var run = await RunnerPostSaveHarness.CreateAsync(f, false, false, gate, ct);
        var execute = await PreparePostSaveOperationAsync(f, run, "workflow-success", ct);
        var original = await RunnerPostSaveHistoryAsync(f, ct);
        // The original authority has no expiry during preflight or before-Save SQL.
        // Install a short live deadline only after the real Save gate has been reached,
        // so machine load cannot turn this into an unrelated preflight denial.
        gate.Armed = true; var pending = execute();
        try
        {
            await AwaitRunnerPostSaveGateAsync(gate, pending, ct);
            Assert.True(gate.HadOwnedTransaction); Assert.Equal(original, await RunnerPostSaveHistoryAsync(f, ct));
            var expires = DateTime.UtcNow.AddMilliseconds(250);
            await using (var writer = await f.ControlPlanes.OpenAsync(ct))
            {
                (await writer.Db.ThirdPartyAccessGrants.SingleAsync(ct)).ExpiresAtUtc = expires;
                await writer.Db.SaveChangesAsync(ct);
            }
            var remaining = expires - DateTime.UtcNow + TimeSpan.FromMilliseconds(50);
            if (remaining > TimeSpan.Zero) await Task.Delay(remaining, ct);
            gate.Release.TrySetResult(true);
            var denied = await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(() => pending);
            Assert.Equal(403, denied.StatusCode); Assert.Equal("artimation.runner.operation.denied", denied.Code);
        }
        finally { gate.Release.TrySetResult(true); if (!pending.IsCompleted) { try { await pending; } catch (ArtimationRunnerWorkloadException) { } } }
        Assert.Equal(1, gate.Calls); Assert.Equal(original, await RunnerPostSaveHistoryAsync(f, ct));
        Assert.Null((await RunnerPostSaveCapacityAsync(f, run.Lease, ct)).ReleasedAtUtc);
        await using var db = f.OpenTenant();
        Assert.Empty(await db.ArtimationJobTransitions.AsNoTracking().Where(value => value.ReasonCode == "dispatch.workflow_succeeded").ToArrayAsync(ct));
        Assert.Equal(ArtimationJobStates.Running, (await db.ArtimationJobs.AsNoTracking().SingleAsync(ct)).State);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_workload_mutation_rejects_dirty_or_caller_transaction_without_clearing_or_committing_caller_history(bool legacy) => RunAsync(async (f, ct) =>
    {
        await using var run = await RunnerPostSaveHarness.CreateAsync(f, legacy, false, null, ct);
        await using var db = f.OpenTenant();
        var original = await RunnerPostSaveHistoryAsync(f, ct);
        var audit = f.Audit("acceptance.runner.caller-owned"); db.ArtimationAuditEvents.Add(audit);
        var callbacks = 0;
        Task Guard(CancellationToken _) { callbacks++; throw new InvalidOperationException("Caller-owned scope must reject before authority callback."); }
        var dirty = await Assert.ThrowsAsync<ArtimationDispatchException>(() => run.Dispatcher.StartForWorkloadAsync(db, run.Lease, Guard, ct));
        Assert.Equal("artimation.dispatch.unit_of_work.invalid", dirty.Code); Assert.Equal(0, callbacks);
        Assert.Equal(EntityState.Added, db.Entry(audit).State); Assert.Same(audit, Assert.Single(db.ChangeTracker.Entries<ArtimationAuditEvent>()).Entity);
        Assert.Null(db.Database.CurrentTransaction); Assert.Equal(original, await RunnerPostSaveHistoryAsync(f, ct));
        db.ChangeTracker.Clear();
        await using (var caller = await db.Database.BeginTransactionAsync(ct))
        {
            db.ArtimationAuditEvents.Add(audit); await db.SaveChangesAsync(ct);
            var callerDenied = await Assert.ThrowsAsync<ArtimationDispatchException>(() => run.Dispatcher.StartForWorkloadAsync(db, run.Lease, Guard, ct));
            Assert.Equal("artimation.dispatch.unit_of_work.invalid", callerDenied.Code); Assert.Equal(0, callbacks);
            Assert.Same(caller, db.Database.CurrentTransaction); Assert.Equal(EntityState.Unchanged, db.Entry(audit).State);
            Assert.Equal(original, await RunnerPostSaveHistoryAsync(f, ct));
            await caller.CommitAsync(ct);
        }
        await using var restart = f.OpenTenant();
        Assert.Equal(audit.Id, (await restart.ArtimationAuditEvents.SingleAsync(value => value.EventType == audit.EventType, ct)).Id);
        Assert.Equal(ArtimationAttemptStates.Dispatching, (await restart.ArtimationJobAttempts.AsNoTracking().SingleAsync(ct)).State);
        Assert.Null((await RunnerPostSaveCapacityAsync(f, run.Lease, ct)).ReleasedAtUtc);
    });

    private static async Task AwaitRunnerPostSaveGateAsync(RunnerPostSaveGate gate, Task pending, CancellationToken ct)
    {
        await Task.WhenAny(gate.Entered.Task, pending).WaitAsync(TimeSpan.FromSeconds(15), ct);
        if (!gate.Entered.Task.IsCompleted)
        {
            await pending; // Preserve the exact pre-gate exception, rather than reporting a gate timeout.
            Assert.Fail("The real operation completed without reaching its SavedChanges gate.");
        }
        await gate.Entered.Task;
    }
    private static async Task<Func<Task>> PreparePostSaveOperationAsync(Fixture f, RunnerPostSaveHarness run, string operation, CancellationToken ct)
    {
        if (operation == "start") return async () => { await run.Service.StartAsync(run.Request, f.Target, run.Lease.JobId, run.Lease.AttemptId, run.Envelope, ct); };
        await run.Service.StartAsync(run.Request, f.Target, run.Lease.JobId, run.Lease.AttemptId, run.Envelope, ct);
        if (operation == "begin") return async () => { await run.Service.AdmitNextAsync(run.Request, f.Target, run.Lease.JobId, run.Lease.AttemptId, run.Envelope, ct); };
        var admitted = await run.Service.AdmitNextAsync(run.Request, f.Target, run.Lease.JobId, run.Lease.AttemptId, run.Envelope, ct);
        var action = Assert.Single(admitted.Actions);
        if (operation is "invocation-success" or "invocation-failure")
            return async () => { await run.Service.CompleteInvocationAsync(run.Request, f.Target, run.Lease.JobId, run.Lease.AttemptId, run.Envelope,
                new(action.Request.InvocationId, action.Request.InvocationConcurrencyToken, operation == "invocation-success",
                    operation == "invocation-success" ? "{\"result\":{\"os\":\"synthetic-pg\"}}" : "{}",
                    operation == "invocation-success" ? null : "collection.failed", operation == "invocation-success" ? null : "Synthetic observed failure."), ct); };
        if (operation == "review")
        {
            // A genuine observed failure is persisted through the trusted Journal; the next
            // authenticated scheduling call must derive and atomically suspend its own review.
            await using var db = f.OpenTenant();
            await new ArtimationInvocationJournalTenantService(f.Authority).CompleteAsync(db, f.Target, run.Lease,
                new(action.Request.InvocationId, action.Request.InvocationConcurrencyToken, false, "{}", "collection.failed", "Synthetic observed failure."), ct);
            return async () => { await run.Service.AdmitNextAsync(run.Request, f.Target, run.Lease.JobId, run.Lease.AttemptId, run.Envelope, ct); };
        }
        if (operation == "cancellation")
        {
            await using (var db = f.OpenTenant())
            {
                var job = await db.ArtimationJobs.AsNoTracking().SingleAsync(ct);
                await new ArtimationJobTenantService(f.Authority).CancelAsync(db, f.Target,
                    new(job.Id, job.ConcurrencyToken, ArtimationRequestActorResolver.Require(f.Current, f.Target)), ct);
            }
            await using (var writer = await f.ControlPlanes.OpenAsync(ct))
            {
                (await writer.Db.ApplicationUserSyncSources.SingleAsync(value => value.Id == f.SourceId, ct)).ConcurrencyToken = Guid.NewGuid();
                await writer.Db.SaveChangesAsync(ct);
            }
        }
        else if (operation == "workflow-success")
            await run.Service.CompleteInvocationAsync(run.Request, f.Target, run.Lease.JobId, run.Lease.AttemptId, run.Envelope,
                new(action.Request.InvocationId, action.Request.InvocationConcurrencyToken, true, "{\"result\":{\"os\":\"synthetic-pg\"}}", null, null), ct);
        else throw new InvalidOperationException("Unknown bounded post-Save operation.");
        return async () => { await run.Service.CompleteAsync(run.Request, f.Target, run.Lease.JobId, run.Lease.AttemptId, run.Envelope, ct); };
    }
}