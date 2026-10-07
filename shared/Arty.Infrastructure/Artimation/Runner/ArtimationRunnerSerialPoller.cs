using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Arty.Infrastructure.Artimation.Runner;

/// <summary>Independent per-Target selectors, sequential attempts, bounded cycles. Recovery acknowledges only separately proven original request settlement.</summary>
public sealed partial class ArtimationRunnerSerialPoller
{
    private readonly ArtimationRunnerHostOptions _host;
    private readonly ArtimationRunnerPollingOptions _polling;
    private readonly IArtimationRunnerTransport _transport;
    private readonly ArtimationRunnerAtomicSelectorStore _store;
    private readonly Func<ArtimationRunnerClaimControl, CancellationToken, Task<ArtimationRunnerAttemptExit>> _run;
    private readonly Func<TimeSpan, CancellationToken, Task> _delay;
    private readonly TimeProvider _clock;
    private readonly Func<ArtimationRecipeTestLease,CancellationToken,Task<ArtimationRecipeTestCompletion?>>? _testRun;
    private readonly ArtimationLiveRecordingLifecycle? _recording;
    public ArtimationRunnerSerialPoller(ArtimationRunnerHostOptions host, ArtimationRunnerPollingOptions polling,
        IArtimationRunnerTransport transport, ArtimationRunnerAtomicSelectorStore store,
        IArtimationNativeAttemptExecutorFactory executors)
        : this(host, polling, transport, store, new ArtimationRunnerLeaseLifecycle(transport, executors, host).RunAsync,
            (interval, ct) => Task.Delay(interval, ct), TimeProvider.System) {
        if(transport is IArtimationLiveRecordingTransport live && executors is IArtimationLiveRecordingExecutorFactory liveExecutors)
            _recording=new(transport,live,liveExecutors,host);
        if(transport is IArtimationRecipeTestRunnerTransport tests&&executors is IArtimationRecipeTestExecutorFactory testExecutors)
            _testRun=new ArtimationRecipeTestLeaseLifecycle(transport,tests,testExecutors,host).RunAsync;
    }
    internal ArtimationRunnerSerialPoller(ArtimationRunnerHostOptions host, ArtimationRunnerPollingOptions polling,
        IArtimationRunnerTransport transport, ArtimationRunnerAtomicSelectorStore store,
        Func<ArtimationRunnerClaimControl, CancellationToken, Task<ArtimationRunnerAttemptExit>> run,
        Func<TimeSpan, CancellationToken, Task> delay, TimeProvider clock)
    { _host = host.Validate(); _polling = polling.Validate(); _transport = transport; _store = store; _run = run; _delay = delay; _clock = clock; }
    public async Task<ArtimationRunnerAttemptExit> RunAsync(CancellationToken ct = default)
    {
        for (long cycle = 0; _polling.RunContinuously || cycle < _polling.MaximumCycles; cycle++)
        {
            foreach (var target in _host.TargetOrganizationIds)
            {
                ct.ThrowIfCancellationRequested();
                var selector = _store.Snapshot.Targets.Single(value => value.TargetOrganizationId == target);
                if(selector.NativePurpose=="RecipeAuthoringTest") {await ProcessTestAsync(target,ct);continue;}
                // Irreversible on restart and in this process. Do not retrieve a new lease, next action or result.
                if (selector.Phase == ArtimationRunnerSelectorRules.NativeMayHaveBegun)
                {
                    ArtimationRunnerRequestSettlement? settled = null;
                    if (_transport is IArtimationRunnerRecoveryTransport recovery)
                    {
                        try
                        {
                            var current = await _transport.SelfAsync(ct); _host.RequireRegistration(current);
                            _host.RequireRegistration(await _transport.RegistryHeartbeatAsync(current, ct));
                            // Counts never clear local state. Only a separately proven original request receipt can do so.
                            _ = await recovery.RecoverAsync(target, ct);
                            settled = await recovery.ReadSettlementAsync(target, selector.RequestId!.Value, ct);
                            if (settled is not null) ArtimationRunnerRequestSettlementRules.Require(selector, settled,
                                _host.RunnerInstanceId, _clock.GetUtcNow().UtcDateTime);
                        }
                        catch (ArtimationRunnerHostException) { continue; }
                    }
                    if (settled is not null) await _store.AcknowledgeSettlementAsync(selector, settled, _host.RunnerInstanceId, ct);
                    continue; // No old native work or new claim in the acknowledgment cycle.
                }
                if (selector.Phase == ArtimationRunnerSelectorRules.Idle)
                {
                    // Disk acknowledgment precedes the very first claim request.
                    await _store.PersistPendingAsync(target, Guid.NewGuid(), ct);
                    selector = _store.Snapshot.Targets.Single(value => value.TargetOrganizationId == target);
                }
                ArtimationRunnerClaimControl? lease;
                try
                {
                    var registration = await _transport.SelfAsync(ct);
                    _host.RequireRegistration(registration);
                    _host.RequireRegistration(await _transport.RegistryHeartbeatAsync(registration, ct));
                    lease = await ClaimExactAsync(target, selector.RequestId!.Value, ct);
                    if (lease is not null)
                    {
                        _host.RequireClaim(lease, _clock.GetUtcNow().UtcDateTime);
                        if (lease.RequestId != selector.RequestId || lease.TargetOrganizationId != target)
                            throw ArtimationRunnerPollingOptions.Error("claim_mismatch");
                    }
                }
                catch (ArtimationRunnerHostException)
                {
                    // No error, reenrollment, expiry or foreign state means an acknowledgment. Keep this selector;
                    // another Target may still be eligible. Registry/API remains the sole authority.
                    continue;
                }
                if (lease is null)
                {
                    await _store.AcknowledgeNoWorkAsync(target, selector.RequestId!.Value, ct);
                    if(_testRun is not null)await ProcessTestAsync(target,ct);
                    if(_recording is not null && _store.Snapshot.Targets.Single(x=>x.TargetOrganizationId==target).Phase==ArtimationRunnerSelectorRules.Idle) {
                        try{await _recording.RunAsync(target,ct);}catch(ArtimationRunnerHostException){ }
                        catch(OperationCanceledException) when(!ct.IsCancellationRequested){ }
                    }
                    continue;
                }
                // Conservative before Start, delivery and every private/native await. A crash here may strand work,
                // but cannot replay an external effect. No plaintext protected-result substitute is persisted.
                await _store.PersistNativeMayHaveBegunAsync(lease, ct);
                var receipt = await _run(lease, ct);
                if (receipt.TerminalAcknowledged)
                    await _store.AcknowledgeTerminalAsync(lease, receipt, ct);
                else
                    // Only a bounded stable code is emitted. Native output, credentials and protected
                    // request details remain absent while operators can distinguish recovery causes.
                    Console.Error.WriteLine(receipt.ReasonCode);
            }
            if (_polling.RunContinuously || cycle + 1 < _polling.MaximumCycles)
                await _delay(TimeSpan.FromSeconds(_polling.IdleDelaySeconds), ct);
        }
        return _store.Snapshot.Targets.All(value => value.Phase == ArtimationRunnerSelectorRules.Idle)
            ? new("artimation.runner.host.polling_complete", true)
            : new("artimation.runner.host.selector_unresolved", false);
    }
    private async Task<ArtimationRunnerClaimControl?> ClaimExactAsync(Guid target, Guid requestId, CancellationToken ct)
    {
        for (var attempt = 1; ; attempt++)
        {
            try { return await _transport.ClaimAsync(target, requestId, ct); }
            catch (ArtimationRunnerHostException exception) when (exception.IsTransient && attempt < _polling.MaximumClaimAttempts)
            { await _delay(TimeSpan.FromMilliseconds(250 * attempt), ct); }
        }
    }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ArtimationRunnerDeploymentOptions(ArtimationRunnerHostOptions Host,
    ArtimationRunnerCertificateOptions Certificate, ArtimationRunnerPollingOptions Polling);

/// <summary>Actual approved certificate composition; requires preconfigured identities/certificate/private local state directory.</summary>
public static class ArtimationRunnerConfiguredConsoleHost
{
    public static async Task<int> RunAsync(string[] args, string runnerType, Assembly assembly,
        Func<ArtimationRunnerHostOptions, IArtimationNativeAttemptExecutorFactory> executorFactory)
    {
        if (args.Length == 1 && args[0] == "--help")
        { Console.WriteLine("Usage: runner --config <local configuration file>"); return 0; }
        using var stop = new CancellationTokenSource();
        ConsoleCancelEventHandler handler = (_, value) => { value.Cancel = true; stop.Cancel(); };
        Console.CancelKeyPress += handler;
        try
        {
            if (args.Length != 2 || args[0] != "--config") throw ArtimationRunnerPollingOptions.Error("configuration_invalid");
            await using var input = File.OpenRead(args[1]);
            using var body = new StreamContent(input);
            var bytes = await ArtimationRunnerHttpTransport.ReadBoundedAsync(body, 65536, stop.Token);
            var deployment = JsonSerializer.Deserialize<ArtimationRunnerDeploymentOptions>(bytes,
                new JsonSerializerOptions(JsonSerializerDefaults.Web) { MaxDepth = 16 }) ?? throw ArtimationRunnerPollingOptions.Error("configuration_invalid");
            if (deployment.Host is null || deployment.Certificate is null || deployment.Polling is null)
                throw ArtimationRunnerPollingOptions.Error("configuration_invalid");
            deployment.Host.Validate(); deployment.Certificate.Validate(); deployment.Polling.Validate();
            if (deployment.Host.RunnerType != runnerType) throw ArtimationRunnerPollingOptions.Error("configuration_invalid");
            var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
            await using var binary = File.OpenRead(assembly.Location);
            var actualHash = Convert.ToHexString(await SHA256.HashDataAsync(binary, stop.Token)).ToLowerInvariant();
            if (version != deployment.Host.ApplicationVersion || actualHash != deployment.Host.BuildSha256)
                throw ArtimationRunnerPollingOptions.Error("local_build_mismatch");
            using var tokens = new ArtimationRunnerCertificateTokenProvider(deployment.Certificate);
            using var transport = new ArtimationRunnerHttpTransport(deployment.Host, tokens);
            deployment.Host.RequireRegistration(await transport.SelfAsync(stop.Token));
            await using var state = await ArtimationRunnerAtomicSelectorStore.OpenAsync(deployment.Polling,
                deployment.Host, deployment.Certificate, stop.Token);
            var poller = new ArtimationRunnerSerialPoller(deployment.Host, deployment.Polling, transport, state, executorFactory(deployment.Host));
            var result = await poller.RunAsync(stop.Token);
            if (!result.TerminalAcknowledged) { Console.Error.WriteLine(result.ReasonCode); return 12; }
            return 0;
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested) { return 0; }
        catch (ArtimationRunnerHostException exception) { Console.Error.WriteLine(exception.Code); return 12; }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or ArgumentException or InvalidOperationException)
        { Console.Error.WriteLine("artimation.runner.host.configuration_invalid"); return 12; }
        finally { Console.CancelKeyPress -= handler; }
    }
}
