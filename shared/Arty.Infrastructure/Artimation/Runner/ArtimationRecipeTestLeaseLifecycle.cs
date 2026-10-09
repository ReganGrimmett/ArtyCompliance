using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
namespace Arty.Infrastructure.Artimation.Runner;
/// <summary>Fresh test attempts only; no admission or native execution retry after uncertain delivery.</summary>
public sealed class ArtimationRecipeTestLeaseLifecycle(IArtimationRunnerTransport registry,IArtimationRecipeTestRunnerTransport transport,
    IArtimationRecipeTestExecutorFactory executors,ArtimationRunnerHostOptions host)
{
    public async Task<ArtimationRecipeTestCompletion?> RunAsync(ArtimationRecipeTestLease initial,CancellationToken ct=default)
    {
        ArtimationRecipeTestLeaseRules.Require(initial,host,DateTime.UtcNow);var fingerprint=ArtimationRecipeTestLeaseRules.Fingerprint(initial);
        using var deadline=CancellationTokenSource.CreateLinkedTokenSource(ct);deadline.CancelAfter(new[]{TimeSpan.FromSeconds(initial.TimeoutSeconds),initial.AdmittedNotAfterUtc-DateTime.UtcNow}.Min());
        using var authority=CancellationTokenSource.CreateLinkedTokenSource(deadline.Token);authority.CancelAfter(initial.LeaseExpiresAtUtc-DateTime.UtcNow);
        using var native=CancellationTokenSource.CreateLinkedTokenSource(authority.Token);using var supervisorStop=CancellationTokenSource.CreateLinkedTokenSource(authority.Token);
        using var controls=new SemaphoreSlim(1,1);var current=initial;var cancellation=initial.CancellationRequested;var executed=new HashSet<Guid>();
        IArtimationNativeAttemptExecutor? executor=null;Task? leaseSupervisor=null;Task? registrationSupervisor=null;string? purposeFingerprint=null;string? contract=null;
        try {
            var registration=await registry.SelfAsync(authority.Token);host.RequireRegistration(registration);
            leaseSupervisor=SuperviseLeaseAsync();registrationSupervisor=SuperviseRegistrationAsync();executor=await executors.CreateTestAsync(initial,authority.Token);
            while(true) {
                authority.Token.ThrowIfCancellationRequested();if(Volatile.Read(ref cancellation))return await FinishAsync();
                // A lost admission may already have created a durable invocation. Never request it again in this attempt.
                var admitted=await Controlled(token=>transport.AdmitTestAsync(current,token));
                RequireDecision(admitted.Decision);contract??=admitted.Decision.ExecutionContractFingerprint;
                if(contract!=admitted.Decision.ExecutionContractFingerprint||admitted.Actions is null||admitted.Actions.Count>host.MaximumActionsPerBatch||admitted.Actions.Count>0&&admitted.Decision.State is not ("Ready" or "Waiting"))throw Error();
                var ids=new HashSet<Guid>(executed);
                foreach(var request in admitted.Actions) {
                    if(!ArtimationNativePurposeRules.IsValid(request)||request.AuthoringTest is not { } purpose||request.InvocationId==Guid.Empty||request.InvocationConcurrencyToken==Guid.Empty||
                        !ids.Add(request.InvocationId)||request.ExecutionId!=initial.ExecutionId||request.AttemptId!=initial.AttemptId||request.RunnerInstanceId!=initial.RunnerInstanceId||
                        request.TargetOrganizationId!=initial.TargetOrganizationId||purpose.TestRunId!=initial.TestRunId||purpose.SnapshotId!=initial.SnapshotId||
                        request.NotAfterUtc<=DateTime.UtcNow||request.NotAfterUtc>initial.AdmittedNotAfterUtc||request.TimeoutSeconds is <1 or >600||
                        !ArtimationWorkflowActionCatalog.TryGet(request.ActionType,request.ActionVersion,out var descriptor)||descriptor is null||
                        !descriptor.SupportedRunnerTypes.Contains(host.RunnerType)||request.TimeoutSeconds>descriptor.MaximumTimeoutSeconds||
                        ArtimationInvocationRules.CanonicalObject(request.InputsJson,65536)!=request.InputsJson)throw Error();
                    var pin=ArtimationNativePurposeRules.Fingerprint(purpose);purposeFingerprint??=pin;if(purposeFingerprint!=pin)throw Error();
                }
                foreach(var request in admitted.Actions) {
                    if(Volatile.Read(ref cancellation))return await FinishAsync();authority.Token.ThrowIfCancellationRequested();
                    using var action=CancellationTokenSource.CreateLinkedTokenSource(native.Token);action.CancelAfter(request.NotAfterUtc-DateTime.UtcNow);
                    executed.Add(request.InvocationId);ArtimationNativeActionResult? observed=null;
                    try {
                        observed=await executor.ExecuteAsync(request,action.Token);
                        if(observed.InvocationId!=request.InvocationId||observed.ExpectedConcurrencyToken!=request.InvocationConcurrencyToken||observed.Succeeded&&(observed.FailureCode is not null||observed.FailureMessage is not null))throw Error();
                        var result=ArtimationRecipeTestCaptureObserver.Prepare(request,observed,DateTime.UtcNow);
                        if(result.CapturedOutputs is {Count:>0})
                            result=await transport.StageTestOutputsAsync(current,request,result,action.Token);
                        var decision=await Controlled(token=>RetryExact(t=>transport.ObserveTestAsync(current,result,t),token));RequireDecision(decision);
                        if(decision.ExecutionContractFingerprint!=contract)throw Error();
                    } finally {if(observed?.CapturedOutputs is { } captures)foreach(var capture in captures)Array.Clear(capture.Content);}
                }
                if(admitted.Actions.Count>0)continue;
                if(admitted.Decision.State is "Succeeded" or "Failed" or "InDoubt" or "ReviewRequired")return await FinishAsync();
                if(admitted.Decision.State!="Waiting")throw Error();
                var wait=admitted.Decision.NotBeforeUtc is DateTime notBefore&&notBefore>DateTime.UtcNow?notBefore-DateTime.UtcNow:TimeSpan.FromMilliseconds(250);
                await Task.Delay(wait>TimeSpan.FromSeconds(5)?TimeSpan.FromSeconds(5):wait,authority.Token);
            }
            async Task SuperviseLeaseAsync() {
                try {
                    while(true) {
                        await Task.Delay(TimeSpan.FromSeconds(host.HeartbeatIntervalSeconds),supervisorStop.Token);
                        // Lease renewal is independent of admission, outcome, staging and completion-control calls.
                        // A slow action-side response must not consume the runner's active-test authority.
                        var renewable=current;
                        var renewed=await RetryExact(token=>transport.HeartbeatTestAsync(renewable,token),supervisorStop.Token);
                        ArtimationRecipeTestLeaseRules.Require(renewed,host,DateTime.UtcNow);
                        if(ArtimationRecipeTestLeaseRules.Fingerprint(renewed)!=fingerprint)throw Error();current=renewed;authority.CancelAfter(renewed.LeaseExpiresAtUtc-DateTime.UtcNow);
                        if(renewed.CancellationRequested){Volatile.Write(ref cancellation,true);native.Cancel();}
                    }
                } catch(OperationCanceledException) when(supervisorStop.IsCancellationRequested){}
                catch(ArtimationRunnerHostException error) {
                    // Emit only the bounded server/transport reason code. This keeps secrets, request
                    // details and tenant data out of runner output while making lease loss diagnosable.
                    Console.Error.WriteLine(error.Code);authority.Cancel();
                }
                catch(ArtimationValidationException) {
                    Console.Error.WriteLine("artimation.runner.host.test_heartbeat_contract_invalid");authority.Cancel();
                }
                catch {
                    Console.Error.WriteLine("artimation.runner.host.test_heartbeat_failed");authority.Cancel();
                }
            }
            async Task SuperviseRegistrationAsync() {
                try {
                    while(true) {
                        await Task.Delay(TimeSpan.FromSeconds(host.HeartbeatIntervalSeconds),supervisorStop.Token);
                        try
                        {
                            try { registration=await registry.RegistryHeartbeatAsync(registration,supervisorStop.Token); }
                            catch(ArtimationRunnerHostException)
                            {
                                // Registry heartbeat responses carry a rotating concurrency token. A committed update,
                                // an overlapping control-plane read or an interrupted response can make the local copy
                                // stale without revoking this runner. Re-read the authenticated descriptor and verify
                                // every immutable host field. The independent test heartbeat remains the lease authority.
                                registration=await RetryExact(token=>registry.SelfAsync(token),supervisorStop.Token);
                            }
                            host.RequireRegistration(registration);
                        }
                        catch(ArtimationRunnerHostException error) when(error.IsTransient&&!supervisorStop.IsCancellationRequested)
                        {
                            // Registry availability is supporting health telemetry, not active test authority. The
                            // recipe-test heartbeat validates the current authenticated registration, binding, target,
                            // capacity lease and immutable build every cycle and will fail closed if any are revoked.
                        }
                    }
                } catch(OperationCanceledException) when(supervisorStop.IsCancellationRequested){}
                catch {authority.Cancel();}
            }
        }
        catch(OperationCanceledException) when(Volatile.Read(ref cancellation)&&!ct.IsCancellationRequested) {
            try{return await FinishAsync();}catch(ArtimationRunnerHostException){return null;}catch(OperationCanceledException) when(!ct.IsCancellationRequested){return null;}
        }
        catch(OperationCanceledException) when(!ct.IsCancellationRequested){return null;}
        catch(ArtimationRunnerHostException){return null;}
        catch(ArtimationValidationException){return null;}
        finally {
            supervisorStop.Cancel();
            if(leaseSupervisor is not null||registrationSupervisor is not null)
                await Task.WhenAll(leaseSupervisor??Task.CompletedTask,registrationSupervisor??Task.CompletedTask);
            if(executor is not null)await executor.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));
        }
        async Task<T> Controlled<T>(Func<CancellationToken,Task<T>> operation) {
            await controls.WaitAsync(authority.Token);try{return await operation(authority.Token);}finally{controls.Release();}
        }
        async Task<ArtimationRecipeTestCompletion> FinishAsync() {
            supervisorStop.Cancel();
            // Do not race a final heartbeat with terminal completion. Renewal itself stays independent
            // while actions run, then joins here after the configured workflow reaches its final step.
            if(leaseSupervisor is not null)await leaseSupervisor;
            var terminal=await Controlled(token=>RetryExact(t=>transport.CompleteTestAsync(current,t),token));
            var selector=new ArtimationRunnerTargetSelector(initial.TargetOrganizationId,ArtimationRunnerSelectorRules.NativeMayHaveBegun,initial.RequestId,null,
                initial.AttemptId,initial.ExecutionId,fingerprint,"RecipeAuthoringTest",initial.TestRunId,initial.SnapshotId);
            ArtimationRunnerAtomicSelectorStore.RequireTestSettlement(selector,terminal,host.RunnerInstanceId,host.TargetMachineId??host.RunnerInstanceId,DateTime.UtcNow);
            return terminal;
        }
        async Task<T> RetryExact<T>(Func<CancellationToken,Task<T>> operation,CancellationToken token) {
            for(var attempt=1;;attempt++)try{return await operation(token);}catch(ArtimationRunnerHostException error) when(error.IsTransient&&attempt<host.MaximumTransportAttempts){await Task.Delay(TimeSpan.FromMilliseconds(250*attempt),token);}
        }
    }
    private static void RequireDecision(ArtimationScheduleDecision decision) {
        if(decision is null||decision.State is not ("Ready" or "Waiting" or "Succeeded" or "Failed" or "InDoubt" or "ReviewRequired")||
            !ArtimationGovernanceRules.IsSha256(decision.ExecutionContractFingerprint)||decision.NotBeforeUtc is DateTime time&&time.Kind!=DateTimeKind.Utc)throw Error();
    }
    private static ArtimationRunnerHostException Error()=>ArtimationRunnerPollingOptions.Error("test_lifecycle_invalid");
}
