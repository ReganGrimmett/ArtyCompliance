using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed partial class ArtimationDispatcherTenantService
{
    internal Task<ArtimationDispatchControl> StartForWorkloadAsync(TenantDbContext db, ArtimationInvocationLease lease,
        Func<CancellationToken, Task> requireWorkload, CancellationToken cancellationToken = default) =>
        ControlForWorkloadAsync(db, () => StartCoreAsync(db, lease.JobId, lease.AttemptId,
            lease.RunnerInstanceId, lease.LeaseToken, requireWorkload, cancellationToken));

    internal Task<ArtimationDispatchControl> HeartbeatForWorkloadAsync(TenantDbContext db, ArtimationInvocationLease lease,
        Func<CancellationToken, Task> requireWorkload, CancellationToken cancellationToken = default) =>
        ControlForWorkloadAsync(db, () => HeartbeatCoreAsync(db, lease.JobId, lease.AttemptId,
            lease.RunnerInstanceId, lease.LeaseToken, requireWorkload, cancellationToken));

    private static async Task<ArtimationDispatchControl> ControlForWorkloadAsync(TenantDbContext db,
        Func<Task<ArtimationDispatchControl>> action)
    {
        if (db.ChangeTracker.HasChanges() || db.Database.CurrentTransaction is not null ||
            System.Transactions.Transaction.Current is not null)
            throw new ArtimationDispatchException("artimation.dispatch.unit_of_work.invalid", "A clean owned operation scope is required.");
        try { return await action(); }
        catch
        {
            // Start and heartbeat renew the reservation established by claim; neither acquires a new reservation.
            // A rejected tenant mutation must not release that existing lease. Its independent central renewal
            // may already have committed and remains bounded for supported recovery/expiry.
            db.ChangeTracker.Clear();
            throw;
        }
    }
}