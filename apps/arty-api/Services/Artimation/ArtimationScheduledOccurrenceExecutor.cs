using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;

namespace Arty.Api.Services.Artimation;

internal interface IArtimationScheduledOccurrenceExecutor
{
    Task<ArtimationScheduledRunAdmissionResult> AdmitAsync(TenantDbContext db,Guid target,ArtimationRunScheduleWorkerCandidate candidate,CancellationToken token);
    Task<ArtimationScheduledOccurrenceAcknowledgment?> AcknowledgeAsync(TenantDbContext db,Guid target,ArtimationRunScheduleWorkerCandidate candidate,CancellationToken token);
}
internal sealed class ArtimationScheduledOccurrenceExecutor(ArtimationRunAdmissionService admission):IArtimationScheduledOccurrenceExecutor
{
    public Task<ArtimationScheduledRunAdmissionResult> AdmitAsync(TenantDbContext db,Guid target,ArtimationRunScheduleWorkerCandidate candidate,CancellationToken token)=>
        admission.AdmitScheduledAsync(db,target,candidate.Command,token);
    public Task<ArtimationScheduledOccurrenceAcknowledgment?> AcknowledgeAsync(TenantDbContext db,Guid target,ArtimationRunScheduleWorkerCandidate candidate,CancellationToken token)=>
        admission.ReadCommittedScheduledOccurrenceAsync(db,target,candidate,token);
}