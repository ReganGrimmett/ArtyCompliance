using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
namespace Arty.Infrastructure.Artimation.Runner;
public sealed partial class ArtimationRunnerHttpTransport:IArtimationRecipeTestRunnerTransport
{
    private ArtimationRecipeTestClaimRequest TestClaim(Guid target,Guid requestId)
    {
        RequireRecoveryTarget(target);if(requestId==Guid.Empty)throw ArtimationRunnerPollingOptions.Error("test_selector_invalid");
        return new(requestId,ArtimationProtocol.CurrentVersion,_options.ApplicationVersion,_options.BuildSha256,_options.TargetMachineId??_options.RunnerInstanceId);
    }
    public async Task<ArtimationRecipeTestLease?> ClaimTestAsync(Guid target,Guid requestId,CancellationToken ct=default)
    {
        var lease=await SendAsync<ArtimationRecipeTestLease>(HttpMethod.Post,$"api/artimation/runner/targets/{target:D}/recipe-tests/claim",TestClaim(target,requestId),true,ct);
        if(lease is not null) {
            ArtimationRecipeTestLeaseRules.Require(lease,_options,_clock.GetUtcNow().UtcDateTime);
            if(lease.TargetOrganizationId!=target||lease.RequestId!=requestId)throw ArtimationRunnerPollingOptions.Error("test_lease_invalid");
        }
        return lease;
    }
    public Task<ArtimationRecipeTestCompletion?> ReadTestSettlementAsync(Guid target,Guid requestId,CancellationToken ct=default)=>
        SendAsync<ArtimationRecipeTestCompletion>(HttpMethod.Post,$"api/artimation/runner/targets/{target:D}/recipe-tests/settlement",TestClaim(target,requestId),true,ct);
    public Task<ArtimationRecipeTestLease> HeartbeatTestAsync(ArtimationRecipeTestLease lease,CancellationToken ct=default)=>
        SendRequiredAsync<ArtimationRecipeTestLease>(HttpMethod.Post,TestPath(lease,"heartbeat"),TestEnvelope(lease),ct);
    public Task<ArtimationRecipeTestAdmission> AdmitTestAsync(ArtimationRecipeTestLease lease,CancellationToken ct=default)=>
        SendRequiredAsync<ArtimationRecipeTestAdmission>(HttpMethod.Post,TestPath(lease,"invocations/next"),TestEnvelope(lease),ct);
    public Task<ArtimationRecipeTestCompletion> CompleteTestAsync(ArtimationRecipeTestLease lease,CancellationToken ct=default)=>
        SendRequiredAsync<ArtimationRecipeTestCompletion>(HttpMethod.Post,TestPath(lease,"complete"),TestEnvelope(lease),ct);
    public Task<ArtimationScheduleDecision> ObserveTestAsync(ArtimationRecipeTestLease lease,ArtimationNativeActionResult result,CancellationToken ct=default)
    {
        if(result.InvocationId==Guid.Empty||result.ExpectedConcurrencyToken==Guid.Empty||result.CapturedOutputs is {Count:>0}||result.DownloadCapture is not null||
            result.Succeeded&&(result.FailureCode is not null||result.FailureMessage is not null))throw ArtimationRunnerPollingOptions.Error("test_observation_invalid");
        var envelope=TestEnvelope(lease);var outputs=ArtimationInvocationRules.CanonicalObject(result.OutputsJson,65536);
        return SendRequiredAsync<ArtimationScheduleDecision>(HttpMethod.Post,TestPath(lease,$"invocations/{result.InvocationId:D}/outcome"),new ArtimationRecipeTestOutcomeRequest(envelope.LeaseToken,envelope.ProtocolVersion,envelope.ApplicationVersion,envelope.BuildSha256,
            result.ExpectedConcurrencyToken,result.Succeeded,outputs,result.Succeeded?null:ArtimationInvocationRules.NormalizeFailureCode(result.FailureCode)),ct);
    }
    private ArtimationRunnerLeaseRequest TestEnvelope(ArtimationRecipeTestLease lease)=>new(lease.LeaseToken,ArtimationProtocol.CurrentVersion,_options.ApplicationVersion,_options.BuildSha256);
    private string TestPath(ArtimationRecipeTestLease lease,string suffix)
    {
        ArtimationRecipeTestLeaseRules.Require(lease,_options,_clock.GetUtcNow().UtcDateTime);
        return $"api/artimation/runner/targets/{lease.TargetOrganizationId:D}/recipe-tests/{lease.TestRunId:D}/attempts/{lease.AttemptId:D}/{suffix}";
    }
}