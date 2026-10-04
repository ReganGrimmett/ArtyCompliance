using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using Arty.Api.Services.Authentication;
using Arty.Application.Artimation.Orchestration;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Theory]
    [InlineData(false)][InlineData(true)]
    public Task PostgreSql_request_settlement_proves_original_claim_after_recovery_and_restart_without_writes(bool legacy) => RunAsync(async (f, ct) =>
    {
        var writes = new SettlementWriteGuard();
        await using var run = await RunnerClaimHarness.CreateAsync(f, legacy, writes, ct);
        var claim = Assert.IsType<Arty.Api.Services.Artimation.ArtimationRunnerClaimControl>(await run.Service.ClaimAsync(run.Request, f.Target, run.Envelope, ct));
        Assert.Null(await ReadRequestSettlementAsync(f, run, run.Envelope.RequestId, ct));
        await ExpireRequestSettlementClaimAsync(f, claim.AttemptId, ct);
        Assert.Equal(1, (await RecoverRequestSettlementClaimAsync(f, run, ct)).RecoveredCount);
        await using (var writer = await f.ControlPlanes.OpenAsync(ct))
        {
            (await writer.Db.ThirdPartyAccessGrants.SingleAsync(v => v.Id == f.AccessGrantId, ct)).IsActive = false;
            (await writer.Db.ApplicationUserSyncSources.SingleAsync(v => v.Id == f.SourceId, ct)).ConcurrencyToken = Guid.NewGuid();
            await writer.Db.SaveChangesAsync(ct);
        }
        await using (var db = f.OpenTenant())
        { (await db.ArtimationConnections.SingleAsync(v => v.Id == (legacy ? f.LegacyId : f.RuntimeId), ct)).Status = "Disabled"; await db.SaveChangesAsync(ct); }
        var history = await RunnerClaimHistoryAsync(f, ct); writes.Armed = true;
        var receipt = Assert.IsType<ArtimationRunnerRequestSettlementControl>(await ReadRequestSettlementAsync(f, run, claim.RequestId, ct));
        Assert.Equal("LeaseLost", receipt.AttemptState); Assert.Equal(claim.AttemptId, receipt.AttemptId);
        Assert.Equal(ArtimationRunnerClaimLeaseFingerprint.Compute(claim.RequestId, claim.TargetOrganizationId, claim.JobId,
            claim.AttemptId, claim.ExecutionId, claim.RunnerInstanceId, claim.AttemptNumber, claim.LeaseToken,
            claim.ProtocolVersion, claim.ApplicationVersion, claim.BuildSha256, claim.TimeoutSeconds), receipt.LeaseFingerprint);
        Assert.Equal(receipt, await ReadRequestSettlementAsync(f, run, claim.RequestId, ct));
        Assert.Equal(history, await RunnerClaimHistoryAsync(f, ct)); Assert.Equal(0, writes.Calls);
        Assert.All(run.Tenants.Created, db => { try { Assert.Null(db.Database.CurrentTransaction); } catch (ObjectDisposedException) { } });
    });
    [Fact]
    public Task PostgreSql_request_settlement_of_original_expired_attempt_remains_valid_after_a_new_attempt_is_claimed() => RunAsync(async (f, ct) =>
    {
        await using var run = await RunnerClaimHarness.CreateAsync(f, false, null, ct);
        var original = Assert.IsType<Arty.Api.Services.Artimation.ArtimationRunnerClaimControl>(await run.Service.ClaimAsync(run.Request, f.Target, run.Envelope, ct));
        await ExpireRequestSettlementClaimAsync(f, original.AttemptId, ct); await RecoverRequestSettlementClaimAsync(f, run, ct);
        await using (var db = f.OpenTenant())
        { var job = await db.ArtimationJobs.SingleAsync(ct); job.NextAttemptAtUtc = DateTime.UtcNow.AddSeconds(-1); job.ConcurrencyToken = Guid.NewGuid(); await db.SaveChangesAsync(ct); }
        var next = Assert.IsType<Arty.Api.Services.Artimation.ArtimationRunnerClaimControl>(await run.Service.ClaimAsync(run.Request, f.Target, run.Envelope with { RequestId = Guid.NewGuid() }, ct));
        Assert.Equal(original.AttemptNumber + 1, next.AttemptNumber); Assert.NotEqual(original.AttemptId, next.AttemptId);
        var history = await RunnerClaimHistoryAsync(f, ct);
        var proof = Assert.IsType<ArtimationRunnerRequestSettlementControl>(await ReadRequestSettlementAsync(f, run, original.RequestId, ct));
        Assert.Equal(original.AttemptId, proof.AttemptId); Assert.Equal("LeaseLost", proof.AttemptState);
        Assert.Null(await ReadRequestSettlementAsync(f, run, next.RequestId, ct)); Assert.Equal(history, await RunnerClaimHistoryAsync(f, ct));
    });
    [Theory]
    [InlineData("marker")][InlineData("user")][InlineData("time")][InlineData("connection")]
    public Task PostgreSql_request_settlement_rejects_corrupted_private_history_or_immutable_version(string corruption) => RunAsync(async (f, ct) =>
    {
        await using var run = await RunnerClaimHarness.CreateAsync(f, false, null, ct);
        var claim = Assert.IsType<Arty.Api.Services.Artimation.ArtimationRunnerClaimControl>(await run.Service.ClaimAsync(run.Request, f.Target, run.Envelope, ct));
        await ExpireRequestSettlementClaimAsync(f, claim.AttemptId, ct); await RecoverRequestSettlementClaimAsync(f, run, ct);
        await using (var db = f.OpenTenant())
        {
            if (corruption == "marker") await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE artimation_job_transitions SET \"ReasonCode\"={"dispatch.failed"} WHERE \"AttemptId\"={claim.AttemptId} AND \"ReasonCode\"={"recovery.lease_lost.retry_queued"}", ct);
            else if (corruption == "user") await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE artimation_job_transitions SET \"UserId\"={f.UserId} WHERE \"AttemptId\"={claim.AttemptId} AND \"ReasonCode\"={"recovery.lease_lost.retry_queued"}", ct);
            else if (corruption == "time") await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE artimation_job_transitions SET \"OccurredAtUtc\"={DateTime.UtcNow.AddDays(1)} WHERE \"AttemptId\"={claim.AttemptId} AND \"ReasonCode\"={"recovery.lease_lost.retry_queued"}", ct);
            else
            {
                var binding = await db.ArtimationExecutionBindings.AsNoTracking().SingleAsync(ct);
                await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE artimation_connection_versions SET \"Fingerprint\"={new string('f', 64)} WHERE \"Id\"={binding.ConnectionVersionId}", ct);
            }
        }
        var history = await RunnerClaimHistoryAsync(f, ct);
        var error = await Assert.ThrowsAsync<ArtimationDispatchException>(() => ReadRequestSettlementAsync(f, run, claim.RequestId, ct));
        Assert.Equal("artimation.runner.settlement.proof_required", error.Code); Assert.Equal(history, await RunnerClaimHistoryAsync(f, ct));
    });
    [Theory]
    [InlineData("unknown")][InlineData("active")][InlineData("build")]
    public Task PostgreSql_request_settlement_never_infers_closed_state_from_absence_or_active_claim(string kind) => RunAsync(async (f, ct) =>
    {
        await using var run = await RunnerClaimHarness.CreateAsync(f, false, null, ct);
        var claim = Assert.IsType<Arty.Api.Services.Artimation.ArtimationRunnerClaimControl>(await run.Service.ClaimAsync(run.Request, f.Target, run.Envelope, ct));
        var history = await RunnerClaimHistoryAsync(f, ct);
        if (kind == "build")
            await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(() => ReadRequestSettlementAsync(f, run, claim.RequestId, ct, new(run.Envelope.ProtocolVersion, run.Envelope.ApplicationVersion, new string('f', 64))));
        else Assert.Null(await ReadRequestSettlementAsync(f, run, kind == "unknown" ? Guid.NewGuid() : claim.RequestId, ct));
        Assert.Equal(history, await RunnerClaimHistoryAsync(f, ct));
    });
    private static async Task<ArtimationRunnerRequestSettlementControl?> ReadRequestSettlementAsync(Fixture f, RunnerClaimHarness run, Guid request, CancellationToken ct, ArtimationRunnerRecoveryRequest? envelope = null)
    {
        await using var central = await f.ControlPlanes.OpenAsync(ct);
        var identity = new ArtimationRunnerWorkloadIdentityResolver(central.Db, new(central.Db));
        var service = new ArtimationRunnerRequestSettlementService(identity, f.ControlPlanes, run.Tenants, new(identity, f.ControlPlanes, run.Tenants));
        return await service.ReadAsync(run.Request, f.Target, request, envelope ?? new(run.Envelope.ProtocolVersion, run.Envelope.ApplicationVersion, run.Envelope.BuildSha256), ct);
    }
    private static async Task<ArtimationRunnerRecoveryControl> RecoverRequestSettlementClaimAsync(Fixture f, RunnerClaimHarness run, CancellationToken ct)
    {
        await using var central = await f.ControlPlanes.OpenAsync(ct);
        var identity = new ArtimationRunnerWorkloadIdentityResolver(central.Db, new(central.Db));
        var service = new ArtimationRunnerRecoveryService(identity, f.ControlPlanes, run.Tenants, new(identity, f.ControlPlanes, run.Tenants), new(new(central.Db), new(central.Db), f.Authority));
        return await service.RecoverAsync(run.Request, f.Target, new(run.Envelope.ProtocolVersion, run.Envelope.ApplicationVersion, run.Envelope.BuildSha256), ct);
    }
    private static async Task ExpireRequestSettlementClaimAsync(Fixture f, Guid attemptId, CancellationToken ct)
    {
        await using var db = f.OpenTenant(); var attempt = await db.ArtimationJobAttempts.SingleAsync(v => v.Id == attemptId, ct);
        attempt.LeaseExpiresAtUtc = DateTime.UtcNow.AddMinutes(-1); attempt.ConcurrencyToken = Guid.NewGuid(); await db.SaveChangesAsync(ct);
    }
    private sealed class SettlementWriteGuard : SaveChangesInterceptor
    {
        internal bool Armed; internal int Calls;
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        { if (Armed) { Calls++; throw new InvalidOperationException("Settlement must never save caller or tenant changes."); } return ValueTask.FromResult(result); }
    }
}