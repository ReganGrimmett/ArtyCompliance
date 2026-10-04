using Arty.Application.Artimation.Workflow;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed partial class ArtimationHumanReviewRuntimeTenantService
{
    internal async Task<ArtimationHumanReviewSuspensionResult> SuspendForWorkloadAsync(TenantDbContext db, Guid target,
        ArtimationInvocationLease lease, ArtimationScheduleDecision decision, Func<CancellationToken, Task> requireWorkload,
        Func<CancellationToken, Task> requireCommit, CancellationToken cancellationToken = default)
    {
        RequireCleanUnitOfWork(db);
        try { return await SuspendCoreAsync(db, target, lease, decision, requireWorkload, requireCommit, cancellationToken); }
        catch { db.ChangeTracker.Clear(); throw; }
    }
}
