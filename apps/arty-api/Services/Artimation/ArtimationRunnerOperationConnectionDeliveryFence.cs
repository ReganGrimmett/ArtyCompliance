using System.Data;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Arty.Api.Services.Artimation;

/// <summary>Read-only delivery fence; created after all private source/credential preparation. No caller transaction ownership.</summary>
internal sealed class ArtimationRunnerOperationConnectionDeliveryFence : IAsyncDisposable
{
    private readonly ArtimationConnectionAuthorityLease _source;
    private readonly IDbContextTransaction? _legacy;
    private ArtimationRunnerOperationConnectionDeliveryFence(ArtimationConnectionAuthorityLease source, IDbContextTransaction? legacy)
    { _source = source; _legacy = legacy; }
    internal static async Task<ArtimationRunnerOperationConnectionDeliveryFence> AcquireAsync(TenantDbContext db,
        ArtimationExecutionBinding binding, Arty.Application.Artimation.Workflow.ArtimationInvocationLease lease,
        IArtimationConnectionExecutionAuthority connections, CancellationToken ct)
    {
        if (db.ChangeTracker.HasChanges() || db.Database.CurrentTransaction is not null || System.Transactions.Transaction.Current is not null)
            throw ArtimationRunnerLeaseOperationAuthority.Denied();
        if (lease is null || lease.JobId == Guid.Empty || lease.AttemptId == Guid.Empty || lease.RunnerInstanceId == Guid.Empty || lease.LeaseToken == Guid.Empty)
            throw ArtimationRunnerLeaseOperationAuthority.Denied();
        var source = await connections.AcquireAsync(db, binding.TargetOrganizationId, binding.ConnectionId,
            binding.ConnectionVersionId, binding.ConnectionFingerprint, ct);
        IDbContextTransaction? legacy = null;
        try
        {
            if (!source.OwnsTenantTransaction && db.Database.IsRelational())
            {
                legacy = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
                _ = await db.ArtimationConnections.FromSqlInterpolated(
                    $"SELECT * FROM artimation_connections WHERE \"Id\" = {binding.ConnectionId} FOR SHARE").AsNoTracking().SingleAsync(ct);
                await connections.RequireAsync(db, binding.TargetOrganizationId, binding.ConnectionId,
                    binding.ConnectionVersionId, binding.ConnectionFingerprint, ct);
            }
            // Source/Connection first, then exact Job and original Attempt. ReadAsync reloads after any lock wait.
            // SHARE (not KEY SHARE) prevents cancellation/recovery/latest-attempt writers across final authority.
            if (db.Database.IsRelational())
            {
                if (db.Database.CurrentTransaction is null) throw ArtimationRunnerLeaseOperationAuthority.Denied();
                var job = await db.ArtimationJobs.FromSqlInterpolated(
                    $"SELECT * FROM artimation_jobs WHERE \"Id\" = {lease.JobId} AND \"TargetOrganizationId\" = {binding.TargetOrganizationId} AND \"ExecutionId\" = {binding.ExecutionId} AND \"ExecutionBindingId\" = {binding.Id} FOR SHARE")
                    .AsNoTracking().SingleOrDefaultAsync(ct);
                if (job is null) throw ArtimationRunnerLeaseOperationAuthority.Denied();
                var attempt = await db.ArtimationJobAttempts.FromSqlInterpolated(
                    $"SELECT * FROM artimation_job_attempts WHERE \"Id\" = {lease.AttemptId} AND \"JobId\" = {lease.JobId} AND \"RunnerInstanceId\" = {lease.RunnerInstanceId} AND \"LeaseToken\" = {lease.LeaseToken} FOR SHARE")
                    .AsNoTracking().SingleOrDefaultAsync(ct);
                if (attempt is null) throw ArtimationRunnerLeaseOperationAuthority.Denied();
            }
            return new(source, legacy);
        }
        catch { try { if (legacy is not null) await legacy.DisposeAsync(); } finally { await source.DisposeAsync(); } throw; }
    }
    public async ValueTask DisposeAsync()
    {
        try { if (_legacy is not null) await _legacy.DisposeAsync(); }
        finally { await _source.DisposeAsync(); }
    }
}
