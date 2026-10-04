using Arty.Application.Artimation.Workflow;
namespace Arty.Api.Data.Tenant.Artimation;
public sealed partial class ArtimationInvocationJournalTenantService
{
    internal Task<ArtimationInvocationReceipt> StartScheduledForWorkloadAsync(TenantDbContext db, Guid target,
        ArtimationInvocationLease lease, ArtimationScheduledAction scheduledAction, string executionContractFingerprint,
        Func<CancellationToken, Task> requireWorkload, CancellationToken cancellationToken = default) =>
        StartScheduledCoreAsync(db, target, lease, scheduledAction, executionContractFingerprint, requireWorkload, cancellationToken);
    internal Task<ArtimationInvocationReceipt> CompleteForWorkloadAsync(TenantDbContext db, Guid target,
        ArtimationInvocationLease lease, CompleteArtimationInvocation command,
        Func<CancellationToken, Task> requireWorkload, CancellationToken cancellationToken = default) =>
        CompleteCoreAsync(db, target, lease, command, requireWorkload, cancellationToken);
}