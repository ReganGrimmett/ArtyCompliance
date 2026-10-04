using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Arty.Infrastructure.Artimation.Runner;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationRunnerSettlementPollerTests
{
    [Theory]
    [InlineData("exact")][InlineData("absent")][InlineData("foreign")][InlineData("unavailable")]
    public async Task Recovery_counts_are_not_acknowledgment_and_exact_receipt_never_replays_native_work(string kind)
    {
        await using var f = new ArtimationRunnerSelectorTestDirectory(2); var lease = f.Claim(Guid.NewGuid());
        await using (var prior = await f.OpenAsync())
        { await prior.PersistPendingAsync(f.Target, lease.RequestId, default); await prior.PersistNativeMayHaveBegunAsync(lease, default); }
        await using var restart = await f.OpenAsync(); var transport = new Transport(f, lease, kind);
        var poller = new ArtimationRunnerSerialPoller(f.Host, f.Polling with { MaximumCycles = 1 }, transport, restart,
            (_, _) => throw new InvalidOperationException("Old native work must not replay."), (_, _) => Task.CompletedTask, TimeProvider.System);
        var result = await poller.RunAsync();
        Assert.Equal(kind == "exact", result.TerminalAcknowledged);
        Assert.Equal(lease.RequestId, Assert.Single(transport.Settlements)); Assert.Equal(1, transport.Recoveries);
        Assert.Equal(f.Host.TargetOrganizationIds[1], Assert.Single(transport.Claims));
        Assert.Equal(kind == "exact" ? ArtimationRunnerSelectorRules.Idle : ArtimationRunnerSelectorRules.NativeMayHaveBegun, restart.Snapshot.Targets[0].Phase);
        if (kind != "exact") Assert.Equal(lease.RequestId, restart.Snapshot.Targets[0].RequestId);
    }
    private sealed class Transport(ArtimationRunnerSelectorTestDirectory f, ArtimationRunnerClaimControl lease, string kind) : IArtimationRunnerTransport, IArtimationRunnerRecoveryTransport
    {
        internal int Recoveries; internal List<Guid> Settlements = [], Claims = [];
        public Task<ArtimationRunnerExpiryRecovery> RecoverAsync(Guid target, CancellationToken ct = default)
        { Assert.Equal(f.Target, target); Recoveries++; return Task.FromResult(new ArtimationRunnerExpiryRecovery(100, 100)); }
        public Task<ArtimationRunnerRequestSettlement?> ReadSettlementAsync(Guid target, Guid request, CancellationToken ct = default)
        {
            Assert.Equal(f.Target, target); Settlements.Add(request);
            if (kind == "unavailable") throw new ArtimationRunnerHostException("artimation.runner.host.transport_unavailable");
            var receipt = ArtimationRunnerSettlementSelectorTests.Receipt(lease);
            return Task.FromResult<ArtimationRunnerRequestSettlement?>(kind == "absent" ? null : kind == "foreign" ? receipt with { RequestId = Guid.NewGuid() } : receipt);
        }
        public Task<ArtimationRunnerDescriptor> SelfAsync(CancellationToken ct = default) => Task.FromResult(Registration());
        public Task<ArtimationRunnerDescriptor> RegistryHeartbeatAsync(ArtimationRunnerDescriptor current, CancellationToken ct = default) => Task.FromResult(Registration());
        private ArtimationRunnerDescriptor Registration() => new(Guid.NewGuid(), f.Host.RunnerInstanceId, f.Host.RunnerType, "Organization", f.Target, ["Commercial"], f.Host.ApplicationVersion, f.Host.BuildSha256, 1, 1, true, DateTime.UtcNow, Guid.NewGuid());
        public Task<ArtimationRunnerClaimControl?> ClaimAsync(Guid target, Guid request, CancellationToken ct = default)
        { Claims.Add(target); return Task.FromResult<ArtimationRunnerClaimControl?>(null); }
        public Task<ArtimationDispatchControl> StartAsync(ArtimationRunnerClaimControl lease, CancellationToken ct = default) => throw new InvalidOperationException();
        public Task<ArtimationDispatchControl> HeartbeatAsync(ArtimationRunnerClaimControl lease, CancellationToken ct = default) => throw new InvalidOperationException();
        public Task<ArtimationRunnerAdmission> AdmitNextAsync(ArtimationRunnerClaimControl lease, CancellationToken ct = default) => throw new InvalidOperationException();
        public Task<ArtimationRunnerObservationReceipt> ObserveAsync(ArtimationRunnerClaimControl lease, ArtimationNativeActionResult result, CancellationToken ct = default) => throw new InvalidOperationException();
        public Task<ArtimationRunnerJobCompletion> CompleteAsync(ArtimationRunnerClaimControl lease, CancellationToken ct = default) => throw new InvalidOperationException();
    }
}