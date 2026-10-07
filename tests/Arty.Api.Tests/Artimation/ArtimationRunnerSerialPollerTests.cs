using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Arty.Infrastructure.Artimation.Runner;

namespace Arty.Api.Tests.Artimation;

/// <summary>Real file state plus local typed transport/lifecycle seam; no fake token grants real tenant/workload authority.</summary>
public sealed class ArtimationRunnerSerialPollerTests
{
    [Theory]
    [InlineData("artimation.runner.host.succeeded")]
    [InlineData("artimation.runner.host.failed")]
    public async Task Lost_claim_response_reuses_the_exact_disk_selector_and_binds_before_any_lifecycle(string reason)
    {
        await using var f = new ArtimationRunnerSelectorTestDirectory(); await using var state = await f.OpenAsync();
        var transport = new Transport(f) { LoseFirstClaim = true }; var calls = 0;
        var result = await Poller(f, state, transport, async (lease, _) =>
        {
            calls++; var snapshot = state.Snapshot.Targets[0];
            Assert.Equal(ArtimationRunnerSelectorRules.NativeMayHaveBegun, snapshot.Phase);
            Assert.Equal(lease.RequestId, snapshot.RequestId); Assert.Equal(lease.JobId, snapshot.JobId);
            Assert.Equal(ArtimationRunnerSelectorRules.LeaseFingerprint(lease), snapshot.LeaseFingerprint);
            var persisted = await File.ReadAllTextAsync(f.Path); Assert.DoesNotContain(lease.LeaseToken.ToString("D"), persisted);
            return new(reason, true);
        }, cycles: 1).RunAsync();
        Assert.True(result.TerminalAcknowledged); Assert.Equal(1, calls);
        Assert.Equal(2, transport.ClaimCalls.Count); Assert.Equal(transport.ClaimCalls[0], transport.ClaimCalls[1]);
        Assert.Equal(ArtimationRunnerSelectorRules.Idle, state.Snapshot.Targets[0].Phase);
    }
    [Fact]
    public async Task Native_begun_restart_never_reclaims_or_executes_and_does_not_hide_another_Target()
    {
        await using var f = new ArtimationRunnerSelectorTestDirectory(2); var lease = f.Claim(Guid.NewGuid());
        await using (var prior = await f.OpenAsync())
        { await prior.PersistPendingAsync(f.Target, lease.RequestId, default); await prior.PersistNativeMayHaveBegunAsync(lease, default); }
        await using var restart = await f.OpenAsync(); var transport = new Transport(f) { NoWork = true };
        var result = await Poller(f, restart, transport, (_, _) => throw new InvalidOperationException("Native restart is forbidden."), 1).RunAsync();
        Assert.False(result.TerminalAcknowledged); Assert.Equal("artimation.runner.host.selector_unresolved", result.ReasonCode);
        var call = Assert.Single(transport.ClaimCalls); Assert.Equal(f.Host.TargetOrganizationIds[1], call.Target);
        Assert.Equal(lease.RequestId, restart.Snapshot.Targets[0].RequestId);
        Assert.Equal(ArtimationRunnerSelectorRules.NativeMayHaveBegun, restart.Snapshot.Targets[0].Phase);
    }
    [Theory]
    [InlineData(403)]
    [InlineData(409)]
    [InlineData(503)]
    public async Task Denied_unavailable_or_reenrolled_Target_keeps_its_request_while_other_Targets_poll(int denial)
    {
        await using var f = new ArtimationRunnerSelectorTestDirectory(2); await using var state = await f.OpenAsync();
        var original = Guid.NewGuid(); await state.PersistPendingAsync(f.Target, original, default);
        var transport = new Transport(f) { DeniedTarget = f.Target, Denial = denial, NoWork = true };
        var result = await Poller(f, state, transport, (_, _) => throw new InvalidOperationException(), 2).RunAsync();
        Assert.False(result.TerminalAcknowledged);
        Assert.All(transport.ClaimCalls.Where(value => value.Target == f.Target), value => Assert.Equal(original, value.Request));
        Assert.Equal(2, transport.ClaimCalls.Count(value => value.Target != f.Target));
        Assert.Equal(original, state.Snapshot.Targets[0].RequestId); Assert.Equal(ArtimationRunnerSelectorRules.Idle, state.Snapshot.Targets[1].Phase);
    }
    [Fact]
    public async Task Unacknowledged_outcome_preserves_irreversible_state_and_never_reruns_native_work_in_later_cycles()
    {
        await using var f = new ArtimationRunnerSelectorTestDirectory(); await using var state = await f.OpenAsync();
        var transport = new Transport(f); var nativeCalls = 0;
        var result = await Poller(f, state, transport, (_, _) =>
        { nativeCalls++; return Task.FromResult(new ArtimationRunnerAttemptExit("artimation.runner.host.transport_unavailable", false)); }, 2).RunAsync();
        Assert.False(result.TerminalAcknowledged); Assert.Equal(1, nativeCalls); Assert.Single(transport.ClaimCalls);
        Assert.Equal(ArtimationRunnerSelectorRules.NativeMayHaveBegun, state.Snapshot.Targets[0].Phase);
    }
    [Fact]
    public async Task Pending_restart_receiving_a_Running_replay_cannot_be_interpreted_as_fresh_native_authority()
    {
        await using var f = new ArtimationRunnerSelectorTestDirectory(); var request = Guid.NewGuid();
        await using (var prior = await f.OpenAsync()) { await prior.PersistPendingAsync(f.Target, request, default); }
        await using var state = await f.OpenAsync(); var transport = new Transport(f) { RunningReplay = true };
        var result = await Poller(f, state, transport, (_, _) => throw new InvalidOperationException(), 1).RunAsync();
        Assert.False(result.TerminalAcknowledged); Assert.Equal(request, Assert.Single(transport.ClaimCalls).Request);
        Assert.Equal(request, state.Snapshot.Targets[0].RequestId); Assert.Equal(ArtimationRunnerSelectorRules.PendingClaim, state.Snapshot.Targets[0].Phase);
    }
    [Fact]
    public async Task Failed_durable_native_barrier_prevents_Start_delivery_or_execution_and_selector_rotation()
    {
        await using var f = new ArtimationRunnerSelectorTestDirectory(); var request = Guid.NewGuid();
        await using (var seed = await f.OpenAsync()) { await seed.PersistPendingAsync(f.Target, request, default); }
        await using var failed = await ArtimationRunnerAtomicSelectorStore.OpenCoreAsync(f.Polling, f.Host, f.Certificate,
            (_, _, _) => throw new IOException("private disk details"), default);
        var transport = new Transport(f); var calls = 0;
        Assert.Equal("artimation.runner.host.state_unavailable", (await Assert.ThrowsAsync<ArtimationRunnerHostException>(() =>
            Poller(f, failed, transport, (_, _) => { calls++; throw new InvalidOperationException(); }, 1).RunAsync())).Code);
        Assert.Equal(0, calls); Assert.Equal(request, Assert.Single(transport.ClaimCalls).Request);
        Assert.Equal(request, failed.Snapshot.Targets[0].RequestId);
    }
    [Fact]
    public async Task Targets_are_executed_serially_and_success_cannot_clear_another_pending_request()
    {
        await using var f = new ArtimationRunnerSelectorTestDirectory(2); await using var state = await f.OpenAsync();
        var transport = new Transport(f); var active = 0; var maximum = 0; var executed = new List<Guid>();
        var result = await Poller(f, state, transport, async (lease, _) =>
        {
            var current = Interlocked.Increment(ref active); maximum = Math.Max(maximum, current);
            await Task.Yield(); executed.Add(lease.TargetOrganizationId); Interlocked.Decrement(ref active);
            return new("artimation.runner.host.cancelled", true);
        }, 1).RunAsync();
        Assert.True(result.TerminalAcknowledged); Assert.Equal(1, maximum); Assert.Equal(f.Host.TargetOrganizationIds, executed);
        Assert.All(state.Snapshot.Targets, value => Assert.Equal(ArtimationRunnerSelectorRules.Idle, value.Phase));
    }
    [Fact]
    public async Task Continuous_deployment_polling_rechecks_after_the_cycle_budget_at_one_second_intervals()
    {
        await using var f = new ArtimationRunnerSelectorTestDirectory(); await using var state = await f.OpenAsync();
        var transport = new Transport(f) { NoWork = true }; using var stop = new CancellationTokenSource();
        var delays = new List<TimeSpan>();
        var polling = f.Polling with { MaximumCycles = 1, IdleDelaySeconds = 1, RunContinuously = true };
        var poller = new ArtimationRunnerSerialPoller(f.Host, polling, transport, state,
            (_, _) => throw new InvalidOperationException(), (interval, _) =>
            {
                delays.Add(interval);
                if (delays.Count == 2) stop.Cancel();
                return Task.CompletedTask;
            }, TimeProvider.System);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => poller.RunAsync(stop.Token));
        Assert.Equal(2, transport.ClaimCalls.Count);
        Assert.All(delays, interval => Assert.Equal(TimeSpan.FromSeconds(1), interval));
    }
    [Theory]
    [InlineData("cycles")]
    [InlineData("delay")]
    [InlineData("retries")]
    public void Loop_and_transport_retries_have_explicit_bounds(string change)
    {
        var options = new ArtimationRunnerPollingOptions(System.IO.Path.GetTempPath());
        options = change switch { "cycles" => options with { MaximumCycles = 10001 }, "delay" => options with { IdleDelaySeconds = 0 },
            "retries" => options with { MaximumClaimAttempts = 4 }, _ => throw new InvalidOperationException() };
        Assert.Equal("artimation.runner.host.state_configuration_invalid", Assert.Throws<ArtimationRunnerHostException>(() => options.Validate()).Code);
    }
    private static ArtimationRunnerSerialPoller Poller(ArtimationRunnerSelectorTestDirectory f, ArtimationRunnerAtomicSelectorStore state,
        Transport transport, Func<ArtimationRunnerClaimControl, CancellationToken, Task<ArtimationRunnerAttemptExit>> run, int cycles) =>
        new(f.Host, f.Polling with { MaximumCycles = cycles }, transport, state, run, (_, ct) => { ct.ThrowIfCancellationRequested(); return Task.CompletedTask; }, TimeProvider.System);
    private sealed class Transport(ArtimationRunnerSelectorTestDirectory f) : IArtimationRunnerTransport
    {
        internal List<(Guid Target, Guid Request)> ClaimCalls = [];
        internal bool LoseFirstClaim, NoWork, RunningReplay; internal Guid? DeniedTarget; internal int Denial;
        private readonly Dictionary<(Guid, Guid), ArtimationRunnerClaimControl> _receipts = [];
        public Task<ArtimationRunnerDescriptor> SelfAsync(CancellationToken ct = default) => Task.FromResult(Registration());
        public Task<ArtimationRunnerDescriptor> RegistryHeartbeatAsync(ArtimationRunnerDescriptor current, CancellationToken ct = default) => Task.FromResult(Registration());
        public Task<ArtimationRunnerClaimControl?> ClaimAsync(Guid target, Guid requestId, CancellationToken ct = default)
        {
            var persisted = f.Path; Assert.True(File.Exists(persisted)); ClaimCalls.Add((target, requestId));
            if (target == DeniedTarget) throw new ArtimationRunnerHostException("artimation.runner.claim_request.conflict", Denial);
            if (NoWork) return Task.FromResult<ArtimationRunnerClaimControl?>(null);
            var key = (target, requestId);
            if (!_receipts.TryGetValue(key, out var claim))
            { claim = f.Claim(requestId) with { TargetOrganizationId = target }; _receipts.Add(key, claim); }
            if (LoseFirstClaim && ClaimCalls.Count == 1) throw new ArtimationRunnerHostException("artimation.runner.host.transport_unavailable");
            if (RunningReplay) claim = claim with { JobState = "Running", AttemptState = "Running", WasReplay = true };
            return Task.FromResult<ArtimationRunnerClaimControl?>(claim);
        }
        private ArtimationRunnerDescriptor Registration() => new(Guid.NewGuid(), f.Host.RunnerInstanceId, f.Host.RunnerType,
            "Organization", f.Target, ["Commercial"], f.Host.ApplicationVersion, f.Host.BuildSha256, 1, 1, true, DateTime.UtcNow, Guid.NewGuid());
        public Task<ArtimationDispatchControl> StartAsync(ArtimationRunnerClaimControl lease, CancellationToken ct = default) => throw new InvalidOperationException();
        public Task<ArtimationDispatchControl> HeartbeatAsync(ArtimationRunnerClaimControl lease, CancellationToken ct = default) => throw new InvalidOperationException();
        public Task<ArtimationRunnerAdmission> AdmitNextAsync(ArtimationRunnerClaimControl lease, CancellationToken ct = default) => throw new InvalidOperationException();
        public Task<ArtimationRunnerObservationReceipt> ObserveAsync(ArtimationRunnerClaimControl lease, ArtimationNativeActionResult result, CancellationToken ct = default) => throw new InvalidOperationException();
        public Task<ArtimationRunnerJobCompletion> CompleteAsync(ArtimationRunnerClaimControl lease, CancellationToken ct = default) => throw new InvalidOperationException();
    }
}