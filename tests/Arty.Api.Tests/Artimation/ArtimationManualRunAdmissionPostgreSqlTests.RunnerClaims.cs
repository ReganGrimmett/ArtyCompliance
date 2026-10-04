using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation.Orchestration;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_authenticated_request_claim_commits_one_original_receipt_and_capacity_then_replays_exactly_after_restart(bool legacy) => RunAsync(async (f, ct) =>
    {
        await using var run = await RunnerClaimHarness.CreateAsync(f, legacy, null, ct);
        var claim = Assert.IsType<ArtimationRunnerClaimControl>(await run.Service.ClaimAsync(run.Request, f.Target, run.Envelope, ct));
        Assert.False(claim.WasReplay); Assert.Equal(run.JobId, claim.JobId); Assert.Equal(f.Target, claim.TargetOrganizationId);
        Assert.Equal(run.Envelope.RequestId, claim.RequestId); Assert.Equal(ArtimationJobStates.Dispatching, claim.JobState);
        var json = JsonSerializer.Serialize(claim);
        Assert.DoesNotContain("secretref:", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("ExecutablePlan", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("WorkloadIdentityFingerprint", json, StringComparison.OrdinalIgnoreCase);
        using var document = JsonDocument.Parse(json);
        Assert.Equal(16, document.RootElement.EnumerateObject().Count());
        await using (var restart = f.OpenTenant())
        {
            var attempt = Assert.Single(await restart.ArtimationJobAttempts.AsNoTracking().ToArrayAsync(ct));
            Assert.Equal(run.BindingId, attempt.WorkloadBindingId); Assert.Equal(run.IdentityFingerprint, attempt.WorkloadIdentityFingerprint);
            Assert.Equal(claim.AttemptId, attempt.Id); Assert.Equal(claim.LeaseToken, attempt.LeaseToken);
            Assert.Equal(run.Envelope.RequestId, attempt.WorkloadClaimRequestId);
            ArtimationRunnerClaimRequestFingerprint.RequireReceipt(attempt, f.Target, run.BindingId, run.IdentityFingerprint, run.Envelope);
            Assert.Single(await restart.ArtimationJobTransitions.AsNoTracking().Where(value => value.ReasonCode == "dispatch.lease.acquired").ToArrayAsync(ct));
        }
        var history = await RunnerClaimHistoryAsync(f, ct);
        var replay = Assert.IsType<ArtimationRunnerClaimControl>(await run.Service.ClaimAsync(run.Request, f.Target, run.Envelope, ct));
        Assert.Equal(claim with { WasReplay = true }, replay); Assert.Equal(history, await RunnerClaimHistoryAsync(f, ct));
        await using var central = await f.ControlPlanes.OpenAsync(ct);
        var capacity = Assert.Single(await central.Db.ArtimationRunnerCapacityLeases.AsNoTracking().ToArrayAsync(ct));
        Assert.Null(capacity.ReleasedAtUtc); Assert.Equal(claim.AttemptId, capacity.AttemptId); Assert.Equal(claim.LeaseToken, capacity.LeaseToken);
        Assert.Equal(claim.JobId, capacity.JobId); Assert.Equal(f.Target, capacity.TargetOrganizationId);
    });

    [Fact]
    public Task PostgreSql_simultaneous_same_request_selects_distinct_legacy_jobs_and_only_loser_provisional_capacity_is_released() => RunAsync(async (f, ct) =>
    {
        await using var run = await RunnerClaimHarness.CreateAsync(f, true, null, ct);
        var secondJob = await run.QueueAdditionalAsync(true, ct);
        var proof = await run.ProofAsync(ct); var barrier = new RunnerClaimTwoSaveBarrier(run.Envelope.RequestId);
        await using var firstDb = f.OpenTenant(barrier); await using var secondDb = f.OpenTenant(barrier);
        await using var firstCentral = await f.ControlPlanes.OpenAsync(ct); await using var secondCentral = await f.ControlPlanes.OpenAsync(ct);
        var firstDispatcher = new ArtimationDispatcherTenantService(new(firstCentral.Db), new(firstCentral.Db), f.Authority);
        var secondDispatcher = new ArtimationDispatcherTenantService(new(secondCentral.Db), new(secondCentral.Db), f.Authority);
        Task<ArtimationRunnerRequestDispatchResult> Claim(ArtimationDispatcherTenantService dispatcher, TenantDbContext db) =>
            dispatcher.ClaimNextForRequestAsync(db, proof, (job, attempt, eligible, capacity, token) =>
                run.RequireAdmissionAsync(proof, job, attempt, eligible, capacity, token), ct);
        var first = Claim(firstDispatcher, firstDb);
        Task<ArtimationRunnerRequestDispatchResult>? second = null;
        ArtimationRunnerRequestDispatchResult[] results;
        try
        {
            await AwaitRunnerClaimGateAsync(barrier.FirstEntered.Task, first, ct);
            second = Claim(secondDispatcher, secondDb);
            results = await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(30), ct);
        }
        finally
        {
            barrier.Release();
            // Preserve the original race failure while awaiting both bounded owned operations
            // before their contexts/temporary databases are disposed.
            if (!first.IsCompleted) { try { await first; } catch { } }
            if (second is not null && !second.IsCompleted) { try { await second; } catch { } }
        }
        Assert.Equal(2, barrier.Arrivals); Assert.Equal(2, barrier.SelectedJobs.Distinct().Count());
        Assert.Contains(run.JobId, barrier.SelectedJobs); Assert.Contains(secondJob, barrier.SelectedJobs);
        Assert.Single(results, value => !value.WasReplay); Assert.Single(results, value => value.WasReplay);
        var winner = Assert.IsType<ArtimationDispatchLease>(results[0].Lease);
        Assert.Equal(winner.JobId, results[1].Lease!.JobId); Assert.Equal(winner.AttemptId, results[1].Lease!.AttemptId);
        Assert.Equal(winner.LeaseToken, results[1].Lease!.LeaseToken);
        Assert.Null(firstDb.Database.CurrentTransaction); Assert.Null(secondDb.Database.CurrentTransaction);
        Assert.False(firstDb.ChangeTracker.HasChanges()); Assert.False(secondDb.ChangeTracker.HasChanges());
        await using var restart = f.OpenTenant();
        var attempt = Assert.Single(await restart.ArtimationJobAttempts.AsNoTracking().ToArrayAsync(ct));
        Assert.Equal(winner.AttemptId, attempt.Id); Assert.Equal(run.Envelope.RequestId, attempt.WorkloadClaimRequestId);
        var jobs = await restart.ArtimationJobs.AsNoTracking().ToArrayAsync(ct);
        var committedJob = Assert.Single(jobs, value => value.State == ArtimationJobStates.Dispatching);
        var losingJob = Assert.Single(jobs, value => value.State == ArtimationJobStates.Queued);
        Assert.Equal(winner.JobId, committedJob.Id); Assert.Equal(1, committedJob.AttemptCount); Assert.Equal(0, losingJob.AttemptCount);
        Assert.Single(await restart.ArtimationJobTransitions.AsNoTracking().Where(value => value.ReasonCode == "dispatch.lease.acquired").ToArrayAsync(ct));
        await using var central = await f.ControlPlanes.OpenAsync(ct);
        var capacities = await central.Db.ArtimationRunnerCapacityLeases.AsNoTracking().ToArrayAsync(ct); Assert.Equal(2, capacities.Length);
        var active = Assert.Single(capacities, value => value.ReleasedAtUtc == null);
        var released = Assert.Single(capacities, value => value.ReleasedAtUtc != null);
        Assert.Equal(winner.JobId, active.JobId); Assert.Equal(winner.AttemptId, active.AttemptId); Assert.Equal(winner.LeaseToken, active.LeaseToken);
        Assert.Equal(losingJob.Id, released.JobId); Assert.NotEqual(winner.AttemptId, released.AttemptId);
        Assert.NotEqual(winner.LeaseToken, released.LeaseToken); Assert.Equal("dispatch.tenant_persistence_conflict", released.ReleaseReason);
        Assert.False(await restart.ArtimationJobAttempts.AnyAsync(value => value.Id == released.AttemptId, ct));
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_grant_revocation_after_request_Save_rolls_back_receipt_and_releases_only_new_provisional_capacity(bool legacy) => RunAsync(async (f, ct) =>
    {
        var gate = new RunnerClaimSavedGate();
        await using var run = await RunnerClaimHarness.CreateAsync(f, legacy, gate, ct);
        var original = await RunnerClaimHistoryAsync(f, ct); gate.Armed = true;
        var pending = run.Service.ClaimAsync(run.Request, f.Target, run.Envelope, ct);
        try
        {
            await AwaitRunnerClaimGateAsync(gate.Entered.Task, pending, ct);
            Assert.Equal(1, gate.Calls); Assert.NotNull(gate.Context!.Database.CurrentTransaction);
            Assert.Equal(original, await RunnerClaimHistoryAsync(f, ct));
            await using var writer = await f.ControlPlanes.OpenAsync(ct);
            var grant = await writer.Db.ThirdPartyAccessGrants.SingleAsync(value => value.Id == f.AccessGrantId, ct);
            grant.IsActive = false; grant.RevokedAtUtc = DateTime.UtcNow; await writer.Db.SaveChangesAsync(ct);
            gate.Release.TrySetResult(true);
            var denial = await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(() => pending); Assert.Equal(403, denial.StatusCode);
        }
        finally { gate.Release.TrySetResult(true); if (!pending.IsCompleted) { try { await pending; } catch (ArtimationRunnerWorkloadException) { } } }
        Assert.Equal(original, await RunnerClaimHistoryAsync(f, ct));
        await using var central = await f.ControlPlanes.OpenAsync(ct);
        var capacity = Assert.Single(await central.Db.ArtimationRunnerCapacityLeases.AsNoTracking().ToArrayAsync(ct));
        Assert.NotNull(capacity.ReleasedAtUtc); Assert.Equal("dispatch.tenant_commit_failed", capacity.ReleaseReason);
        Assert.Equal(f.Target, capacity.TargetOrganizationId); Assert.Equal(run.JobId, capacity.JobId);
        await using var restart = f.OpenTenant(); Assert.Empty(await restart.ArtimationJobAttempts.AsNoTracking().ToArrayAsync(ct));
        Assert.Equal(ArtimationJobStates.Queued, (await restart.ArtimationJobs.AsNoTracking().SingleAsync(ct)).State);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_real_durable_commit_callback_failure_retains_exact_capacity_and_request_replay_without_reminting(bool legacy) => RunAsync(async (f, ct) =>
    {
        var fault = new RunnerClaimCommitFault(afterCommit: true) { Armed = true };
        await using var run = await RunnerClaimHarness.CreateAsync(f, legacy, null, ct);
        var proof = await run.ProofAsync(ct);
        await using var db = f.OpenTenant(fault);
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => run.Dispatcher.ClaimNextForRequestAsync(db, proof,
            (job, attempt, eligible, capacity, token) => run.RequireAdmissionAsync(proof, job, attempt, eligible, capacity, token), ct));
        Assert.Equal("Synthetic request durable commit callback failure.", error.Message); Assert.Equal(1, fault.Calls);
        Assert.Null(db.Database.CurrentTransaction); Assert.False(db.ChangeTracker.HasChanges());
        await using (var outside = f.OpenTenant())
        {
            var attempt = Assert.Single(await outside.ArtimationJobAttempts.AsNoTracking().ToArrayAsync(ct));
            Assert.Equal(run.Envelope.RequestId, attempt.WorkloadClaimRequestId); Assert.Equal(run.BindingId, attempt.WorkloadBindingId);
            Assert.Equal(ArtimationAttemptStates.Dispatching, attempt.State);
            await using var central = await f.ControlPlanes.OpenAsync(ct);
            var capacity = Assert.Single(await central.Db.ArtimationRunnerCapacityLeases.AsNoTracking().ToArrayAsync(ct));
            Assert.Null(capacity.ReleasedAtUtc); Assert.Equal(attempt.Id, capacity.AttemptId); Assert.Equal(attempt.LeaseToken, capacity.LeaseToken);
        }
        var original = await RunnerClaimHistoryAsync(f, ct);
        var replay = Assert.IsType<ArtimationRunnerClaimControl>(await run.Service.ClaimAsync(run.Request, f.Target, run.Envelope, ct));
        Assert.True(replay.WasReplay); Assert.Equal(run.JobId, replay.JobId); Assert.Equal(original, await RunnerClaimHistoryAsync(f, ct));
        await using var verify = f.OpenTenant(); var originalAttempt = await verify.ArtimationJobAttempts.AsNoTracking().SingleAsync(ct);
        Assert.Equal(originalAttempt.Id, replay.AttemptId); Assert.Equal(originalAttempt.LeaseToken, replay.LeaseToken);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_request_commit_initiation_failure_rolls_back_and_same_context_retry_preserves_bounded_uncertain_capacity(bool legacy) => RunAsync(async (f, ct) =>
    {
        var fault = new RunnerClaimCommitFault(afterCommit: false) { Armed = true };
        await using var run = await RunnerClaimHarness.CreateAsync(f, legacy, null, ct);
        var proof = await run.ProofAsync(ct); var original = await RunnerClaimHistoryAsync(f, ct);
        await using var db = f.OpenTenant(fault);
        Task<ArtimationRunnerRequestDispatchResult> Claim() => run.Dispatcher.ClaimNextForRequestAsync(db, proof,
            (job, attempt, eligible, capacity, token) => run.RequireAdmissionAsync(proof, job, attempt, eligible, capacity, token), ct);
        var failure = await Assert.ThrowsAsync<InvalidOperationException>(() => Claim());
        Assert.Equal("Synthetic request commit initiation failure.", failure.Message); Assert.Equal(1, fault.Calls);
        Assert.Null(db.Database.CurrentTransaction); Assert.Empty(db.ChangeTracker.Entries());
        Assert.Equal(original, await RunnerClaimHistoryAsync(f, ct));
        Guid uncertainAttempt;
        await using (var central = await f.ControlPlanes.OpenAsync(ct))
        {
            var provisional = Assert.Single(await central.Db.ArtimationRunnerCapacityLeases.AsNoTracking().ToArrayAsync(ct));
            uncertainAttempt = provisional.AttemptId; Assert.Null(provisional.ReleasedAtUtc); Assert.True(provisional.ExpiresAtUtc > DateTime.UtcNow);
        }
        // The runtime cannot distinguish every post-initiation exception from a durable
        // commit. It conservatively retains that exact bounded reservation; no guessed release.
        var retry = await Claim(); Assert.False(retry.WasReplay); Assert.NotNull(retry.Lease);
        Assert.Null(db.Database.CurrentTransaction); Assert.False(db.ChangeTracker.HasChanges());
        await using var restart = f.OpenTenant(); var attempt = Assert.Single(await restart.ArtimationJobAttempts.AsNoTracking().ToArrayAsync(ct));
        Assert.Equal(retry.Lease!.AttemptId, attempt.Id); Assert.NotEqual(uncertainAttempt, attempt.Id);
        Assert.Equal(run.Envelope.RequestId, attempt.WorkloadClaimRequestId); Assert.Equal(1, attempt.AttemptNumber);
        Assert.Single(await restart.ArtimationJobTransitions.AsNoTracking().Where(value => value.ReasonCode == "dispatch.lease.acquired").ToArrayAsync(ct));
        await using var fresh = await f.ControlPlanes.OpenAsync(ct);
        var capacities = await fresh.Db.ArtimationRunnerCapacityLeases.AsNoTracking().ToArrayAsync(ct);
        Assert.Equal(2, capacities.Length); Assert.All(capacities, value => { Assert.Null(value.ReleasedAtUtc); Assert.True(value.ExpiresAtUtc > DateTime.UtcNow); });
        Assert.Contains(capacities, value => value.AttemptId == uncertainAttempt); Assert.Contains(capacities, value => value.AttemptId == attempt.Id && value.LeaseToken == attempt.LeaseToken);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_source_or_legacy_revocation_waits_for_final_authenticated_claim_handoff_then_same_request_denies(bool legacy) => RunAsync(async (f, ct) =>
    {
        var gate = new RunnerFinalAuthorityResultGate { Armed = true };
        await using var run = await RunnerClaimHarness.CreateAsync(f, legacy, null, ct, new RunnerGuardControlPlanes(f, gate));
        gate.Ready = () => run.Tenants.HasFinalDeliveryFence;
        var pending = run.Service.ClaimAsync(run.Request, f.Target, run.Envelope, ct);
        Task<int>? revoke = null;
        try
        {
            await AwaitRunnerClaimGateAsync(gate.Entered.Task, pending, ct); Assert.Equal(1, gate.Calls);
            await using var writer = await f.OpenConnectionAsync(legacy, ct);
            await using var command = writer.CreateCommand(); command.CommandTimeout = 15;
            command.CommandText = legacy ? "UPDATE artimation_connections SET \"Status\"='Disabled', \"ConcurrencyToken\"=@token WHERE \"Id\"=@id"
                : "UPDATE application_user_sync_sources SET \"ConcurrencyToken\"=@token WHERE \"Id\"=@id";
            command.Parameters.AddWithValue("token", Guid.NewGuid()); command.Parameters.AddWithValue("id", legacy ? f.LegacyId : f.SourceId);
            revoke = command.ExecuteNonQueryAsync(ct); await f.WaitForBlockingAsync(writer.ProcessID, ct); Assert.False(revoke.IsCompleted);
            gate.Release.TrySetResult(true);
            var claim = Assert.IsType<ArtimationRunnerClaimControl>(await pending.WaitAsync(TimeSpan.FromSeconds(20), ct));
            Assert.False(claim.WasReplay); Assert.Equal(run.JobId, claim.JobId);
            Assert.Equal(1, await revoke.WaitAsync(TimeSpan.FromSeconds(15), ct));
        }
        finally { gate.Release.TrySetResult(true); if (!pending.IsCompleted) await pending; if (revoke is not null && !revoke.IsCompleted) await revoke; }
        var original = await RunnerClaimHistoryAsync(f, ct);
        var denial = await Assert.ThrowsAsync<ArtimationPolicyException>(() => run.Service.ClaimAsync(run.Request, f.Target, run.Envelope, ct));
        Assert.Equal(legacy ? "artimation.connection.execution.invalid" : "artimation.connection.source.not_current", denial.Code);
        var denialContext = new Microsoft.AspNetCore.Http.DefaultHttpContext();
        var response = Assert.IsType<Microsoft.AspNetCore.Http.HttpResults.ProblemHttpResult>(
            await Arty.Api.Endpoints.ArtimationRunnerLeaseOperationEndpoints.ExecuteAsync(denialContext,
                () => Task.FromException<Microsoft.AspNetCore.Http.IResult>(denial)));
        Assert.Equal(409, response.StatusCode); Assert.Equal(denial.Code, response.ProblemDetails.Title);
        Assert.Equal("no-store", denialContext.Response.Headers.CacheControl.ToString());
        Assert.Equal(original, await RunnerClaimHistoryAsync(f, ct));
        await using var central = await f.ControlPlanes.OpenAsync(ct);
        var capacity = Assert.Single(await central.Db.ArtimationRunnerCapacityLeases.AsNoTracking().ToArrayAsync(ct));
        Assert.Null(capacity.ReleasedAtUtc); Assert.Equal(run.JobId, capacity.JobId);
        await using var restart = f.OpenTenant(); Assert.Single(await restart.ArtimationJobAttempts.AsNoTracking().ToArrayAsync(ct));
    });

    [Fact]
    public Task PostgreSql_request_claim_preserves_dirty_tracker_and_caller_transaction_before_any_claim_or_capacity() => RunAsync(async (f, ct) =>
    {
        await using var run = await RunnerClaimHarness.CreateAsync(f, false, null, ct);
        var proof = await run.ProofAsync(ct); await using var db = f.OpenTenant(); var guardCalls = 0;
        Task Guard(ArtimationJob job, ArtimationJobAttempt attempt, ArtimationRunnerDescriptor eligible, bool capacity, CancellationToken token)
        { guardCalls++; throw new InvalidOperationException("Invalid caller unit of work must reject before admission guard."); }
        var audit = f.Audit("acceptance.claim.caller-owned");
        await using (var caller = await db.Database.BeginTransactionAsync(ct))
        {
            db.ArtimationAuditEvents.Add(audit); await db.SaveChangesAsync(ct);
            var denied = await Assert.ThrowsAsync<ArtimationDispatchException>(() => run.Dispatcher.ClaimNextForRequestAsync(db, proof, Guard, ct));
            Assert.Equal("artimation.dispatch.unit_of_work.invalid", denied.Code); Assert.Same(caller, db.Database.CurrentTransaction);
            Assert.Equal(EntityState.Unchanged, db.Entry(audit).State); Assert.Equal(0, guardCalls);
            await using (var outside = f.OpenTenant()) Assert.Empty(await outside.ArtimationAuditEvents.Where(value => value.Id == audit.Id).ToArrayAsync(ct));
            await caller.CommitAsync(ct);
        }
        db.ChangeTracker.Clear(); var pending = f.Audit("acceptance.claim.pending"); db.ArtimationAuditEvents.Add(pending);
        var dirty = await Assert.ThrowsAsync<ArtimationDispatchException>(() => run.Dispatcher.ClaimNextForRequestAsync(db, proof, Guard, ct));
        Assert.Equal("artimation.dispatch.unit_of_work.invalid", dirty.Code); Assert.Equal(EntityState.Added, db.Entry(pending).State);
        Assert.Same(pending, Assert.Single(db.ChangeTracker.Entries<ArtimationAuditEvent>()).Entity); Assert.Equal(0, guardCalls);
        await using var restart = f.OpenTenant(); Assert.Empty(await restart.ArtimationJobAttempts.AsNoTracking().ToArrayAsync(ct));
        Assert.Equal(audit.Id, (await restart.ArtimationAuditEvents.SingleAsync(value => value.Id == audit.Id, ct)).Id);
        Assert.False(await restart.ArtimationAuditEvents.AnyAsync(value => value.Id == pending.Id, ct));
        await using var central = await f.ControlPlanes.OpenAsync(ct); Assert.Empty(await central.Db.ArtimationRunnerCapacityLeases.ToArrayAsync(ct));
    });
}