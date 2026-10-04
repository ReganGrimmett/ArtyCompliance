using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationConnectionSourceAdmissionPostgreSqlTests
{
    [Fact]
    public Task PostgreSql_script_unhanded_claim_outage_preserves_concurrent_cancellation_and_recovery() => RunAsync(async (f, ct) =>
    {
        await using var script = await ScriptClaimFixture.CreateAsync(f, new ControlledSecretResolver(), ct);
        Guid? cancelledAttempt = null;
        Guid? cancelledLease = null;
        Guid cancelledToken = Guid.Empty;
        var hooks = new ClaimCommitHooks(afterCommit: _ =>
        {
            f.ControlPlanes.BeforeNextOpen(async hookCt =>
            {
                await using var cancelDb = f.OpenTenant();
                var current = await cancelDb.Set<ArtimationScriptTestRun>().SingleAsync(hookCt);
                Assert.Equal(ArtimationScriptTestRunStates.Running, current.State);
                cancelledAttempt = current.AttemptId;
                cancelledLease = current.LeaseToken;
                var actor = new ArtimationActorContext(current.RequestedByUserId,
                    current.RequestedActorOrganizationId, current.TargetOrganizationId,
                    current.RequestedAccessPath, current.RequestedDesignation, current.RequestedAccessGrantId);
                var cancelled = await script.Service.CancelAsync(cancelDb,
                    new(current.ScriptDefinitionId, f.Target, current.Id, current.ConcurrencyToken, actor), hookCt);
                Assert.True(cancelled.CancellationRequested);
                cancelledToken = cancelled.ConcurrencyToken;
                throw new ArtimationConnectionAuthorityUnavailableException();
            });
            return Task.CompletedTask;
        });
        await using (var claimDb = f.OpenTenant(hooks))
        {
            ArtimationScriptTestRunLease? handedOff = null;
            var error = await Assert.ThrowsAsync<ArtimationScriptTestRunException>(async () =>
                handedOff = await script.ClaimAsync(claimDb, ct));
            Assert.Equal(503, error.StatusCode);
            Assert.Null(handedOff);
            Assert.Null(claimDb.Database.CurrentTransaction);
        }
        await using (var restart = f.OpenTenant())
        {
            var preserved = await restart.Set<ArtimationScriptTestRun>().SingleAsync(ct);
            Assert.Equal(ArtimationScriptTestRunStates.Running, preserved.State);
            Assert.Equal(script.Queued.ExecutionId, preserved.ExecutionId);
            Assert.Equal(cancelledToken, preserved.ConcurrencyToken);
            Assert.NotNull(cancelledAttempt);
            Assert.Equal(cancelledAttempt, preserved.AttemptId);
            Assert.NotNull(cancelledLease);
            Assert.Equal(cancelledLease, preserved.LeaseToken);
            Assert.NotNull(preserved.StartedAtUtc);
            Assert.NotNull(preserved.CancellationRequestedAtUtc);
            Assert.Null(preserved.CompletedAtUtc);
            Assert.Null(preserved.TestSnapshotId);
            Assert.Single(await restart.ArtimationAuditEvents.Where(value => value.EventType == "artimation.script.test_run_claimed").ToArrayAsync(ct));
            Assert.Single(await restart.ArtimationAuditEvents.Where(value => value.EventType == "artimation.script.test_run_cancel_requested").ToArrayAsync(ct));
            Assert.Empty(await restart.ArtimationAuditEvents.Where(value => value.EventType == "artimation.script.test_run_claim_requeued").ToArrayAsync(ct));
            await AssertScriptMetadataSanitizedAsync(restart, ct);
        }
        await using (var control = f.OpenControl())
        {
            var released = await control.ArtimationRunnerCapacityLeases.SingleAsync(ct);
            Assert.Equal(cancelledAttempt, released.AttemptId);
            Assert.Equal(cancelledLease, released.LeaseToken);
            Assert.NotNull(released.ReleasedAtUtc);
            Assert.Equal("script_test.authority_unavailable_before_handoff", released.ReleaseReason);
        }
        await f.RevokeSourceAsync(ct);
        await using (var recoveryDb = f.OpenTenant())
        {
            var recoverable = await recoveryDb.Set<ArtimationScriptTestRun>().SingleAsync(ct);
            recoverable.LeaseExpiresAtUtc = DateTime.UtcNow.AddSeconds(-1);
            recoverable.ConcurrencyToken = Guid.NewGuid();
            await recoveryDb.SaveChangesAsync(ct);
            Assert.Equal(1, await script.Service.RecoverExpiredAsync(recoveryDb, f.Target, ct));
        }
        await using var recovered = f.OpenTenant();
        var terminal = await recovered.Set<ArtimationScriptTestRun>().SingleAsync(ct);
        Assert.Equal(ArtimationScriptTestRunStates.Cancelled, terminal.State);
        Assert.Equal("artimation.script.test.cancelled", terminal.FailureCode);
        Assert.Equal(cancelledAttempt, terminal.AttemptId);
        Assert.Null(terminal.LeaseExpiresAtUtc);
        Assert.Null(terminal.TestSnapshotId);
        Assert.NotNull(terminal.CompletedAtUtc);
        Assert.Single(await recovered.ArtimationAuditEvents.Where(value => value.EventType == "artimation.script.test_run_recovered").ToArrayAsync(ct));
        Assert.Empty(await recovered.ArtimationAuditEvents.Where(value => value.EventType == "artimation.script.test_run_claim_requeued").ToArrayAsync(ct));
    });
}