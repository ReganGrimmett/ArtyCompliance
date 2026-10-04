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
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_original_pinned_expiry_cleanup_ignores_revoked_actor_source_and_expired_capacity(bool legacy) => RunAsync(async (f, ct) =>
    {
        await using var run = await RunnerRecoveryHarness.CreateAsync(f, legacy, null, ct);
        await run.ExpireAsync(ct);
        await using (var writer = await f.ControlPlanes.OpenAsync(ct))
        {
            (await writer.Db.ThirdPartyAccessGrants.SingleAsync(v => v.Id == f.AccessGrantId, ct)).IsActive = false;
            (await writer.Db.ApplicationUserSyncSources.SingleAsync(v => v.Id == f.SourceId, ct)).ConcurrencyToken = Guid.NewGuid();
            await writer.Db.SaveChangesAsync(ct);
        }
        await using (var db = f.OpenTenant())
        {
            (await db.ArtimationConnections.SingleAsync(v => v.Id == (legacy ? f.LegacyId : f.RuntimeId), ct)).Status = "Disabled";
            await db.SaveChangesAsync(ct);
        }
        var originalCapacity = await RunnerPostSaveCapacityAsync(f, run.Original.Lease, ct);
        var recovered = await run.RecoverAsync(ct); Assert.Equal(new ArtimationRunnerRecoveryControl(1, 1), recovered);
        await using var restart = f.OpenTenant();
        var attempt = await restart.ArtimationJobAttempts.AsNoTracking().SingleAsync(ct);
        var job = await restart.ArtimationJobs.AsNoTracking().SingleAsync(ct);
        Assert.Equal(run.Original.BindingId, attempt.WorkloadBindingId); Assert.Null(attempt.WorkloadClaimRequestId);
        Assert.Equal(ArtimationAttemptStates.LeaseLost, attempt.State); Assert.True(attempt.Retryable); Assert.NotNull(attempt.CompletedAtUtc);
        Assert.Equal(ArtimationJobStates.Queued, job.State); Assert.True(job.NextAttemptAtUtc > attempt.CompletedAtUtc);
        Assert.Single(await restart.ArtimationJobTransitions.Where(v => v.ReasonCode == "recovery.lease_lost.retry_queued").ToArrayAsync(ct));
        var capacity = await RunnerPostSaveCapacityAsync(f, run.Original.Lease, ct);
        Assert.Equal(originalCapacity.Identity, capacity.Identity); Assert.NotNull(capacity.ReleasedAtUtc);
        Assert.Equal("recovery.capacity_released", capacity.ReleaseReason);
        var history = await RunnerPostSaveHistoryAsync(f, ct);
        Assert.Equal(new ArtimationRunnerRecoveryControl(0, 0), await run.RecoverAsync(ct));
        Assert.Equal(history, await RunnerPostSaveHistoryAsync(f, ct));
    });
    [Fact]
    public Task PostgreSql_supported_cancellation_and_running_invocation_recover_atomically_after_source_revocation() => RunAsync(async (f, ct) =>
    {
        await using var run = await RunnerRecoveryHarness.CreateAsync(f, false, null, ct);
        var original = run.Original;
        await original.Service.StartAsync(original.Request, f.Target, original.Lease.JobId, original.Lease.AttemptId, original.Envelope, ct);
        var action = Assert.Single((await original.Service.AdmitNextAsync(original.Request, f.Target,
            original.Lease.JobId, original.Lease.AttemptId, original.Envelope, ct)).Actions);
        await using (var db = f.OpenTenant())
        {
            var job = await db.ArtimationJobs.AsNoTracking().SingleAsync(ct);
            await new ArtimationJobTenantService(f.Authority).CancelAsync(db, f.Target,
                new(job.Id, job.ConcurrencyToken, ArtimationRequestActorResolver.Require(f.Current, f.Target)), ct);
        }
        await using (var writer = await f.ControlPlanes.OpenAsync(ct))
        {
            (await writer.Db.ApplicationUserSyncSources.SingleAsync(v => v.Id == f.SourceId, ct)).ConcurrencyToken = Guid.NewGuid();
            await writer.Db.SaveChangesAsync(ct);
        }
        await run.ExpireAsync(ct); Assert.Equal(1, (await run.RecoverAsync(ct)).RecoveredCount);
        await using var restart = f.OpenTenant();
        Assert.Equal(ArtimationJobStates.Cancelled, (await restart.ArtimationJobs.AsNoTracking().SingleAsync(ct)).State);
        Assert.Equal(ArtimationAttemptStates.Cancelled, (await restart.ArtimationJobAttempts.AsNoTracking().SingleAsync(ct)).State);
        var invocation = await restart.ArtimationActionInvocations.AsNoTracking().SingleAsync(ct);
        Assert.Equal(action.Request.InvocationId, invocation.Id); Assert.Equal(ArtimationInvocationStates.InDoubt, invocation.State);
        Assert.NotNull(invocation.CompletedAtUtc); Assert.Equal("artimation.invocation.outcome.unknown", invocation.FailureCode);
        Assert.Equal(2, await restart.ArtimationInvocationEvents.CountAsync(ct));
        Assert.Single(await restart.ArtimationJobTransitions.Where(v => v.ReasonCode == "recovery.cancelled").ToArrayAsync(ct));
        Assert.NotNull((await RunnerPostSaveCapacityAsync(f, original.Lease, ct)).ReleasedAtUtc);
    });

    [Theory]
    [InlineData("registration")]
    [InlineData("idp")]
    public Task PostgreSql_workload_policy_revoked_after_recovery_Save_rolls_back_history_without_releasing_capacity(string change) => RunAsync(async (f, ct) =>
    {
        var gate = new RunnerRecoverySavedGate();
        await using var run = await RunnerRecoveryHarness.CreateAsync(f, false, gate, ct); await run.ExpireAsync(ct);
        var before = await RunnerPostSaveHistoryAsync(f, ct); var capacity = await RunnerPostSaveCapacityAsync(f, run.Original.Lease, ct);
        gate.Armed = true; var pending = run.RecoverAsync(ct);
        try
        {
            await AwaitRunnerRecoverySavedGateAsync(gate, pending, ct);
            Assert.Equal(before, await RunnerPostSaveHistoryAsync(f, ct));
            await using var writer = await f.ControlPlanes.OpenAsync(ct);
            if (change == "registration") (await writer.Db.ArtimationRunnerRegistrations.SingleAsync(ct)).IsEnabled = false;
            else (await writer.Db.OrganizationIdentityProviders.SingleAsync(v => v.Id == f.IdentityProviderId, ct)).IsEnabled = false;
            await writer.Db.SaveChangesAsync(ct); gate.Release.TrySetResult(true);
            Assert.Equal(403, (await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(() => pending)).StatusCode);
        }
        finally { gate.Release.TrySetResult(true); }
        Assert.Equal(1, gate.Calls); Assert.Equal(before, await RunnerPostSaveHistoryAsync(f, ct));
        Assert.Equal(capacity, await RunnerPostSaveCapacityAsync(f, run.Original.Lease, ct));
    });
    [Fact]
    public Task PostgreSql_simultaneous_recovery_skips_owned_candidate_and_never_duplicates_settlement_or_release() => RunAsync(async (f, ct) =>
    {
        var gate = new RunnerRecoverySavedGate();
        await using var run = await RunnerRecoveryHarness.CreateAsync(f, true, gate, ct); await run.ExpireAsync(ct);
        gate.Armed = true; var first = run.RecoverAsync(ct);
        try
        {
            await AwaitRunnerRecoverySavedGateAsync(gate, first, ct);
            var second = await run.RecoverAsync(ct);
            Assert.Equal(new ArtimationRunnerRecoveryControl(1, 0), second);
            Assert.Null((await RunnerPostSaveCapacityAsync(f, run.Original.Lease, ct)).ReleasedAtUtc);
            gate.Release.TrySetResult(true); Assert.Equal(new ArtimationRunnerRecoveryControl(1, 1), await first);
        }
        finally { gate.Release.TrySetResult(true); }
        await using var restart = f.OpenTenant();
        Assert.Single(await restart.ArtimationJobTransitions.Where(v => v.ReasonCode.StartsWith("recovery.")).ToArrayAsync(ct));
        Assert.NotNull((await RunnerPostSaveCapacityAsync(f, run.Original.Lease, ct)).ReleasedAtUtc);
        Assert.Equal(new ArtimationRunnerRecoveryControl(0, 0), await run.RecoverAsync(ct));
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_recovery_rejects_dirty_or_caller_transaction_without_clearing_or_committing_it(bool callerTransaction) => RunAsync(async (f, ct) =>
    {
        await using var run = await RunnerRecoveryHarness.CreateAsync(f, false, null, ct); await run.ExpireAsync(ct);
        var pin = await run.PinAsync(ct); var history = await RunnerPostSaveHistoryAsync(f, ct);
        var capacity = await RunnerPostSaveCapacityAsync(f, run.Original.Lease, ct); await using var db = f.OpenTenant();
        var audit = f.Audit("synthetic.recovery.pending");
        db.Add(audit); var tx = callerTransaction ? await db.Database.BeginTransactionAsync(ct) : null;
        if (tx is not null) await db.SaveChangesAsync(ct);
        try
        {
            var denied = await Assert.ThrowsAsync<ArtimationDispatchException>(() => run.Original.Dispatcher.RecoverExpiredForWorkloadAsync(db, f.Target, pin,
                (_, _, _) => throw new InvalidOperationException("Rejected caller work must not reach live authority."), ct));
            Assert.Equal("artimation.dispatch.unit_of_work.invalid", denied.Code);
            Assert.Equal(callerTransaction ? EntityState.Unchanged : EntityState.Added, db.Entry(audit).State);
            if (tx is not null) { Assert.Same(tx, db.Database.CurrentTransaction); await tx.RollbackAsync(ct); }
        }
        finally { if (tx is not null) await tx.DisposeAsync(); }
        Assert.Equal(history, await RunnerPostSaveHistoryAsync(f, ct));
        Assert.Equal(capacity, await RunnerPostSaveCapacityAsync(f, run.Original.Lease, ct));
    });
    [Fact]
    public Task PostgreSql_recovery_limits_exact_original_candidates_in_SQL_and_finishes_remaining_batch_without_duplicates() => RunAsync(async (f, ct) =>
    {
        var sql = new RunnerRecoverySqlBoundObserver();
        await using var run = await RunnerRecoveryHarness.CreateAsync(f, true, sql, ct);
        await using (var central = await f.ControlPlanes.OpenAsync(ct))
        {
            var registry = new ArtimationRunnerRegistryService(central.Db);
            var current = (await registry.GetAsync(run.Original.Lease.RunnerInstanceId, ct))!;
            await registry.RegisterOrUpdateAsync(new(current.RunnerInstanceId, current.RunnerType, current.ScopeType,
                current.ScopeOrganizationId, current.AllowedCloudEnvironments, current.ApplicationVersion,
                current.BuildSha256, current.ProtocolVersion, 100), current.ConcurrencyToken, cancellationToken: ct);
        }
        var pin = await run.PinAsync(ct);
        for (var index = 0; index < 21; index++)
        {
            await using var db = f.OpenTenant();
            var admitted = await f.Service().AdmitManualAsync(db, f.Target, f.Command($"recovery-bound-{index}", true), f.Current, ct);
            db.ChangeTracker.Clear();
            await using var claimControl = await f.ControlPlanes.OpenAsync(ct);
            var dispatcher = new ArtimationDispatcherTenantService(new ArtimationRunnerRegistryService(claimControl.Db),
                new ArtimationRunnerCapacityLeaseService(claimControl.Db), f.Authority);
            var claim = await dispatcher.ClaimNextForWorkloadAsync(db, f.Target, pin, ct);
            Assert.NotNull(claim); Assert.Equal(admitted.Job.Id, claim!.JobId);
        }
        await using (var db = f.OpenTenant())
        {
            foreach (var attempt in await db.ArtimationJobAttempts.ToArrayAsync(ct))
            { attempt.LeaseExpiresAtUtc = DateTime.UtcNow.AddMinutes(-1); attempt.ConcurrencyToken = Guid.NewGuid(); }
            await db.SaveChangesAsync(ct);
        }
        Assert.Equal(new ArtimationRunnerRecoveryControl(20, 20), await run.RecoverAsync(ct));
        Assert.True(sql.SawSqlTwentyBound);
        await using (var central = await f.ControlPlanes.OpenAsync(ct))
        {
            Assert.Equal(20, await central.Db.ArtimationRunnerCapacityLeases.CountAsync(v => v.ReleasedAtUtc != null, ct));
            Assert.Equal(2, await central.Db.ArtimationRunnerCapacityLeases.CountAsync(v => v.ReleasedAtUtc == null, ct));
        }
        Assert.Equal(new ArtimationRunnerRecoveryControl(2, 2), await run.RecoverAsync(ct));
        Assert.Equal(new ArtimationRunnerRecoveryControl(0, 0), await run.RecoverAsync(ct));
        await using var restart = f.OpenTenant();
        Assert.Equal(22, await restart.ArtimationJobAttempts.CountAsync(ct));
        Assert.Equal(22, await restart.ArtimationJobTransitions.CountAsync(v => v.ReasonCode.StartsWith("recovery."), ct));
        Assert.All(await restart.ArtimationJobAttempts.AsNoTracking().ToArrayAsync(ct), v => Assert.Equal(ArtimationAttemptStates.LeaseLost, v.State));
    });
    [Fact]
    public Task PostgreSql_nullable_legacy_trusted_attempt_is_history_but_not_workload_recovery_authority() => RunAsync(async (f, ct) =>
    {
        await using var run = await RunnerRecoveryHarness.CreateAsync(f, true, null, ct);
        Guid legacyAttempt;
        await using (var db = f.OpenTenant())
        {
            var admitted = await f.Service().AdmitManualAsync(db, f.Target, f.Command("recovery-trusted-null-pin", true), f.Current, ct);
            db.ChangeTracker.Clear();
            var claim = await run.Original.Dispatcher.ClaimNextAsync(db, f.Target, run.Original.Lease.RunnerInstanceId, ct);
            Assert.NotNull(claim); Assert.Equal(admitted.Job.Id, claim!.JobId); legacyAttempt = claim.AttemptId;
            foreach (var attempt in await db.ArtimationJobAttempts.ToArrayAsync(ct))
            { attempt.LeaseExpiresAtUtc = DateTime.UtcNow.AddMinutes(-1); attempt.ConcurrencyToken = Guid.NewGuid(); }
            await db.SaveChangesAsync(ct);
        }
        Assert.Equal(new ArtimationRunnerRecoveryControl(1, 1), await run.RecoverAsync(ct));
        await using var restart = f.OpenTenant();
        var retained = await restart.ArtimationJobAttempts.AsNoTracking().SingleAsync(v => v.Id == legacyAttempt, ct);
        Assert.Null(retained.WorkloadBindingId); Assert.Null(retained.WorkloadIdentityFingerprint);
        Assert.Equal(ArtimationAttemptStates.Dispatching, retained.State); Assert.Null(retained.CompletedAtUtc);
        await using var central = await f.ControlPlanes.OpenAsync(ct);
        Assert.Null((await central.Db.ArtimationRunnerCapacityLeases.AsNoTracking().SingleAsync(v => v.AttemptId == legacyAttempt, ct)).ReleasedAtUtc);
        Assert.NotNull((await central.Db.ArtimationRunnerCapacityLeases.AsNoTracking().SingleAsync(v => v.AttemptId == run.Original.Lease.AttemptId, ct)).ReleasedAtUtc);
    });
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_recovery_commit_fault_preserves_exact_capacity_and_durable_state_controls_next_call(bool afterCommit) => RunAsync(async (f, ct) =>
    {
        var fault = new RunnerRecoveryCommitFault(afterCommit);
        await using var run = await RunnerRecoveryHarness.CreateAsync(f, true, fault, ct); await run.ExpireAsync(ct);
        var history = await RunnerPostSaveHistoryAsync(f, ct); var capacity = await RunnerPostSaveCapacityAsync(f, run.Original.Lease, ct);
        fault.Armed = true;
        await Assert.ThrowsAsync<InvalidOperationException>(() => run.RecoverAsync(ct)); Assert.Equal(1, fault.Calls);
        Assert.Equal(capacity, await RunnerPostSaveCapacityAsync(f, run.Original.Lease, ct));
        if (!afterCommit) Assert.Equal(history, await RunnerPostSaveHistoryAsync(f, ct));
        await using var restart = f.OpenTenant();
        var attempt = await restart.ArtimationJobAttempts.AsNoTracking().SingleAsync(ct);
        Assert.Equal(afterCommit ? ArtimationAttemptStates.LeaseLost : ArtimationAttemptStates.Dispatching, attempt.State);
        Assert.Equal(new ArtimationRunnerRecoveryControl(afterCommit ? 0 : 1, afterCommit ? 0 : 1), await run.RecoverAsync(ct));
        Assert.Single(await restart.ArtimationJobTransitions.AsNoTracking().Where(v => v.ReasonCode.StartsWith("recovery.")).ToArrayAsync(ct));
        var final = await RunnerPostSaveCapacityAsync(f, run.Original.Lease, ct);
        Assert.Equal(capacity.Identity, final.Identity);
        if (afterCommit) Assert.Null(final.ReleasedAtUtc); else Assert.NotNull(final.ReleasedAtUtc);
    });
}
