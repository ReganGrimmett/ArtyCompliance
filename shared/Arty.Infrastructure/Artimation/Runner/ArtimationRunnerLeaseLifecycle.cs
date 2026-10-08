using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Web;
using Arty.Application.Artimation.Workflow;

namespace Arty.Infrastructure.Artimation.Runner;

/// <summary>
/// One newly acknowledged Dispatching lease, one fresh executor, one serialized control stream.
/// It never claims, restores a process, invents an action or repeats native execution after response loss.
/// </summary>
public sealed class ArtimationRunnerLeaseLifecycle
{
    private readonly IArtimationRunnerTransport _transport;
    private readonly IArtimationNativeAttemptExecutorFactory _executors;
    private readonly ArtimationRunnerHostOptions _options;
    private readonly TimeProvider _clock;
    private readonly Func<TimeSpan, CancellationToken, Task> _delay;

    public ArtimationRunnerLeaseLifecycle(IArtimationRunnerTransport transport,
        IArtimationNativeAttemptExecutorFactory executors, ArtimationRunnerHostOptions options, TimeProvider? clock = null)
        : this(transport, executors, options, clock ?? TimeProvider.System,
            (interval, ct) => Task.Delay(interval, clock ?? TimeProvider.System, ct)) { }

    internal ArtimationRunnerLeaseLifecycle(IArtimationRunnerTransport transport,
        IArtimationNativeAttemptExecutorFactory executors, ArtimationRunnerHostOptions options,
        TimeProvider clock, Func<TimeSpan, CancellationToken, Task> delay)
    {
        _transport = transport ?? throw new ArgumentNullException(nameof(transport));
        _executors = executors ?? throw new ArgumentNullException(nameof(executors));
        _options = options.Validate(); _clock = clock; _delay = delay;
    }

    public async Task<ArtimationRunnerAttemptExit> RunAsync(ArtimationRunnerClaimControl lease, CancellationToken ct = default)
    {
        _options.RequireClaim(lease, Now);
        using var jobDeadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        using var localAuthority = CancellationTokenSource.CreateLinkedTokenSource(jobDeadline.Token);
        localAuthority.CancelAfter(lease.LeaseExpiresAtUtc - Now);
        using var supervisorStop = CancellationTokenSource.CreateLinkedTokenSource(localAuthority.Token);
        using var nativeStop = CancellationTokenSource.CreateLinkedTokenSource(localAuthority.Token);
        using var controls = new SemaphoreSlim(1, 1);
        bool cancellationRequested = false;
        long knownExpiryTicks = lease.LeaseExpiresAtUtc.Ticks;
        Task? supervisor = null;
        IArtimationNativeAttemptExecutor? executor = null;
        var attemptSucceeded = false;
        try
        {
            var registration = await _transport.SelfAsync(localAuthority.Token);
            _options.RequireRegistration(registration);
            jobDeadline.CancelAfter(TimeSpan.FromSeconds(lease.TimeoutSeconds));
            var started = await RetryExactAsync(token => _transport.StartAsync(lease, token), localAuthority.Token);
            RequireControl(started, lease);
            if (started.JobState == "Cancelled" && started.AttemptState == "Cancelled")
                return new("artimation.runner.host.cancelled", true);
            if (started.CancellationRequested)
                return await CancelAndFinishAsync();
            if (started.JobState != "Running" || started.AttemptState != "Running")
                throw Error("control_invalid");
            Interlocked.Exchange(ref knownExpiryTicks, started.LeaseExpiresAtUtc.Ticks);
            localAuthority.CancelAfter(started.LeaseExpiresAtUtc - Now);
            supervisor = SuperviseAsync();
            executor = await _executors.CreateAsync(lease, localAuthority.Token) ?? throw Error("native_executor_unavailable");
            ImmutableActionPin? actionPin = null;
            var executed = new HashSet<Guid>();
            string? contractFingerprint = null;
            while (true)
            {
                localAuthority.Token.ThrowIfCancellationRequested();
                if (Volatile.Read(ref cancellationRequested)) return await CancelAndFinishAsync();
                // No retry here: Execute might already be committed even if the response never reached this host.
                var admission = await ControlledAsync(token => _transport.AdmitNextAsync(lease, token));
                RequireDecision(admission.Decision);
                contractFingerprint ??= admission.Decision.ExecutionContractFingerprint;
                if (contractFingerprint != admission.Decision.ExecutionContractFingerprint) throw Error("decision_invalid");
                if (admission.Actions is null || admission.Actions.Count > _options.MaximumActionsPerBatch)
                    throw Error("batch_invalid");
                if (admission.Actions.Count > 0 && admission.Decision.State is not (ArtimationScheduleStates.Ready or ArtimationScheduleStates.Waiting))
                    throw Error("batch_invalid");
                var batchIds = new HashSet<Guid>(executed);
                foreach (var action in admission.Actions)
                {
                    var candidate = RequireAction(action, lease, batchIds);
                    batchIds.Add(action.Request.InvocationId);
                    if (actionPin is not null && actionPin != candidate) throw Error("session_mismatch");
                    actionPin ??= candidate;
                }
                // The complete batch is validated before any native side effect.
                foreach (var action in admission.Actions)
                {
                    localAuthority.Token.ThrowIfCancellationRequested();
                    if (Volatile.Read(ref cancellationRequested)) return await CancelAndFinishAsync();
                    if (Interlocked.Read(ref knownExpiryTicks) <= Now.Ticks) throw Error("lease_expired");
                    using var actionDeadline = CancellationTokenSource.CreateLinkedTokenSource(nativeStop.Token);
                    var remaining = action.Request.NotAfterUtc - Now;
                    if (remaining <= TimeSpan.Zero) throw Error("action_deadline_elapsed");
                    actionDeadline.CancelAfter(remaining < TimeSpan.FromSeconds(action.Request.TimeoutSeconds)
                        ? remaining : TimeSpan.FromSeconds(action.Request.TimeoutSeconds));
                    // Exactly once within this process; mark before entering the adapter.
                    executed.Add(action.Request.InvocationId);
                    var result = await executor.ExecuteAsync(action.Request, actionDeadline.Token);
                    RequireResult(result, action.Request);
                    if (result.Succeeded && result.CapturedOutputs is { Count: > 0 })
                    {
                        if (_transport is not IArtimationRunnerOutputTransport outputs) throw Error("output_staging_required");
                        // Keep the heartbeat supervisor running during bounded storage I/O.
                        result = await outputs.StageOutputsAsync(lease, action.Request, result, actionDeadline.Token);
                    }
                    var observed = await ControlledAsync(token => RetryExactAsync(
                        retry => _transport.ObserveAsync(lease, result, retry), token));
                    RequireReceipt(observed.Receipt, action.Receipt, result);
                    RequireDecision(observed.Decision);
                    if (contractFingerprint != observed.Decision.ExecutionContractFingerprint) throw Error("decision_invalid");
                    if (observed.Decision.State == ArtimationScheduleStates.ReviewRequired)
                        return new("artimation.runner.host.review_pending", false);
                    if (observed.Decision.State == ArtimationScheduleStates.Failed)
                        return await FinishFailedAsync(observed.Decision);
                    if (observed.Decision.State == ArtimationScheduleStates.InDoubt)
                        return new("artimation.runner.host.server_settlement_required", false);
                }
                if (admission.Actions.Count > 0) continue;
                switch (admission.Decision.State)
                {
                    case ArtimationScheduleStates.Succeeded:
                    {
                        var finished = await ControlledAsync(token => RetryExactAsync(
                            retry => _transport.CompleteAsync(lease, retry), token));
                        RequireFinish(finished, lease, "Succeeded");
                        attemptSucceeded = true;
                        return new("artimation.runner.host.succeeded", true);
                    }
                    case ArtimationScheduleStates.ReviewRequired:
                        return new("artimation.runner.host.review_pending", false);
                    case ArtimationScheduleStates.Failed:
                        return await FinishFailedAsync(admission.Decision);
                    case ArtimationScheduleStates.InDoubt:
                        return new("artimation.runner.host.server_settlement_required", false);
                    case ArtimationScheduleStates.Waiting:
                    {
                        var wait = admission.Decision.NotBeforeUtc is DateTime notBefore && notBefore > Now
                            ? notBefore - Now : TimeSpan.FromMilliseconds(250);
                        if (wait > TimeSpan.FromSeconds(5)) wait = TimeSpan.FromSeconds(5);
                        await _delay(wait, localAuthority.Token);
                        break;
                    }
                    default: throw Error("decision_invalid");
                }
            }

            async Task<ArtimationRunnerAttemptExit> FinishFailedAsync(ArtimationScheduleDecision decision)
            {
                // Only identifier-only completion is sent. The API independently reconstructs the
                // drained historical failure; neither this diagnostic decision nor the host grants it.
                if (decision.Actions is null || decision.Actions.Count != 0 || decision.Reviews is null ||
                    decision.Reviews.Count != 0 || decision.ActiveInvocationCount != 0)
                    return new("artimation.runner.host.server_settlement_required", false);
                var finished = await ControlledAsync(token => RetryExactAsync(
                    retry => _transport.CompleteAsync(lease, retry), token));
                if (finished is null) throw Error("completion_invalid");
                if (finished.State == "Cancelled" && finished.CancellationRequested)
                {
                    RequireFinish(finished, lease, "Cancelled");
                    return new("artimation.runner.host.cancelled", true);
                }
                RequireFinish(finished, lease, "Failed");
                return new("artimation.runner.host.failed", true);
            }

            async Task<T> ControlledAsync<T>(Func<CancellationToken, Task<T>> action)
            {
                await controls.WaitAsync(localAuthority.Token);
                try { return await action(localAuthority.Token); }
                finally { controls.Release(); }
            }

            async Task SuperviseAsync()
            {
                try
                {
                    while (true)
                    {
                        await _delay(TimeSpan.FromSeconds(_options.HeartbeatIntervalSeconds), supervisorStop.Token);
                        await controls.WaitAsync(supervisorStop.Token);
                        try
                        {
                            try
                            {
                                registration = await _transport.RegistryHeartbeatAsync(registration, supervisorStop.Token);
                            }
                            catch (ArtimationRunnerHostException exception) when (exception.IsTransient)
                            {
                                // A registry heartbeat may commit even when its response is lost. Refreshing the
                                // authenticated descriptor recovers its new concurrency token without replaying
                                // that non-idempotent update. Exact immutable runner fields are checked below.
                                registration = await RetryExactAsync(
                                    token => _transport.SelfAsync(token), supervisorStop.Token);
                            }
                            _options.RequireRegistration(registration);
                            // Attempt lease renewal is idempotent for this exact signed lease and can be retried
                            // without admitting, observing or repeating any native action.
                            var current = await RetryExactAsync(
                                token => _transport.HeartbeatAsync(lease, token), supervisorStop.Token);
                            RequireControl(current, lease);
                            if (current.JobState != "Running" || current.AttemptState != "Running") throw Error("control_invalid");
                            Interlocked.Exchange(ref knownExpiryTicks, current.LeaseExpiresAtUtc.Ticks);
                            localAuthority.CancelAfter(current.LeaseExpiresAtUtc - Now);
                            if (current.CancellationRequested)
                            {
                                Volatile.Write(ref cancellationRequested, true);
                                nativeStop.Cancel();
                            }
                        }
                        finally { controls.Release(); }
                    }
                }
                catch (OperationCanceledException) when (supervisorStop.IsCancellationRequested) { }
                catch { localAuthority.Cancel(); }
            }
        }
        catch (OperationCanceledException) when (Volatile.Read(ref cancellationRequested) && !ct.IsCancellationRequested)
        {
            try { return await CancelAndFinishAsync(); }
            catch (ArtimationRunnerHostException exception) { return new(exception.Code, false); }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            { return new("artimation.runner.host.local_authority_lost", false); }
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        { return new("artimation.runner.host.local_authority_lost", false); }
        catch (ArtimationRunnerHostException exception)
        { return new(exception.Code, false); }
        catch (ArtimationValidationException exception)
        { return new(exception.Code, false); }
        finally
        {
            // No heartbeat keeps an abandoned, uncertain, reviewed or failed attempt alive indefinitely.
            supervisorStop.Cancel();
            if (supervisor is not null) await supervisor;
            if (executor is not null)
            {
                try
                {
                    if (executor is IArtimationNativeAttemptSettlement settlement)
                        await settlement.SettleAsync(attemptSucceeded, CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(10));
                    await executor.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));
                }
                catch { throw Error("native_cleanup_failed"); }
            }
        }

        async Task<ArtimationRunnerAttemptExit> CancelAndFinishAsync()
        {
            supervisorStop.Cancel();
            await controls.WaitAsync(localAuthority.Token);
            try { return await FinishCancellationAsync(lease, localAuthority.Token); }
            finally { controls.Release(); }
        }
    }

    private async Task<ArtimationRunnerAttemptExit> FinishCancellationAsync(ArtimationRunnerClaimControl lease, CancellationToken ct)
    {
        var result = await RetryExactAsync(token => _transport.CompleteAsync(lease, token), ct);
        RequireFinish(result, lease, "Cancelled");
        return new("artimation.runner.host.cancelled", true);
    }

    private async Task<T> RetryExactAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken ct)
    {
        for (var attempt = 1; ; attempt++)
        {
            try { return await action(ct); }
            catch (ArtimationRunnerHostException exception) when (exception.IsTransient && attempt < _options.MaximumTransportAttempts)
            { await _delay(TimeSpan.FromMilliseconds(250 * attempt), ct); }
        }
    }

    private ImmutableActionPin RequireAction(ArtimationRunnerAdmittedAction action, ArtimationRunnerClaimControl lease, HashSet<Guid> executed)
    {
        if (action is null || action.Request is null || action.Receipt is null) throw Error("action_envelope_invalid");
        var request = action.Request; var receipt = action.Receipt;
        if (request.InvocationId == Guid.Empty || request.InvocationConcurrencyToken == Guid.Empty || executed.Contains(request.InvocationId) ||
            request.ExecutionId != lease.ExecutionId || request.AttemptId != lease.AttemptId ||
            request.RunnerInstanceId != lease.RunnerInstanceId || request.TargetOrganizationId != lease.TargetOrganizationId ||
            request.ActorOrganizationId == Guid.Empty || request.ArtimationDefinitionId == Guid.Empty || request.ArtimationVersionId == Guid.Empty ||
            request.ActionVersion < 1 || request.TimeoutSeconds is < 1 or > 600 || request.NotAfterUtc.Kind != DateTimeKind.Utc ||
            request.NotAfterUtc <= Now || request.AllowedHosts is null || request.AllowedFileRoots is null || request.AllowedRegistryRoots is null)
            throw Error("action_authority_invalid");
        if (receipt.Disposition != ArtimationInvocationDispositions.Execute || receipt.State != ArtimationInvocationStates.Running ||
            receipt.InvocationId != request.InvocationId || receipt.ConcurrencyToken != request.InvocationConcurrencyToken ||
            receipt.ActionType != request.ActionType || receipt.ActionVersion != request.ActionVersion || receipt.InputsJson != request.InputsJson ||
            string.IsNullOrEmpty(receipt.NodeId) || string.IsNullOrEmpty(receipt.FramePath) ||
            !ArtimationGovernanceRules.IsSha256(receipt.InputFingerprint)) throw Error("action_receipt_invalid");
        if (!ArtimationWorkflowActionCatalog.TryGet(request.ActionType, request.ActionVersion, out var descriptor) || descriptor is null ||
            !descriptor.SupportedRunnerTypes.Contains(_options.RunnerType)) throw Error("action_descriptor_invalid");
        var canonical = ArtimationInvocationRules.CanonicalObject(request.InputsJson, 65536);
        if (canonical != request.InputsJson || receipt.InputFingerprint != ArtimationInvocationRules.Hash(canonical) ||
            request.TimeoutSeconds > descriptor.MaximumTimeoutSeconds) throw Error("action_inputs_invalid");
        var stagedAction = request.ActionType is "script.powershell" or "browser.screenshot" or "browser.download" or "browser.extract-table";
        if (descriptor.Outputs.Any(value => value.ValueType is ArtimationWorkflowActionValueTypes.File or
            ArtimationWorkflowActionValueTypes.Screenshot or ArtimationWorkflowActionValueTypes.Table) && !stagedAction ||
            stagedAction && _transport is not IArtimationRunnerOutputTransport) throw Error("output_staging_required");
        if (request.ActionType == "script.powershell" && request.PowerShell is null || request.PowerShell is not null && request.ActionType != "script.powershell" ||
            request.ActionType == "browser.download" && request.WebDownload is null || request.WebDownload is not null && request.ActionType != "browser.download")
            throw Error("action_binding_invalid");
        if (request.CollectionSession is not null)
        {
            try { WebBrowserCollectionSessionRules.Require(request.CollectionSession, request); }
            catch (WebRunnerValidationException) { throw Error("collection_session_binding_invalid"); }
        }
        if (request.MicrosoftAuthentication is not null)
        {
            try { WebMicrosoftAuthenticationRules.Require(request.MicrosoftAuthentication, request); }
            catch (WebRunnerValidationException) { throw Error("microsoft_authentication_binding_invalid"); }
        }
        else if (request.ActionType == WebMicrosoftAuthenticationRules.ActionType)
            throw Error("microsoft_authentication_binding_required");
        return new(request.ActorOrganizationId, request.AssessmentId, request.ArtimationDefinitionId, request.ArtimationVersionId,
            System.Text.Json.JsonSerializer.Serialize(request.AllowedHosts.Order(StringComparer.Ordinal)),
            System.Text.Json.JsonSerializer.Serialize(request.AllowedFileRoots.Order(StringComparer.Ordinal)),
            System.Text.Json.JsonSerializer.Serialize(request.AllowedRegistryRoots.Order(StringComparer.Ordinal)));
    }

    private void RequireControl(ArtimationDispatchControl control, ArtimationRunnerClaimControl lease)
    {
        if (control is null || control.JobId != lease.JobId || control.AttemptId != lease.AttemptId ||
            control.LeaseExpiresAtUtc.Kind != DateTimeKind.Utc || control.LeaseExpiresAtUtc <= Now)
            throw Error("control_invalid");
    }
    private static void RequireDecision(ArtimationScheduleDecision decision)
    {
        if (decision is null || decision.State is not (ArtimationScheduleStates.Ready or ArtimationScheduleStates.Waiting or
            ArtimationScheduleStates.Succeeded or ArtimationScheduleStates.Failed or ArtimationScheduleStates.InDoubt or ArtimationScheduleStates.ReviewRequired) ||
            !ArtimationGovernanceRules.IsSha256(decision.ExecutionContractFingerprint) ||
            decision.NotBeforeUtc is DateTime notBefore && notBefore.Kind != DateTimeKind.Utc) throw Error("decision_invalid");
    }
    private static void RequireResult(ArtimationNativeActionResult result, ArtimationNativeActionRequest request)
    {
        if (result is null || result.InvocationId != request.InvocationId || result.ExpectedConcurrencyToken != request.InvocationConcurrencyToken ||
            result.DownloadCapture is not null && result.CapturedOutputs is not { Count: > 0 } || result.Succeeded && (result.FailureCode is not null || result.FailureMessage is not null))
            throw Error("observation_invalid");
        _ = ArtimationInvocationRules.CanonicalObject(result.OutputsJson, 65536);
        if (result.Succeeded && request.ActionType is ("script.powershell" or "browser.screenshot" or "browser.download" or "browser.extract-table") &&
            result.CapturedOutputs is not { Count: > 0 }) throw Error("output_staging_required");
        if (!result.Succeeded && result.CapturedOutputs is { Count: > 0 }) throw Error("observation_invalid");
        if (!result.Succeeded) _ = ArtimationInvocationRules.NormalizeFailureCode(result.FailureCode);
    }
    private static void RequireReceipt(ArtimationInvocationReceipt receipt, ArtimationInvocationReceipt original, ArtimationNativeActionResult result)
    {
        if (receipt is null || receipt.Disposition != ArtimationInvocationDispositions.Replay ||
            receipt.State != (result.Succeeded ? ArtimationInvocationStates.Succeeded : ArtimationInvocationStates.Failed) ||
            receipt.InvocationId != original.InvocationId || receipt.NodeId != original.NodeId || receipt.FramePath != original.FramePath ||
            receipt.ActionType != original.ActionType || receipt.ActionVersion != original.ActionVersion ||
            receipt.InputFingerprint != original.InputFingerprint || receipt.InputsJson != original.InputsJson ||
            receipt.ConcurrencyToken == Guid.Empty || !ArtimationGovernanceRules.IsSha256(receipt.OutcomeFingerprint)) throw Error("receipt_invalid");
        var outputs = ArtimationInvocationRules.CanonicalObject(result.OutputsJson, 65536);
        var code = result.Succeeded ? null : ArtimationInvocationRules.NormalizeFailureCode(result.FailureCode);
        var message = result.Succeeded ? null : "Native action did not succeed.";
        if (receipt.OutputsJson != outputs || receipt.FailureCode != code || receipt.FailureMessage != message ||
            receipt.OutcomeFingerprint != ArtimationInvocationRules.OutcomeFingerprint(result.Succeeded, outputs, code, message))
            throw Error("receipt_invalid");
    }
    private static void RequireFinish(ArtimationRunnerJobCompletion finish, ArtimationRunnerClaimControl lease, string state)
    {
        if (finish is null || finish.Id != lease.JobId || finish.ExecutionId != lease.ExecutionId ||
            finish.TargetOrganizationId != lease.TargetOrganizationId || finish.State != state ||
            finish.CompletedAtUtc is not DateTime completed || completed.Kind != DateTimeKind.Utc) throw Error("completion_invalid");
    }
    private DateTime Now => _clock.GetUtcNow().UtcDateTime;
    private static ArtimationRunnerHostException Error(string suffix) => new("artimation.runner.host." + suffix);
    private sealed record ImmutableActionPin(Guid Actor, Guid? Assessment, Guid Definition, Guid Version,
        string Hosts, string FileRoots, string RegistryRoots);
}
