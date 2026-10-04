using System.Data;
using Arty.Application.Artimation.Orchestration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Arty.Api.Data.Tenant.Artimation;

/// <summary>Workload-only local mutation boundary. Never owns or borrows a caller transaction.</summary>
internal sealed class ArtimationWorkloadMutationFence : IAsyncDisposable
{
    private readonly TenantDbContext _db;
    private readonly Func<CancellationToken, Task>? _requireCommit;
    private readonly IDbContextTransaction? _local;
    private bool _committed;

    private ArtimationWorkloadMutationFence(TenantDbContext db, Func<CancellationToken, Task>? requireCommit,
        IDbContextTransaction? local)
    { _db = db; _requireCommit = requireCommit; _local = local; }

    internal static async Task<ArtimationWorkloadMutationFence> AcquireAsync(TenantDbContext db, Guid targetOrganizationId,
        Func<CancellationToken, Task>? requireCommit, ArtimationConnectionAuthorityLease? source,
        CancellationToken cancellationToken)
    {
        // Existing trusted service paths retain their original transaction behavior.
        if (requireCommit is null) return new(db, null, null);
        if (targetOrganizationId == Guid.Empty || source is not null &&
            (source.IsDisposed || source.IsCommitted || source.State.Descriptor.TargetOrganizationId != targetOrganizationId))
            throw new ArtimationDispatchException("artimation.dispatch.unit_of_work.invalid",
                "The original target source lease is required for this owned mutation.");
        var sourceOwns = source is { OwnsTenantTransaction: true, IsDisposed: false, IsCommitted: false };
        if (db.ChangeTracker.HasChanges() || System.Transactions.Transaction.Current is not null ||
            db.Database.AutoTransactionBehavior == AutoTransactionBehavior.Never ||
            (db.Database.IsRelational() && (sourceOwns ? db.Database.CurrentTransaction is null : db.Database.CurrentTransaction is not null)))
            throw new ArtimationDispatchException("artimation.dispatch.unit_of_work.invalid",
                "A clean independently owned workload mutation scope is required.");
        var local = db.Database.IsRelational() && !sourceOwns
            ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken) : null;
        return new(db, requireCommit, local);
    }

    // Called only after the mutation's SaveChanges completes. No capacity release precedes this boundary.
    internal async Task CommitAsync(Func<CancellationToken, Task> commitSource, CancellationToken cancellationToken)
    {
        if (_committed) throw new InvalidOperationException("The workload mutation has already committed.");
        if (_requireCommit is not null) await _requireCommit(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        if (_local is not null) await _local.CommitAsync(cancellationToken);
        await commitSource(cancellationToken);
        _committed = true;
    }

    public async ValueTask DisposeAsync()
    {
        try { if (_local is not null) await _local.DisposeAsync(); }
        finally
        {
            // Entry requires a clean unit of work. This never clears a rejected caller's pending work.
            // A callback failure after a real commit does not erase durable history or release capacity.
            if (_requireCommit is not null && !_committed) _db.ChangeTracker.Clear();
        }
    }
}
