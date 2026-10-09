using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Security.Cryptography;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Arty.Infrastructure.Artimation.Runner;
namespace Arty.Api.Tests.Artimation;
public sealed class ArtimationRecipeTestNativeHostTests
{
    internal static ArtimationRecipeTestLease Lease(ArtimationRunnerHostOptions host,Guid? request=null)=>new(Guid.NewGuid(),Guid.NewGuid(),host.TargetOrganizationIds[0],Guid.NewGuid(),
        Guid.NewGuid(),host.RunnerInstanceId,host.TargetMachineId??host.RunnerInstanceId,Guid.NewGuid(),DateTime.UtcNow.AddSeconds(60),1,host.ApplicationVersion,host.BuildSha256,120,DateTime.UtcNow.AddMinutes(2),false,false,request??Guid.NewGuid());
    internal static ArtimationRecipeTestCompletion Receipt(ArtimationRecipeTestLease lease)=>new(lease.TestRunId,lease.TargetOrganizationId,lease.ExecutionId,"Succeeded",false,DateTime.UtcNow,new('e',64),
        lease.RequestId,lease.SnapshotId,lease.AttemptId,lease.RunnerInstanceId,lease.TargetMachineId,ArtimationRecipeTestLeaseRules.Fingerprint(lease));
    internal static ArtimationNativeActionRequest Action(ArtimationRecipeTestLease lease)
    {
        var request=ArtimationNativePurposeTests.Authoring(ArtimationNativePurposeTests.Request()) with{ExecutionId=lease.ExecutionId,AttemptId=lease.AttemptId,RunnerInstanceId=lease.RunnerInstanceId,
            ActorOrganizationId=lease.TargetOrganizationId,TargetOrganizationId=lease.TargetOrganizationId,NotAfterUtc=DateTime.UtcNow.AddSeconds(30)};
        return request with{AuthoringTest=ArtimationNativePurposeTests.Binding(request) with{TestRunId=lease.TestRunId,SnapshotId=lease.SnapshotId,AdmittedNotAfterUtc=lease.AdmittedNotAfterUtc}};
    }
    [Fact]
    public async Task Durable_test_selector_survives_restart_without_lease_source_or_production_job()
    {
        await using var f=new ArtimationRunnerSelectorTestDirectory();var lease=Lease(f.Host);
        await using(var first=await f.OpenAsync()){await first.PersistPendingTestAsync(f.Target,lease.RequestId,default);await first.PersistTestMayHaveBegunAsync(lease,default);}
        await using var reopened=await f.OpenAsync();var original=Assert.Single(reopened.Snapshot.Targets);
        Assert.Equal("RecipeAuthoringTest",original.NativePurpose);Assert.Null(original.JobId);Assert.Equal(lease.SnapshotId,original.SnapshotId);
        var wire=await File.ReadAllTextAsync(f.Path);Assert.DoesNotContain(lease.LeaseToken.ToString(),wire);Assert.DoesNotContain("leaseToken",wire);Assert.DoesNotContain("source",wire);
        Assert.False((await File.ReadAllBytesAsync(f.Path)).AsSpan().StartsWith(new byte[]{239,187,191}));
        await reopened.AcknowledgeTestAsync(original,Receipt(lease),lease.RunnerInstanceId,lease.TargetMachineId,default);
        Assert.Equal(ArtimationRunnerSelectorRules.Idle,Assert.Single(reopened.Snapshot.Targets).Phase);
    }
    [Theory]
    [InlineData("request")][InlineData("target")][InlineData("snapshot")][InlineData("attempt")][InlineData("runner")][InlineData("machine")]
    [InlineData("lease")][InlineData("future")][InlineData("incomplete")][InlineData("cancel")]
    public async Task Foreign_or_unproven_terminal_receipt_cannot_clear_native_selector(string change)
    {
        await using var f=new ArtimationRunnerSelectorTestDirectory();await using var store=await f.OpenAsync();var lease=Lease(f.Host);
        await store.PersistPendingTestAsync(f.Target,lease.RequestId,default);await store.PersistTestMayHaveBegunAsync(lease,default);var original=Assert.Single(store.Snapshot.Targets);var before=await File.ReadAllBytesAsync(f.Path);
        var receipt=Receipt(lease);receipt=change switch{
            "request"=>receipt with{RequestId=Guid.NewGuid()},"target"=>receipt with{TargetOrganizationId=Guid.NewGuid()},"snapshot"=>receipt with{SnapshotId=Guid.NewGuid()},
            "attempt"=>receipt with{AttemptId=Guid.NewGuid()},"runner"=>receipt with{RunnerInstanceId=Guid.NewGuid()},"machine"=>receipt with{TargetMachineId=Guid.NewGuid()},
            "lease"=>receipt with{LeaseFingerprint=new('b',64)},"future"=>receipt with{CompletedAtUtc=DateTime.UtcNow.AddHours(1)},"cancel"=>receipt with{State="Cancelled",CancellationRequested=false},
            _=>receipt with{State="Running",CompletionFingerprint=null}};
        await Assert.ThrowsAsync<ArtimationRunnerHostException>(()=>store.AcknowledgeTestAsync(original,receipt,lease.RunnerInstanceId,lease.TargetMachineId,default));
        Assert.Equal(before,await File.ReadAllBytesAsync(f.Path));
    }
    [Fact]
    public async Task Production_no_work_polls_tests_and_commits_native_barrier_before_execution()
    {
        await using var f=new ArtimationRunnerSelectorTestDirectory();await using var store=await f.OpenAsync();var t=new Transport(f.Host);var factory=new Factory();
        factory.OnExecute=()=>Assert.Equal(ArtimationRunnerSelectorRules.NativeMayHaveBegun,store.Snapshot.Targets[0].Phase);
        var result=await new ArtimationRunnerSerialPoller(f.Host,f.Polling with{MaximumCycles=1},t,store,factory).RunAsync();
        Assert.True(result.TerminalAcknowledged);Assert.Equal(1,t.TestClaims);Assert.Equal(1,factory.Executions);Assert.Equal(2,t.Admissions);Assert.Equal(1,t.Observations);Assert.Equal(1,t.Completions);Assert.True(factory.Disposed);
        Assert.Equal(ArtimationRunnerSelectorRules.Idle,store.Snapshot.Targets[0].Phase);
    }
    [Theory][InlineData(false)][InlineData(true)]
    public async Task Restart_only_reads_original_settlement_and_never_admits_or_executes(bool settled)
    {
        await using var f=new ArtimationRunnerSelectorTestDirectory();var lease=Lease(f.Host);
        await using(var prior=await f.OpenAsync()){await prior.PersistPendingTestAsync(f.Target,lease.RequestId,default);await prior.PersistTestMayHaveBegunAsync(lease,default);}
        await using var store=await f.OpenAsync();var t=new Transport(f.Host){LeaseValue=lease,Settlement=settled?Receipt(lease):null};var factory=new Factory();
        var result=await new ArtimationRunnerSerialPoller(f.Host,f.Polling with{MaximumCycles=1},t,store,factory).RunAsync();
        Assert.Equal(settled,result.TerminalAcknowledged);Assert.Equal(1,t.Settlements);Assert.Equal(0,t.TestClaims);Assert.Equal(0,t.Admissions);Assert.Equal(0,factory.Executions);
        Assert.Equal(lease.RequestId,t.SettlementRequest);
    }
    [Theory][InlineData("lost_admission")][InlineData("foreign_batch")][InlineData("duplicate_action")][InlineData("terminal_actions")]
    public async Task Uncertain_or_invalid_admission_never_retries_native_effects(string change)
    {
        var host=ArtimationNativeRunnerTransportTests.Options();var t=new Transport(host){Fault=change};var lease=Lease(host);t.LeaseValue=lease;var factory=new Factory();
        var result=await new ArtimationRecipeTestLeaseLifecycle(t,t,factory,host).RunAsync(lease);
        Assert.Null(result);Assert.Equal(1,t.Admissions);Assert.Equal(0,factory.Executions);Assert.True(factory.Disposed);Assert.Equal(0,t.Completions);
    }
    [Fact]
    public async Task Lost_observation_replays_exact_result_without_reexecuting_the_action()
    {
        var host=ArtimationNativeRunnerTransportTests.Options();var t=new Transport(host){Fault="lost_observation"};var lease=Lease(host);t.LeaseValue=lease;var factory=new Factory();
        var result=await new ArtimationRecipeTestLeaseLifecycle(t,t,factory,host).RunAsync(lease);
        Assert.NotNull(result);Assert.Equal(1,factory.Executions);Assert.Equal(2,t.Observations);Assert.Equal(t.Results[0],t.Results[1]);
    }
    [Theory][InlineData("transient_registry_heartbeat")][InlineData("transient_test_heartbeat")]
    public async Task Transient_heartbeat_loss_renews_authority_until_long_action_finishes(string fault)
    {
        var host=ArtimationNativeRunnerTransportTests.Options() with{HeartbeatIntervalSeconds=5,MaximumTransportAttempts=3};
        var lease=Lease(host);var t=new Transport(host){Fault=fault,LeaseValue=lease};
        var factory=new Factory{ExecutionHook=async(request,ct)=>{await Task.Delay(TimeSpan.FromMilliseconds(6500),ct);return new(request.InvocationId,request.InvocationConcurrencyToken,true,"{}",null,null);}};
        var result=await new ArtimationRecipeTestLeaseLifecycle(t,t,factory,host).RunAsync(lease);
        Assert.NotNull(result);Assert.Equal("Succeeded",result.State);Assert.Equal(1,factory.Executions);Assert.Equal(1,t.Observations);Assert.Equal(1,t.Completions);
        if(fault=="transient_registry_heartbeat")Assert.Equal(1,t.RegistryHeartbeats);
        else Assert.True(t.TestHeartbeats>=2);
    }
    [Fact]
    public async Task Unavailable_registry_control_plane_does_not_end_a_healthy_test_before_its_final_action()
    {
        var host=ArtimationNativeRunnerTransportTests.Options() with{HeartbeatIntervalSeconds=5,MaximumTransportAttempts=3};
        var lease=Lease(host);var t=new Transport(host){Fault="unavailable_registry_control",LeaseValue=lease};
        var factory=new Factory{ExecutionHook=async(request,ct)=>{await Task.Delay(TimeSpan.FromMilliseconds(10500),ct);return new(request.InvocationId,request.InvocationConcurrencyToken,true,"{}",null,null);}};
        var result=await new ArtimationRecipeTestLeaseLifecycle(t,t,factory,host).RunAsync(lease);
        Assert.NotNull(result);Assert.Equal("Succeeded",result.State);Assert.Equal(1,factory.Executions);Assert.True(t.TestHeartbeats>=2);
        Assert.True(t.RegistryHeartbeats>=1);Assert.True(t.SelfReads>1);Assert.Equal(1,t.Observations);Assert.Equal(1,t.Completions);
    }
    [Fact]
    public async Task Blocked_registry_heartbeat_cannot_starve_active_test_lease_renewal()
    {
        var host=ArtimationNativeRunnerTransportTests.Options() with{HeartbeatIntervalSeconds=5,MaximumTransportAttempts=3};
        var lease=Lease(host);var t=new Transport(host){Fault="blocked_registry_heartbeat",LeaseValue=lease};
        var factory=new Factory{ExecutionHook=async(request,ct)=>{await Task.Delay(TimeSpan.FromMilliseconds(10500),ct);return new(request.InvocationId,request.InvocationConcurrencyToken,true,"{}",null,null);}};
        var result=await new ArtimationRecipeTestLeaseLifecycle(t,t,factory,host).RunAsync(lease);
        Assert.NotNull(result);Assert.Equal("Succeeded",result.State);Assert.Equal(1,factory.Executions);Assert.True(t.TestHeartbeats>=2);Assert.Equal(1,t.RegistryHeartbeats);
        Assert.Equal(1,t.Observations);Assert.Equal(1,t.Completions);
    }
    [Fact]
    public async Task Blocked_action_outcome_cannot_starve_active_test_lease_renewal()
    {
        var host=ArtimationNativeRunnerTransportTests.Options() with{HeartbeatIntervalSeconds=5,MaximumTransportAttempts=3};
        var lease=Lease(host) with{LeaseExpiresAtUtc=DateTime.UtcNow.AddSeconds(8)};
        var t=new Transport(host){Fault="blocked_observation",LeaseValue=lease};var factory=new Factory();
        var result=await new ArtimationRecipeTestLeaseLifecycle(t,t,factory,host).RunAsync(lease);
        Assert.NotNull(result);Assert.Equal("Succeeded",result.State);Assert.Equal(1,factory.Executions);
        Assert.True(t.TestHeartbeats>=2);Assert.Equal(1,t.Observations);Assert.Equal(1,t.Completions);
    }
    [Fact]
    public async Task Private_capture_is_sealed_without_production_evidence_stage_and_content_is_erased()
    {
        var host=ArtimationNativeRunnerTransportTests.Options();var lease=Lease(host);var request=Action(lease) with{ActionType="browser.screenshot"};var bytes=Encoding.UTF8.GetBytes("private-capture");var hash=Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        var payload=new JsonObject{["file"]=new JsonObject{["fileName"]="reference.png",["contentType"]="image/png",["bytes"]=bytes.Length,["sha256"]=hash}};
        var t=new Transport(host){LeaseValue=lease,ActionValue=request};var factory=new Factory{Result=new(request.InvocationId,request.InvocationConcurrencyToken,true,payload.ToJsonString(),null,null,
            CapturedOutputs:[new("file",bytes,hash,DateTime.UtcNow)])};
        Assert.NotNull(await new ArtimationRecipeTestLeaseLifecycle(t,t,factory,host).RunAsync(lease));
        var observation=Assert.Single(t.Results);Assert.Null(observation.CapturedOutputs);Assert.DoesNotContain("stageId",observation.OutputsJson);
        using var output=JsonDocument.Parse(observation.OutputsJson);var file=output.RootElement.GetProperty("file");Assert.Equal(request.InvocationId,ArtimationRecipeTestCaptureRules.Require(file,request.AuthoringTest!).InvocationId);
        Assert.True(ArtimationRecipeTestCaptureRules.Matches(file,"screenshot",request.AuthoringTest!,"{}"));Assert.All(bytes,b=>Assert.Equal((byte)0,b));
    }
    [Theory][InlineData("cancel")][InlineData("heartbeat_mismatch")][InlineData("registration_mismatch")]
    public async Task Heartbeat_cancellation_or_changed_snapshot_stops_native_work_and_preserves_unknown_outcome(string change)
    {
        var host=ArtimationNativeRunnerTransportTests.Options() with{HeartbeatIntervalSeconds=5};var lease=Lease(host);var t=new Transport(host){LeaseValue=lease,Fault=change};
        var factory=new Factory{ExecutionHook=async(request,ct)=>{await Task.Delay(Timeout.InfiniteTimeSpan,ct);throw new InvalidOperationException();}};
        var result=await new ArtimationRecipeTestLeaseLifecycle(t,t,factory,host).RunAsync(lease);
        if(change=="cancel"){Assert.NotNull(result);Assert.Equal("Cancelled",result.State);Assert.True(result.CancellationRequested);Assert.Equal(1,t.Completions);}
        else{Assert.Null(result);Assert.Equal(0,t.Completions);}
        Assert.Equal(1,factory.Executions);Assert.Equal(0,t.Observations);Assert.True(factory.Disposed);
    }
    [Theory][InlineData("machine")][InlineData("runner")][InlineData("target")][InlineData("deadline")][InlineData("expiry")][InlineData("protocol")][InlineData("build")][InlineData("request")]
    public async Task Invalid_test_lease_is_rejected_before_native_factory(string mutation)
    {
        var host=ArtimationNativeRunnerTransportTests.Options();var lease=Lease(host);var t=new Transport(host);var factory=new Factory();
        lease=mutation switch{"machine"=>lease with{TargetMachineId=Guid.NewGuid()},"runner"=>lease with{RunnerInstanceId=Guid.NewGuid()},"target"=>lease with{TargetOrganizationId=Guid.NewGuid()},
            "deadline"=>lease with{AdmittedNotAfterUtc=DateTime.UtcNow.AddSeconds(-1)},"expiry"=>lease with{LeaseExpiresAtUtc=DateTime.UtcNow.AddMinutes(3)},
            "protocol"=>lease with{ProtocolVersion=99},"build"=>lease with{BuildSha256=new('b',64)},_=>lease with{RequestId=Guid.Empty}};
        await Assert.ThrowsAsync<ArtimationRunnerHostException>(()=>new ArtimationRecipeTestLeaseLifecycle(t,t,factory,host).RunAsync(lease));
        Assert.Equal(0,factory.Executions);Assert.Equal(0,t.Admissions);
    }
    private sealed class Factory:IArtimationRecipeTestExecutorFactory,IArtimationNativeAttemptExecutorFactory,IArtimationNativeAttemptExecutor
    {
        internal int Executions;internal bool Disposed;internal Action? OnExecute;internal ArtimationNativeActionResult? Result;internal Func<ArtimationNativeActionRequest,CancellationToken,Task<ArtimationNativeActionResult>>? ExecutionHook;
        public Task<IArtimationNativeAttemptExecutor> CreateTestAsync(ArtimationRecipeTestLease lease,CancellationToken ct=default)=>Task.FromResult<IArtimationNativeAttemptExecutor>(this);
        public Task<IArtimationNativeAttemptExecutor> CreateAsync(ArtimationRunnerClaimControl lease,CancellationToken ct=default)=>throw new InvalidOperationException("Production must not execute.");
        public Task<ArtimationNativeActionResult> ExecuteAsync(ArtimationNativeActionRequest request,CancellationToken ct=default){ct.ThrowIfCancellationRequested();Executions++;OnExecute?.Invoke();if(ExecutionHook is not null)return ExecutionHook(request,ct);return Task.FromResult(Result??new(request.InvocationId,request.InvocationConcurrencyToken,true,"{}",null,null));}
        public ValueTask DisposeAsync(){Disposed=true;return ValueTask.CompletedTask;}
    }
    private sealed class Transport(ArtimationRunnerHostOptions host):IArtimationRecipeTestRunnerTransport,IArtimationRunnerTransport
    {
        internal ArtimationRecipeTestLease? LeaseValue;internal ArtimationRecipeTestCompletion? Settlement;internal ArtimationNativeActionRequest? ActionValue;internal string? Fault;
        internal int TestClaims,Admissions,Observations,Completions,Settlements,RegistryHeartbeats,TestHeartbeats,SelfReads;internal Guid SettlementRequest;internal List<ArtimationNativeActionResult> Results=[];internal TaskCompletionSource SecondTestHeartbeat=new(TaskCreationOptions.RunContinuationsAsynchronously);
        private ArtimationScheduleDecision Decision(string state)=>new(state,[],[],"{}",null,null,new('d',64));
        public Task<ArtimationRecipeTestLease?> ClaimTestAsync(Guid target,Guid request,CancellationToken ct=default){TestClaims++;LeaseValue??=Lease(host,request);return Task.FromResult<ArtimationRecipeTestLease?>(LeaseValue);}
        public Task<ArtimationRecipeTestLease> HeartbeatTestAsync(ArtimationRecipeTestLease lease,CancellationToken ct=default)
        {
            TestHeartbeats++;if(TestHeartbeats>=2)SecondTestHeartbeat.TrySetResult();if(Fault=="transient_test_heartbeat"&&TestHeartbeats==1)throw new ArtimationRunnerHostException("artimation.runner.host.transport_unavailable");
            return Task.FromResult(lease with{LeaseExpiresAtUtc=DateTime.UtcNow.AddSeconds(60),CancellationRequested=Fault=="cancel",SnapshotId=Fault=="heartbeat_mismatch"?Guid.NewGuid():lease.SnapshotId});
        }
        public Task<ArtimationRecipeTestAdmission> AdmitTestAsync(ArtimationRecipeTestLease lease,CancellationToken ct=default){
            Admissions++;if(Fault=="lost_admission")throw new ArtimationRunnerHostException("artimation.runner.host.transport_unavailable");
            var action=ActionValue??=Action(lease);if(Fault=="foreign_batch")action=action with{TargetOrganizationId=Guid.NewGuid()};
            return Task.FromResult(Admissions>1?new ArtimationRecipeTestAdmission(Decision("Succeeded"),[]):new(Decision(Fault=="terminal_actions"?"Succeeded":"Ready"),Fault=="duplicate_action"?[action,action]:[action]));}
        public Task<ArtimationNativeActionResult> StageTestOutputsAsync(ArtimationRecipeTestLease lease,ArtimationNativeActionRequest request,ArtimationNativeActionResult result,CancellationToken ct=default)
        {
            Assert.NotEmpty(result.CapturedOutputs!);
            return Task.FromResult(result with{CapturedOutputs=null,DownloadCapture=null});
        }
        public async Task<ArtimationScheduleDecision> ObserveTestAsync(ArtimationRecipeTestLease lease,ArtimationNativeActionResult result,CancellationToken ct=default){Results.Add(result);Observations++;if(Fault=="lost_observation"&&Observations==1)throw new ArtimationRunnerHostException("artimation.runner.host.transport_unavailable");if(Fault=="blocked_observation")await SecondTestHeartbeat.Task.WaitAsync(ct);return Decision("Succeeded");}
        public Task<ArtimationRecipeTestCompletion> CompleteTestAsync(ArtimationRecipeTestLease lease,CancellationToken ct=default){Completions++;return Task.FromResult(Fault=="cancel"?Receipt(lease) with{State="Cancelled",CancellationRequested=true}:Receipt(lease));}
        public Task<ArtimationRecipeTestCompletion?> ReadTestSettlementAsync(Guid target,Guid request,CancellationToken ct=default){Settlements++;SettlementRequest=request;return Task.FromResult(Settlement);}
        public Task<ArtimationRunnerDescriptor> SelfAsync(CancellationToken ct=default)
        {
            SelfReads++;if(Fault=="unavailable_registry_control"&&SelfReads>1)throw new ArtimationRunnerHostException("artimation.runner.host.transport_unavailable");
            return Task.FromResult(new ArtimationRunnerDescriptor(Guid.NewGuid(),host.RunnerInstanceId,host.RunnerType,"Organization",host.TargetOrganizationIds[0],["Commercial"],host.ApplicationVersion,host.BuildSha256,1,1,true,DateTime.UtcNow,Guid.NewGuid()));
        }
        public async Task<ArtimationRunnerDescriptor> RegistryHeartbeatAsync(ArtimationRunnerDescriptor registration,CancellationToken ct=default)
        {
            RegistryHeartbeats++;if(Fault=="transient_registry_heartbeat"&&RegistryHeartbeats==1)throw new ArtimationRunnerHostException("artimation.runner.host.transport_unavailable");
            if(Fault=="stale_registry_heartbeat"&&RegistryHeartbeats==2)throw new ArtimationRunnerHostException("artimation.runner.registry.concurrency_conflict",403);
            if(Fault=="unavailable_registry_control")throw new ArtimationRunnerHostException("artimation.runner.host.transport_unavailable");
            if(Fault=="blocked_registry_heartbeat")await Task.Delay(Timeout.InfiniteTimeSpan,ct);
            var self=await SelfAsync(ct);return Fault=="registration_mismatch"?self with{BuildSha256=new('b',64)}:self;
        }
        public Task<ArtimationRunnerClaimControl?> ClaimAsync(Guid target,Guid request,CancellationToken ct=default)=>Task.FromResult<ArtimationRunnerClaimControl?>(null);
        public Task<ArtimationDispatchControl> StartAsync(ArtimationRunnerClaimControl lease,CancellationToken ct=default)=>throw new InvalidOperationException();
        public Task<ArtimationDispatchControl> HeartbeatAsync(ArtimationRunnerClaimControl lease,CancellationToken ct=default)=>throw new InvalidOperationException();
        public Task<ArtimationRunnerAdmission> AdmitNextAsync(ArtimationRunnerClaimControl lease,CancellationToken ct=default)=>throw new InvalidOperationException();
        public Task<ArtimationRunnerObservationReceipt> ObserveAsync(ArtimationRunnerClaimControl lease,ArtimationNativeActionResult result,CancellationToken ct=default)=>throw new InvalidOperationException();
        public Task<ArtimationRunnerJobCompletion> CompleteAsync(ArtimationRunnerClaimControl lease,CancellationToken ct=default)=>throw new InvalidOperationException();
    }
}
