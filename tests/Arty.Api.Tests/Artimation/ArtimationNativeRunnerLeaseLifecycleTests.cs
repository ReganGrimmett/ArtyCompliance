using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Web;
using Arty.Application.Artimation.Workflow;
using Arty.Infrastructure.Artimation.Runner;

namespace Arty.Api.Tests.Artimation;

/// <summary>Deterministic local protocol/execution lifecycle. This fixture grants no production workload/tenant authority.</summary>
public sealed class ArtimationNativeRunnerLeaseLifecycleTests
{
    public static IEnumerable<object[]> InvalidEnvelopes()
    {
        foreach (var name in new[] { "target", "execution", "attempt", "runner", "actor", "definition", "version",
            "invocation", "token", "receipt_type", "inputs", "hash", "replay", "in_progress", "in_doubt",
            "unknown_state", "deadline", "unknown_action", "sensitive_input", "bad_json", "action_version", "wrong_runner" })
            yield return new object[] { name };
    }
    [Theory, MemberData(nameof(InvalidEnvelopes))]
    public async Task Malformed_or_nonauthorizing_batch_cannot_reach_native_execution(string change)
    {
        await using var f = new Fixture(); var action = f.Action;
        action = change switch
        {
            "target" => action with { Request = action.Request with { TargetOrganizationId = Guid.NewGuid() } },
            "execution" => action with { Request = action.Request with { ExecutionId = Guid.NewGuid() } },
            "attempt" => action with { Request = action.Request with { AttemptId = Guid.NewGuid() } },
            "runner" => action with { Request = action.Request with { RunnerInstanceId = Guid.NewGuid() } },
            "actor" => action with { Request = action.Request with { ActorOrganizationId = Guid.Empty } },
            "definition" => action with { Request = action.Request with { ArtimationDefinitionId = Guid.Empty } },
            "version" => action with { Request = action.Request with { ArtimationVersionId = Guid.Empty } },
            "invocation" => action with { Receipt = action.Receipt with { InvocationId = Guid.NewGuid() } },
            "token" => action with { Receipt = action.Receipt with { ConcurrencyToken = Guid.NewGuid() } },
            "receipt_type" => action with { Receipt = action.Receipt with { ActionType = "browser.navigate" } },
            "inputs" => action with { Receipt = action.Receipt with { InputsJson = "{\"replacement\":true}" } },
            "hash" => action with { Receipt = action.Receipt with { InputFingerprint = new string('b', 64) } },
            "replay" => action with { Receipt = action.Receipt with { Disposition = ArtimationInvocationDispositions.Replay } },
            "in_progress" => action with { Receipt = action.Receipt with { Disposition = ArtimationInvocationDispositions.InProgress } },
            "in_doubt" => action with { Receipt = action.Receipt with { Disposition = ArtimationInvocationDispositions.InDoubt } },
            "unknown_state" => action with { Receipt = action.Receipt with { State = "Approved" } },
            "deadline" => action with { Request = action.Request with { NotAfterUtc = DateTime.UtcNow.AddSeconds(-1) } },
            "unknown_action" => f.WithType("shell.execute"),
            "sensitive_input" => f.WithInputs("{\"password\":\"private\"}"),
            "bad_json" => f.WithInputs("["),
            "action_version" => action with { Request = action.Request with { ActionVersion = 999 }, Receipt = action.Receipt with { ActionVersion = 999 } },
            "wrong_runner" => f.WithType("browser.navigate"),
            _ => throw new InvalidOperationException()
        };
        f.Admissions.Enqueue(new(f.Decision(ArtimationScheduleStates.Waiting), [action]));
        var result = await f.RunAsync();
        Assert.False(result.TerminalAcknowledged);
        Assert.Equal(0, f.Executor.Calls); Assert.Equal(0, f.Transport.ObserveCalls); Assert.Equal(0, f.Transport.CompleteCalls);
        Assert.Equal(1, f.Executor.Disposals);
    }

    [Theory]
    [InlineData("Windows", "script.powershell")]
    [InlineData("Web", "browser.screenshot")]
    [InlineData("Web", "browser.download")]
    [InlineData("Web", "browser.extract-table")]
    public async Task Output_actions_require_a_staging_transport_before_any_native_effect(string runnerType, string actionType)
    {
        await using var f = new Fixture(runnerType);
        f.Admissions.Enqueue(new(f.Decision(ArtimationScheduleStates.Waiting), [f.WithType(actionType)]));
        var result = await f.RunAsync();
        Assert.Equal("artimation.runner.host.output_staging_required", result.ReasonCode);
        Assert.Equal(0, f.Executor.Calls); Assert.Equal(0, f.Transport.ObserveCalls); Assert.Equal(0, f.Transport.CompleteCalls);
    }

    [Fact]
    public async Task Microsoft_authentication_action_requires_a_bound_server_authority_before_native_execution()
    {
        await using var f = new Fixture("Web");
        f.Action = f.WithType(WebMicrosoftAuthenticationRules.ActionType);
        f.Admissions.Enqueue(new(f.Decision(ArtimationScheduleStates.Waiting), [f.Action]));
        var result = await f.RunAsync();
        Assert.Equal("artimation.runner.host.microsoft_authentication_binding_required", result.ReasonCode);
        Assert.Equal(0, f.Executor.Calls); Assert.Equal(0, f.Transport.ObserveCalls); Assert.Equal(0, f.Transport.CompleteCalls);
    }

    [Fact]
    public async Task Valid_server_bound_Microsoft_authentication_action_reaches_native_execution()
    {
        await using var f = new Fixture("Web");
        var action = f.WithType(WebMicrosoftAuthenticationRules.ActionType);
        var request = action.Request with
        {
            AllowedHosts = [WebMicrosoftAuthenticationRules.PortalHost, WebMicrosoftAuthenticationRules.AuthorityHost]
        };
        var binding = new WebMicrosoftAuthenticationBinding(request.ExecutionId, request.AttemptId, request.RunnerInstanceId,
            request.ActorOrganizationId, request.TargetOrganizationId, request.AssessmentId, request.ArtimationDefinitionId,
            request.ArtimationVersionId, Guid.NewGuid(), Guid.NewGuid(), new string('a', 64), Guid.NewGuid(), Guid.NewGuid(),
            "Commercial", request.NotAfterUtc, "");
        binding = binding with { BindingFingerprint = WebMicrosoftAuthenticationRules.Fingerprint(binding) };
        f.Action = action with { Request = request with { MicrosoftAuthentication = binding } };
        f.QueueActionAndSuccess();
        var result = await f.RunAsync();
        Assert.True(result.TerminalAcknowledged); Assert.Equal(1, f.Executor.Calls);
    }

    [Fact]
    public async Task Scalar_success_executes_once_records_original_result_and_uses_server_only_finish()
    {
        await using var f = new Fixture(); f.QueueActionAndSuccess();
        var result = await f.RunAsync();
        Assert.True(result.TerminalAcknowledged); Assert.Equal("artimation.runner.host.succeeded", result.ReasonCode);
        Assert.Equal(1, f.Executor.Calls); Assert.Equal(1, f.Executor.Disposals);
        Assert.Equal(1, f.Transport.ObserveCalls); Assert.Equal(1, f.Transport.CompleteCalls);
        Assert.Equal(f.Action.Request.InvocationId, Assert.Single(f.Transport.Results).InvocationId);
    }

    [Fact]
    public async Task Bounded_same_attempt_batch_uses_one_executor_and_records_distinct_actions_once()
    {
        await using var f = new Fixture(); var second = f.NewAction();
        f.Admissions.Enqueue(new(f.Decision("Waiting"), [f.Action, second]));
        f.Admissions.Enqueue(new(f.Decision("Succeeded"), []));
        var result = await f.RunAsync(); Assert.True(result.TerminalAcknowledged);
        Assert.Equal(2, f.Executor.Calls); Assert.Equal(1, f.Executor.Disposals);
        Assert.Equal(2, f.Transport.ObserveCalls); Assert.Equal(1, f.Transport.CompleteCalls);
        Assert.Equal(new[] { f.Action.Request.InvocationId, second.Request.InvocationId }, f.Transport.Results.Select(value => value.InvocationId));
    }
    [Fact]
    public async Task Lost_outcome_ack_retries_same_observation_without_repeating_the_adapter()
    {
        await using var f = new Fixture(); f.QueueActionAndSuccess(); f.Transport.LoseFirstOutcome = true;
        var result = await f.RunAsync();
        Assert.True(result.TerminalAcknowledged); Assert.Equal(1, f.Executor.Calls); Assert.Equal(2, f.Transport.ObserveCalls);
        Assert.Same(f.Transport.Results[0], f.Transport.Results[1]);
    }

    [Fact]
    public async Task Lost_Execute_delivery_stops_instead_of_retrying_admission()
    {
        await using var f = new Fixture(); f.Transport.LoseAdmission = true;
        var result = await f.RunAsync();
        Assert.False(result.TerminalAcknowledged); Assert.Equal(1, f.Transport.AdmissionCalls);
        Assert.Equal(0, f.Executor.Calls); Assert.Equal(0, f.Transport.ObserveCalls); Assert.Equal(0, f.Transport.CompleteCalls);
        Assert.Equal(1, f.Executor.Disposals);
    }

    [Theory]
    [InlineData("start")]
    [InlineData("complete")]
    public async Task Acknowledgment_loss_retries_only_the_exact_idempotent_control(string operation)
    {
        await using var f = new Fixture(); f.QueueActionAndSuccess();
        f.Transport.LoseFirstStart = operation == "start"; f.Transport.LoseFirstFinish = operation == "complete";
        var result = await f.RunAsync(); Assert.True(result.TerminalAcknowledged);
        Assert.Equal(1, f.Executor.Calls);
        Assert.Equal(operation == "start" ? 2 : 1, f.Transport.StartCalls);
        Assert.Equal(operation == "complete" ? 2 : 1, f.Transport.CompleteCalls);
        Assert.All(f.Transport.ReceivedLeases, value => Assert.Same(f.Lease, value));
    }

    [Theory]
    [InlineData("duplicate")]
    [InlineData("actor")]
    [InlineData("assessment")]
    [InlineData("recipe")]
    [InlineData("hosts")]
    public async Task Entire_batch_is_checked_before_the_first_side_effect(string change)
    {
        await using var f = new Fixture(); var second = f.NewAction();
        second = change switch
        {
            "duplicate" => f.Action,
            "actor" => second with { Request = second.Request with { ActorOrganizationId = Guid.NewGuid() } },
            "assessment" => second with { Request = second.Request with { AssessmentId = Guid.NewGuid() } },
            "recipe" => second with { Request = second.Request with { ArtimationVersionId = Guid.NewGuid() } },
            "hosts" => second with { Request = second.Request with { AllowedHosts = ["unapproved.example.test"] } },
            _ => throw new InvalidOperationException()
        };
        f.Admissions.Enqueue(new(f.Decision(ArtimationScheduleStates.Waiting), [f.Action, second]));
        var result = await f.RunAsync(); Assert.False(result.TerminalAcknowledged);
        Assert.Equal(0, f.Executor.Calls); Assert.Equal(0, f.Transport.ObserveCalls);
    }

    [Fact]
    public async Task Earlier_Execute_cannot_be_repeated_by_a_later_response()
    {
        await using var f = new Fixture();
        f.Admissions.Enqueue(new(f.Decision(ArtimationScheduleStates.Waiting), [f.Action]));
        f.Admissions.Enqueue(new(f.Decision(ArtimationScheduleStates.Waiting), [f.Action]));
        var result = await f.RunAsync(); Assert.False(result.TerminalAcknowledged);
        Assert.Equal(1, f.Executor.Calls); Assert.Equal(1, f.Transport.ObserveCalls); Assert.Equal(0, f.Transport.CompleteCalls);
    }

    [Fact]
    public async Task Changed_execution_contract_stops_before_admitting_more_work()
    {
        await using var f = new Fixture();
        f.Admissions.Enqueue(new(f.Decision(ArtimationScheduleStates.Waiting), [f.Action]));
        f.Admissions.Enqueue(new(f.Decision(ArtimationScheduleStates.Succeeded) with { ExecutionContractFingerprint = new string('c', 64) }, []));
        var result = await f.RunAsync(); Assert.False(result.TerminalAcknowledged);
        Assert.Equal(1, f.Executor.Calls); Assert.Equal(0, f.Transport.CompleteCalls);
    }

    [Theory]
    [InlineData("invocation")]
    [InlineData("token")]
    public async Task Native_result_cannot_complete_a_different_receipt(string change)
    {
        await using var f = new Fixture(); f.QueueActionAndSuccess(); f.Executor.AlterResult = change;
        var result = await f.RunAsync(); Assert.False(result.TerminalAcknowledged);
        Assert.Equal(1, f.Executor.Calls); Assert.Equal(0, f.Transport.ObserveCalls); Assert.Equal(0, f.Transport.CompleteCalls);
    }

    [Fact]
    public async Task Altered_acknowledgment_does_not_count_as_the_recorded_observation()
    {
        await using var f = new Fixture(); f.QueueActionAndSuccess(); f.Transport.AlterAcknowledgment = true;
        var result = await f.RunAsync(); Assert.False(result.TerminalAcknowledged);
        Assert.Equal("artimation.runner.host.receipt_invalid", result.ReasonCode); Assert.Equal(0, f.Transport.CompleteCalls);
    }

    [Theory]
    [InlineData("Failed")]
    [InlineData("InDoubt")]
    [InlineData("ReviewRequired")]
    public async Task Unsettled_or_review_decisions_never_fabricate_terminal_success(string state)
    {
        await using var f = new Fixture(); f.Admissions.Enqueue(new(f.Decision(state), []));
        var result = await f.RunAsync(); Assert.False(result.TerminalAcknowledged);
        Assert.Equal(0, f.Executor.Calls); Assert.Equal(state == "Failed" ? 1 : 0, f.Transport.CompleteCalls); Assert.Equal(1, f.Executor.Disposals);
    }

    [Fact]
    public async Task Already_cancelled_Start_control_is_terminal_ack_without_another_settlement()
    {
        await using var f = new Fixture(); f.Transport.CancelAtStart = true;
        var result = await f.RunAsync(); Assert.True(result.TerminalAcknowledged);
        Assert.Equal("artimation.runner.host.cancelled", result.ReasonCode);
        Assert.Equal(0, f.Executor.Calls); Assert.Equal(0, f.Transport.CompleteCalls); Assert.Equal(0, f.Executor.Disposals);
    }
    [Fact]
    public async Task Acknowledged_cancellation_stops_inflight_native_work_before_supported_settlement()
    {
        await using var f = new Fixture(); f.QueueActionAndSuccess();
        f.Executor.BlockUntilCancellation = true; f.Transport.CancelOnHeartbeat = true;
        var running = f.RunAsync(); await f.Executor.Entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        f.HeartbeatTicks.Release();
        var result = await running.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.True(result.TerminalAcknowledged); Assert.Equal("artimation.runner.host.cancelled", result.ReasonCode);
        Assert.Equal(1, f.Executor.Cancellations); Assert.Equal(1, f.Executor.Disposals);
        Assert.Equal(0, f.Transport.ObserveCalls); Assert.Equal(1, f.Transport.CompleteCalls);
    }

    [Fact]
    public async Task Authority_heartbeat_denial_cancels_native_work_and_leaves_recovery_to_server()
    {
        await using var f = new Fixture(); f.QueueActionAndSuccess(); f.Executor.BlockUntilCancellation = true;
        f.Transport.DenyHeartbeat = true;
        var running = f.RunAsync(); await f.Executor.Entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        f.HeartbeatTicks.Release();
        var result = await running.WaitAsync(TimeSpan.FromSeconds(5)); Assert.False(result.TerminalAcknowledged);
        Assert.Equal(1, f.Executor.Cancellations); Assert.Equal(1, f.Executor.Disposals);
        Assert.Equal(0, f.Transport.ObserveCalls); Assert.Equal(0, f.Transport.CompleteCalls);
    }

    [Fact]
    public async Task Lost_registry_heartbeat_response_refreshes_current_registration_before_exact_lease_renewal()
    {
        await using var f = new Fixture(); f.QueueActionAndSuccess();
        f.Executor.Release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        f.Transport.LoseFirstRegistryHeartbeat = true;
        var running = f.RunAsync(); await f.Executor.Entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        f.HeartbeatTicks.Release();
        await f.Transport.HeartbeatObserved.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.False(running.IsCompleted); Assert.Equal(2, f.Transport.SelfCalls);
        Assert.Equal(1, f.Transport.RegistryHeartbeatCalls); Assert.Equal(1, f.Transport.HeartbeatCalls);
        f.Executor.Release.TrySetResult();
        var result = await running.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.True(result.TerminalAcknowledged); Assert.Equal("artimation.runner.host.succeeded", result.ReasonCode);
        Assert.Equal(0, f.Executor.Cancellations); Assert.Equal(1, f.Executor.Calls);
    }

    [Fact]
    public async Task Transient_exact_lease_heartbeat_is_retried_without_repeating_native_work()
    {
        await using var f = new Fixture(); f.QueueActionAndSuccess();
        f.Executor.Release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        f.Transport.LoseFirstHeartbeat = true;
        var running = f.RunAsync(); await f.Executor.Entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        f.HeartbeatTicks.Release();
        await f.Transport.HeartbeatObserved.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.False(running.IsCompleted); Assert.Equal(2, f.Transport.HeartbeatCalls);
        f.Executor.Release.TrySetResult();
        var result = await running.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.True(result.TerminalAcknowledged); Assert.Equal("artimation.runner.host.succeeded", result.ReasonCode);
        Assert.Equal(0, f.Executor.Cancellations); Assert.Equal(1, f.Executor.Calls);
    }

    [Fact]
    public async Task Local_shutdown_cancels_and_disposes_but_never_claims_server_cancellation()
    {
        await using var f = new Fixture(); f.QueueActionAndSuccess(); f.Executor.BlockUntilCancellation = true;
        using var stop = new CancellationTokenSource(); var running = f.RunAsync(stop.Token);
        await f.Executor.Entered.Task.WaitAsync(TimeSpan.FromSeconds(5)); stop.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => running);
        Assert.Equal(1, f.Executor.Disposals); Assert.Equal(0, f.Transport.CompleteCalls);
    }

    [Fact]
    public async Task Review_continuations_do_not_confuse_attempt_number_with_charged_retry_ceiling()
    {
        await using var f = new Fixture(); f.Lease = f.Lease with { AttemptNumber = 7 }; f.QueueActionAndSuccess();
        var result = await f.RunAsync(); Assert.True(result.TerminalAcknowledged);
        Assert.Equal(1, f.Executor.Calls); Assert.Equal(1, f.Transport.CompleteCalls);
    }

    [Fact]
    public async Task Earlier_native_await_cannot_authorize_a_later_action_past_its_exact_deadline()
    {
        await using var f = new Fixture(); var second = f.NewAction();
        f.Admissions.Enqueue(new(f.Decision("Waiting"), [f.Action, second]));
        f.Executor.AfterFirst = () => f.Clock.UtcNow += TimeSpan.FromSeconds(60);
        var result = await f.RunAsync(); Assert.False(result.TerminalAcknowledged);
        Assert.Equal("artimation.runner.host.action_deadline_elapsed", result.ReasonCode);
        Assert.Equal(1, f.Executor.Calls); Assert.Equal(1, f.Transport.ObserveCalls); Assert.Equal(0, f.Transport.CompleteCalls);
    }
    [Fact]
    public async Task A_claim_already_Running_is_not_a_process_restart_permission()
    {
        await using var f = new Fixture(); f.Lease = f.Lease with { JobState = "Running", AttemptState = "Running", WasReplay = true };
        var error = await Assert.ThrowsAsync<ArtimationRunnerHostException>(() => f.RunAsync());
        Assert.Equal("artimation.runner.host.claim_mismatch", error.Code);
        Assert.Equal(0, f.Transport.StartCalls); Assert.Equal(0, f.Executor.Calls);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Drained_failed_decision_requires_exact_server_terminal_ack_and_retries_only_that_control(bool lost)
    {
        await using var f = new Fixture(); f.Admissions.Enqueue(new(f.Decision("Failed"), []));
        f.Transport.FinishState = "Failed"; f.Transport.LoseFirstFinish = lost;
        var result = await f.RunAsync(); Assert.True(result.TerminalAcknowledged);
        Assert.Equal("artimation.runner.host.failed", result.ReasonCode); Assert.Equal(lost ? 2 : 1, f.Transport.CompleteCalls);
        Assert.Equal(0, f.Executor.Calls); Assert.Equal(0, f.Transport.ObserveCalls); Assert.Equal(1, f.Executor.Disposals);
        Assert.All(f.Transport.ReceivedLeases, lease => Assert.Same(f.Lease, lease));
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Failed_native_result_is_recorded_once_before_identifier_only_server_settlement(bool lost)
    {
        await using var f = new Fixture(); f.Admissions.Enqueue(new(f.Decision("Waiting"), [f.Action]));
        f.Executor.FailResult = true; f.Transport.ObservationState = "Failed"; f.Transport.FinishState = "Failed";
        f.Transport.LoseFirstOutcome = lost;
        var result = await f.RunAsync(); Assert.True(result.TerminalAcknowledged);
        Assert.Equal("artimation.runner.host.failed", result.ReasonCode); Assert.Equal(1, f.Executor.Calls);
        Assert.Equal(lost ? 2 : 1, f.Transport.ObserveCalls); Assert.Equal(1, f.Transport.CompleteCalls);
        Assert.False(f.Transport.Results[0].Succeeded); Assert.Equal(1, f.Executor.Disposals);
        if (lost) Assert.Same(f.Transport.Results[0], f.Transport.Results[1]);
    }
    [Theory]
    [InlineData(403)]
    [InlineData(409)]
    public async Task Failure_completion_denial_preserves_uncertainty_without_a_second_admission(int denial)
    {
        await using var f = new Fixture(); f.Admissions.Enqueue(new(f.Decision("Failed"), [])); f.Transport.DenyFinish = denial;
        var result = await f.RunAsync(); Assert.False(result.TerminalAcknowledged);
        Assert.Equal(1, f.Transport.CompleteCalls); Assert.Equal(1, f.Transport.AdmissionCalls); Assert.Equal(0, f.Executor.Calls);
    }
    [Theory]
    [InlineData("job")]
    [InlineData("execution")]
    [InlineData("target")]
    [InlineData("state")]
    [InlineData("timestamp")]
    public async Task Failure_completion_must_identify_the_exact_original_terminal_job(string change)
    {
        await using var f = new Fixture(); f.Admissions.Enqueue(new(f.Decision("Failed"), []));
        f.Transport.FinishState = "Failed"; f.Transport.AlterFinish = change;
        var result = await f.RunAsync(); Assert.False(result.TerminalAcknowledged);
        Assert.Equal("artimation.runner.host.completion_invalid", result.ReasonCode); Assert.Equal(1, f.Transport.CompleteCalls);
    }
    [Fact]
    public async Task Failed_decision_with_an_active_invocation_does_not_attempt_terminal_completion()
    {
        await using var f = new Fixture(); f.Admissions.Enqueue(new(f.Decision("Failed") with { ActiveInvocationCount = 1 }, []));
        var result = await f.RunAsync(); Assert.False(result.TerminalAcknowledged);
        Assert.Equal(0, f.Transport.CompleteCalls); Assert.Equal(0, f.Executor.Calls);
    }
    [Fact]
    public async Task Supported_server_cancellation_wins_a_failed_completion_race()
    {
        await using var f = new Fixture(); f.Admissions.Enqueue(new(f.Decision("Failed"), [])); f.Transport.FinishState = "Cancelled";
        var result = await f.RunAsync(); Assert.True(result.TerminalAcknowledged);
        Assert.Equal("artimation.runner.host.cancelled", result.ReasonCode); Assert.Equal(1, f.Transport.CompleteCalls);
    }

    [Fact]
    public async Task Output_staging_preserves_lease_heartbeats_and_observes_only_the_staged_result()
    {
        await using var f = new Fixture("Web", outputTransport: true);
        f.Action = f.WithType("browser.screenshot"); f.QueueActionAndSuccess();
        var bytes = new byte[] { 1, 2, 3 };
        f.Executor.CapturedOutputs = [new("file", bytes, Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)).ToLowerInvariant(), DateTime.UtcNow)];
        var staging = Assert.IsType<StagingTransport>(f.Transport);
        var running = f.RunAsync();
        await staging.Entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(0, f.Transport.ObserveCalls);
        f.HeartbeatTicks.Release();
        await staging.HeartbeatDuringStage.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.False(running.IsCompleted); Assert.Equal(1, f.Executor.Calls);
        staging.Release.TrySetResult();
        var result = await running.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.True(result.TerminalAcknowledged);
        Assert.Equal(1, staging.StageCalls); Assert.Equal(1, f.Transport.ObserveCalls); Assert.Equal(1, f.Transport.CompleteCalls);
        var observed = Assert.Single(f.Transport.Results);
        Assert.Null(observed.CapturedOutputs); Assert.Null(observed.DownloadCapture);
        Assert.Contains("stageId", observed.OutputsJson);
    }
    private sealed class Fixture : IAsyncDisposable, IArtimationNativeAttemptExecutorFactory
    {
        public ArtimationRunnerHostOptions Options;
        public ArtimationRunnerClaimControl Lease;
        public ArtimationRunnerAdmittedAction Action;
        public Queue<ArtimationRunnerAdmission> Admissions = new();
        public SemaphoreSlim HeartbeatTicks = new(0);
        public FakeTransport Transport;
        public FakeExecutor Executor = new();
        public ClockProvider Clock = new();
        public Fixture(string runnerType = "Windows", bool outputTransport = false)
        {
            Options = ArtimationNativeRunnerTransportTests.Options() with { RunnerType = runnerType,
                TargetMachineId = runnerType == "Windows" ? Guid.NewGuid() : null };
            Lease = ArtimationNativeRunnerTransportTests.Claim(Options, Guid.NewGuid());
            var request = new ArtimationNativeActionRequest(Guid.NewGuid(), Guid.NewGuid(), Lease.ExecutionId, Lease.AttemptId,
                Lease.RunnerInstanceId, Guid.NewGuid(), Lease.TargetOrganizationId, null, Guid.NewGuid(), Guid.NewGuid(),
                runnerType == "Windows" ? "windows.system-info" : "browser.navigate", 1, "{}", 5,
                DateTime.UtcNow.AddSeconds(30), [], [], []);
            Action = new(new(request.InvocationId, "Execute", "Running", "step", "root/step", request.ActionType, 1,
                "{}", ArtimationInvocationRules.Hash("{}"), null, null, null, null, request.InvocationConcurrencyToken), request);
            Transport = outputTransport ? new StagingTransport(this) : new FakeTransport(this);
        }
        public ArtimationRunnerAdmittedAction NewAction()
        {
            var id = Guid.NewGuid(); var token = Guid.NewGuid();
            return Action with { Request = Action.Request with { InvocationId = id, InvocationConcurrencyToken = token },
                Receipt = Action.Receipt with { InvocationId = id, ConcurrencyToken = token, FramePath = "root/second", NodeId = "second" } };
        }
        public ArtimationRunnerAdmittedAction WithType(string type) => Action with
            { Request = Action.Request with { ActionType = type }, Receipt = Action.Receipt with { ActionType = type } };
        public ArtimationRunnerAdmittedAction WithInputs(string json) => Action with
            { Request = Action.Request with { InputsJson = json }, Receipt = Action.Receipt with { InputsJson = json, InputFingerprint = ArtimationInvocationRules.Hash(json) } };
        public ArtimationScheduleDecision Decision(string state) => new(state, [], [], "{}", null, null, new string('d', 64));
        public void QueueActionAndSuccess()
        { Admissions.Enqueue(new(Decision("Waiting"), [Action])); Admissions.Enqueue(new(Decision("Succeeded"), [])); }
        public Task<ArtimationRunnerAttemptExit> RunAsync(CancellationToken ct = default) =>
            new ArtimationRunnerLeaseLifecycle(Transport, this, Options, Clock,
                (interval, token) => interval >= TimeSpan.FromSeconds(5) ? HeartbeatTicks.WaitAsync(token) : Task.CompletedTask).RunAsync(Lease, ct);
        public Task<IArtimationNativeAttemptExecutor> CreateAsync(ArtimationRunnerClaimControl lease, CancellationToken cancellationToken = default) =>
            Task.FromResult<IArtimationNativeAttemptExecutor>(Executor);
        public ValueTask DisposeAsync() { HeartbeatTicks.Dispose(); return ValueTask.CompletedTask; }
    }
    private sealed class ClockProvider : TimeProvider
    {
        public DateTimeOffset UtcNow = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => UtcNow;
    }

    private sealed class FakeExecutor : IArtimationNativeAttemptExecutor
    {
        public int Calls, Disposals, Cancellations;
        public bool BlockUntilCancellation, FailResult;
        public TaskCompletionSource? Release;
        public string? AlterResult;
        public IReadOnlyList<ArtimationNativeOutputCapture>? CapturedOutputs;
        public Action? AfterFirst;
        public TaskCompletionSource Entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public async Task<ArtimationNativeActionResult> ExecuteAsync(ArtimationNativeActionRequest request, CancellationToken cancellationToken = default)
        {
            Calls++; Entered.TrySetResult();
            if (BlockUntilCancellation)
            {
                try { await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken); }
                catch (OperationCanceledException) { Cancellations++; throw; }
            }
            if (Release is not null) await Release.Task.WaitAsync(cancellationToken);
            if (Calls == 1) AfterFirst?.Invoke();
            return new(AlterResult == "invocation" ? Guid.NewGuid() : request.InvocationId,
                AlterResult == "token" ? Guid.NewGuid() : request.InvocationConcurrencyToken, !FailResult, "{\"result\":{}}", FailResult ? "collection.failed" : null, FailResult ? "Native action did not succeed." : null, CapturedOutputs: CapturedOutputs);
        }
        public ValueTask DisposeAsync() { Disposals++; return ValueTask.CompletedTask; }
    }
    private sealed class StagingTransport(Fixture f) : FakeTransport(f), IArtimationRunnerOutputTransport
    {
        public int StageCalls;
        public TaskCompletionSource Entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource HeartbeatDuringStage = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public async Task<ArtimationNativeActionResult> StageOutputsAsync(ArtimationRunnerClaimControl lease,
            ArtimationNativeActionRequest request, ArtimationNativeActionResult result, CancellationToken cancellationToken = default)
        {
            StageCalls++; Assert.Same(f.Lease, lease); Assert.NotEmpty(result.CapturedOutputs!);
            Entered.TrySetResult(); await Release.Task.WaitAsync(cancellationToken);
            return result with { CapturedOutputs = null, DownloadCapture = null,
                OutputsJson = "{\"file\":{\"stageId\":\"" + Guid.NewGuid() + "\",\"receiptFingerprint\":\"" + new string('a', 64) + "\"}}" };
        }
        public override Task<ArtimationDispatchControl> HeartbeatAsync(ArtimationRunnerClaimControl lease, CancellationToken cancellationToken = default)
        {
            var control = base.HeartbeatAsync(lease, cancellationToken);
            if (Entered.Task.IsCompleted && !Release.Task.IsCompleted) HeartbeatDuringStage.TrySetResult();
            return control;
        }
    }
    private class FakeTransport(Fixture f) : IArtimationRunnerTransport
    {
        public int SelfCalls, RegistryHeartbeatCalls, HeartbeatCalls, StartCalls, AdmissionCalls, ObserveCalls, CompleteCalls;
        public bool LoseAdmission, LoseFirstOutcome, LoseFirstStart, LoseFirstFinish, LoseFirstRegistryHeartbeat,
            LoseFirstHeartbeat, AlterAcknowledgment, CancelOnHeartbeat, DenyHeartbeat, CancelAtStart;
        public string? FinishState, AlterFinish; public string ObservationState = "Waiting"; public int DenyFinish;
        public TaskCompletionSource HeartbeatObserved = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public List<ArtimationNativeActionResult> Results = new();
        public Dictionary<Guid, ArtimationRunnerAdmittedAction> Delivered = new();
        public List<ArtimationRunnerClaimControl> ReceivedLeases = new();
        public Task<ArtimationRunnerDescriptor> SelfAsync(CancellationToken cancellationToken = default)
        { SelfCalls++; return Task.FromResult(Registration()); }
        public Task<ArtimationRunnerDescriptor> RegistryHeartbeatAsync(ArtimationRunnerDescriptor current, CancellationToken cancellationToken = default)
        {
            RegistryHeartbeatCalls++;
            if (LoseFirstRegistryHeartbeat && RegistryHeartbeatCalls == 1)
                throw new ArtimationRunnerHostException("artimation.runner.host.transport_unavailable");
            return Task.FromResult(Registration());
        }
        public Task<ArtimationRunnerClaimControl?> ClaimAsync(Guid target, Guid requestId, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("The accepted-lease worker must not mint another claim.");
        public Task<ArtimationDispatchControl> StartAsync(ArtimationRunnerClaimControl lease, CancellationToken cancellationToken = default)
        {
            StartCalls++; ReceivedLeases.Add(lease);
            if (LoseFirstStart && StartCalls == 1) throw new ArtimationRunnerHostException("artimation.runner.host.transport_unavailable");
            return Task.FromResult(CancelAtStart ? Control() with { JobState = "Cancelled", AttemptState = "Cancelled", CancellationRequested = true } : Control());
        }
        public virtual Task<ArtimationDispatchControl> HeartbeatAsync(ArtimationRunnerClaimControl lease, CancellationToken cancellationToken = default)
        {
            HeartbeatCalls++;
            if (DenyHeartbeat) throw new ArtimationRunnerHostException("artimation.runner.operation.denied", 403);
            if (LoseFirstHeartbeat && HeartbeatCalls == 1)
                throw new ArtimationRunnerHostException("artimation.runner.host.transport_unavailable");
            HeartbeatObserved.TrySetResult();
            return Task.FromResult(Control() with { CancellationRequested = CancelOnHeartbeat });
        }
        public Task<ArtimationRunnerAdmission> AdmitNextAsync(ArtimationRunnerClaimControl lease, CancellationToken cancellationToken = default)
        {
            AdmissionCalls++; ReceivedLeases.Add(lease);
            if (LoseAdmission) throw new ArtimationRunnerHostException("artimation.runner.host.transport_unavailable");
            var admitted = f.Admissions.Dequeue();
            foreach (var action in admitted.Actions) Delivered.TryAdd(action.Request.InvocationId, action);
            return Task.FromResult(admitted);
        }
        public Task<ArtimationRunnerObservationReceipt> ObserveAsync(ArtimationRunnerClaimControl lease,
            ArtimationNativeActionResult result, CancellationToken cancellationToken = default)
        {
            ObserveCalls++; Results.Add(result); ReceivedLeases.Add(lease);
            if (LoseFirstOutcome && ObserveCalls == 1) throw new ArtimationRunnerHostException("artimation.runner.host.transport_unavailable");
            var outputs = ArtimationInvocationRules.CanonicalObject(result.OutputsJson, 65536);
            var action = Delivered[result.InvocationId];
            var receipt = action.Receipt with { Disposition = "Replay", State = result.Succeeded ? "Succeeded" : "Failed", OutputsJson = outputs,
                FailureCode = result.Succeeded ? null : result.FailureCode, FailureMessage = result.Succeeded ? null : "Native action did not succeed.",
                OutcomeFingerprint = ArtimationInvocationRules.OutcomeFingerprint(result.Succeeded, outputs, result.Succeeded ? null : result.FailureCode, result.Succeeded ? null : "Native action did not succeed."), ConcurrencyToken = Guid.NewGuid() };
            if (AlterAcknowledgment) receipt = receipt with { OutputsJson = "{\"result\":{\"altered\":true}}" };
            return Task.FromResult(new ArtimationRunnerObservationReceipt(receipt, f.Decision(ObservationState)));
        }
        public Task<ArtimationRunnerJobCompletion> CompleteAsync(ArtimationRunnerClaimControl lease, CancellationToken cancellationToken = default)
        {
            CompleteCalls++; ReceivedLeases.Add(lease);
            if (LoseFirstFinish && CompleteCalls == 1) throw new ArtimationRunnerHostException("artimation.runner.host.transport_unavailable");
            if (DenyFinish != 0) throw new ArtimationRunnerHostException("artimation.runner.operation.denied", DenyFinish);
            var state = CancelOnHeartbeat ? "Cancelled" : FinishState ?? "Succeeded";
            var finish = new ArtimationRunnerJobCompletion(lease.JobId, lease.ExecutionId, lease.TargetOrganizationId,
                state, state == "Cancelled", DateTime.UtcNow);
            finish = AlterFinish switch
            {
                "job" => finish with { Id = Guid.NewGuid() }, "execution" => finish with { ExecutionId = Guid.NewGuid() },
                "target" => finish with { TargetOrganizationId = Guid.NewGuid() }, "state" => finish with { State = "Succeeded" },
                "timestamp" => finish with { CompletedAtUtc = null }, _ => finish
            };
            return Task.FromResult(finish);
        }
        private ArtimationRunnerDescriptor Registration() => new(Guid.NewGuid(), f.Options.RunnerInstanceId, f.Options.RunnerType,
            "Organization", f.Options.TargetOrganizationIds[0], ["Commercial"], f.Options.ApplicationVersion, f.Options.BuildSha256,
            1, 1, true, DateTime.UtcNow, Guid.NewGuid());
        private ArtimationDispatchControl Control() => new(f.Lease.JobId, f.Lease.AttemptId, "Running", "Running", false, DateTime.UtcNow.AddSeconds(90));
    }
}
