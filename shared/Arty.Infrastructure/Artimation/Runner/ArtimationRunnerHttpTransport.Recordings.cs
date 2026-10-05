using Arty.Application.Artimation.Recording;
using Arty.Application.Artimation.Orchestration;
namespace Arty.Infrastructure.Artimation.Runner;
public sealed partial class ArtimationRunnerHttpTransport:IArtimationLiveRecordingTransport
{
    public Task<ArtimationLiveRecordingLease?> ClaimRecordingAsync(Guid target,Guid requestId,CancellationToken ct)
    {
        RequireRecoveryTarget(target);if(requestId==Guid.Empty)throw ArtimationRunnerPollingOptions.Error("recording_selector_invalid");
        return SendAsync<ArtimationLiveRecordingLease>(HttpMethod.Post,$"api/artimation/runner/targets/{target:D}/recordings/claim",
            new ArtimationLiveRecordingClaimRequest(requestId,ArtimationProtocol.CurrentVersion,_options.ApplicationVersion,_options.BuildSha256,
                _options.TargetMachineId??_options.RunnerInstanceId),true,ct);
    }
    public Task<ArtimationLiveRecordingLease> CurrentRecordingAsync(ArtimationLiveRecordingLease lease,CancellationToken ct)=>
        SendRequiredAsync<ArtimationLiveRecordingLease>(HttpMethod.Post,RecordingPath(lease,"current"),RecordingEnvelope(lease),ct);
    public Task<ArtimationLiveRecordingDelivery> NextRecordingAsync(ArtimationLiveRecordingLease lease,CancellationToken ct)=>
        SendRequiredAsync<ArtimationLiveRecordingDelivery>(HttpMethod.Post,RecordingPath(lease,"next"),RecordingEnvelope(lease),ct);
    public Task<ArtimationLiveRecordingCommandState> ObserveRecordingAsync(ArtimationLiveRecordingLease lease,Guid commandId,bool succeeded,string? frame,CancellationToken ct)=>
        SendRequiredAsync<ArtimationLiveRecordingCommandState>(HttpMethod.Post,RecordingPath(lease,$"commands/{commandId:D}/outcome"),
            new ArtimationLiveRecordingObservation(RecordingEnvelope(lease),succeeded,frame),ct);
    private ArtimationLiveRecordingEnvelope RecordingEnvelope(ArtimationLiveRecordingLease lease)=>new(lease.LeaseToken,ArtimationProtocol.CurrentVersion,_options.ApplicationVersion,_options.BuildSha256);
    private string RecordingPath(ArtimationLiveRecordingLease lease,string suffix)
    {
        ArtimationLiveRecordingRules.RequireLease(lease,lease.Context.TargetOrganizationId,_options.RunnerInstanceId,_options.TargetMachineId??_options.RunnerInstanceId,_clock.GetUtcNow().UtcDateTime);
        RequireRecoveryTarget(lease.Context.TargetOrganizationId);
        return $"api/artimation/runner/targets/{lease.Context.TargetOrganizationId:D}/recordings/{lease.Context.SessionId:D}/{suffix}";
    }
}