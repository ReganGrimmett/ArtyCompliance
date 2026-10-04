using System.Data;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation.Orchestration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Arty.Api.Data.Tenant.Artimation;

internal sealed record ArtimationRunnerRequestDispatchResult(ArtimationDispatchLease? Lease, bool WasReplay);

public sealed partial class ArtimationDispatcherTenantService
{
    internal async Task<ArtimationRunnerRequestDispatchResult> ClaimNextForRequestAsync(TenantDbContext db,
        ArtimationRunnerWorkloadClaimRequestPin request,
        Func<ArtimationJob, ArtimationJobAttempt, ArtimationRunnerDescriptor, bool, CancellationToken, Task> requireAdmission,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db); ArgumentNullException.ThrowIfNull(request); ArgumentNullException.ThrowIfNull(requireAdmission);
        if (db.ChangeTracker.HasChanges() || db.Database.CurrentTransaction is not null || System.Transactions.Transaction.Current is not null)
            throw new ArtimationDispatchException("artimation.dispatch.unit_of_work.invalid", "A clean owned claim scope is required.");
        await using var bindingFence = await request.Workload.AcquireAsync(cancellationToken);
        await request.Workload.RequireCurrentAsync(request.Workload.Registration, cancellationToken);
        var replay = await ReadClaimRequestReplayAsync(db, request, requireAdmission, cancellationToken);
        if (replay is not null) return new(replay, true);
        var lease = await ClaimNextCoreAsync(db, request.TargetOrganizationId, request.Workload.Registration.RunnerInstanceId,
            request.Workload, request, requireAdmission, cancellationToken);
        if (lease is not null) return new(lease, false);
        // The losing owned source/job transaction has been disposed before this one bounded fresh receipt read.
        db.ChangeTracker.Clear();
        replay = await ReadClaimRequestReplayAsync(db, request, requireAdmission, cancellationToken);
        return new(replay, replay is not null);
    }

    private async Task<ArtimationDispatchLease?> ReadClaimRequestReplayAsync(TenantDbContext db,
        ArtimationRunnerWorkloadClaimRequestPin request,
        Func<ArtimationJob, ArtimationJobAttempt, ArtimationRunnerDescriptor, bool, CancellationToken, Task> requireAdmission,
        CancellationToken cancellationToken)
    {
        var attempt = await db.ArtimationJobAttempts.AsNoTracking().SingleOrDefaultAsync(value =>
            value.WorkloadBindingId == request.Workload.BindingId && value.WorkloadClaimRequestId == request.Request.RequestId,
            cancellationToken);
        if (attempt is null)
        {
            // Re-enrollment never reinterprets a committed selector for this same runner.
            // The original-binding unique namespace remains separate for independent runners.
            if (await db.ArtimationJobAttempts.AsNoTracking().AnyAsync(value =>
                value.WorkloadClaimRequestId == request.Request.RequestId &&
                value.RunnerInstanceId == request.Workload.Registration.RunnerInstanceId &&
                value.WorkloadBindingId != null && value.WorkloadBindingId != request.Workload.BindingId,
                cancellationToken)) throw ClaimRequestSettled();
            return null;
        }
        var job = await db.ArtimationJobs.AsNoTracking().Include(value => value.ExecutionBinding)
            .SingleOrDefaultAsync(value => value.Id == attempt.JobId && value.TargetOrganizationId == request.TargetOrganizationId,
                cancellationToken) ?? throw ClaimRequestSettled();
        ArtimationRunnerClaimRequestFingerprint.RequireReceipt(attempt, job.TargetOrganizationId,
            request.Workload.BindingId, request.Workload.IdentityFingerprint, request.Request);
        var now = DateTime.UtcNow;
        if (attempt.AttemptNumber != job.AttemptCount || attempt.LeaseExpiresAtUtc <= now ||
            job.CancellationRequestedAtUtc.HasValue || attempt.CompletedAtUtc.HasValue ||
            job.State is not (ArtimationJobStates.Dispatching or ArtimationJobStates.Running) ||
            attempt.State is not (ArtimationAttemptStates.Dispatching or ArtimationAttemptStates.Running) ||
            job.State != attempt.State || attempt.StartedAtUtc is DateTime started && started.AddSeconds(job.TimeoutSeconds) <= now)
            throw ClaimRequestSettled();
        var binding = job.ExecutionBinding;
        var eligible = await _runnerRegistry.GetEligibleAsync(request.Workload.Registration.RunnerInstanceId,
            binding.ActorOrganizationId, job.TargetOrganizationId, binding.AccessPath, binding.RunnerType, binding.CloudEnvironment,
            now, cancellationToken) ?? throw ArtimationRunnerLeaseOperationAuthority.Denied();
        await requireAdmission(job, attempt, eligible, true, cancellationToken);
        return Lease(job, binding, attempt, eligible);
    }

    private static ArtimationDispatchException ClaimRequestSettled() => new(409,
        "artimation.dispatch.claim_request.settled", "This original request already identifies a settled or unavailable lease.");

    private async Task<ClaimRequestJobFence?> AcquireClaimRequestJobFenceAsync(TenantDbContext db,
        Guid jobId, Guid target, ArtimationExecutionBinding binding, bool sourceOwnsTransaction, CancellationToken cancellationToken)
    {
        IDbContextTransaction? legacy = null;
        try
        {
            if (db.Database.IsRelational())
            {
                if (!sourceOwnsTransaction)
                {
                    if (db.Database.CurrentTransaction is not null)
                        throw new ArtimationDispatchException("artimation.dispatch.transaction_conflict", "An owned claim transaction is required.");
                    legacy = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
                }
                var locked = await db.ArtimationJobs.FromSqlInterpolated(
                    $"SELECT * FROM artimation_jobs WHERE \"Id\" = {jobId} AND \"TargetOrganizationId\" = {target} FOR UPDATE SKIP LOCKED")
                    .AsNoTracking().SingleOrDefaultAsync(cancellationToken);
                if (locked is null)
                {
                    if (legacy is not null) await legacy.DisposeAsync();
                    return null;
                }
                if (!sourceOwnsTransaction)
                {
                    _ = await db.ArtimationConnections.FromSqlInterpolated(
                        $"SELECT * FROM artimation_connections WHERE \"Id\" = {binding.ConnectionId} AND \"TargetOrganizationId\" = {target} FOR SHARE")
                        .AsNoTracking().SingleOrDefaultAsync(cancellationToken) ?? throw new ArtimationDispatchException(409,
                            "artimation.dispatch.connection.source_denied", "Current Connection authority is required.");
                    await _connectionAuthority.RequireAsync(db, target, binding.ConnectionId, binding.ConnectionVersionId,
                        binding.ConnectionFingerprint, cancellationToken);
                }
            }
            return new(db, legacy);
        }
        catch
        {
            if (legacy is not null) await legacy.DisposeAsync();
            throw;
        }
    }

    private sealed class ClaimRequestJobFence(TenantDbContext db, IDbContextTransaction? legacy) : IAsyncDisposable
    {
        internal bool IsCommitted { get; private set; }
        internal async Task CommitAsync(CancellationToken cancellationToken)
        {
            if (legacy is not null) await legacy.CommitAsync(cancellationToken);
            IsCommitted = true;
        }
        public async ValueTask DisposeAsync()
        {
            if (!IsCommitted) db.ChangeTracker.Clear();
            if (legacy is not null) await legacy.DisposeAsync();
        }
    }
}