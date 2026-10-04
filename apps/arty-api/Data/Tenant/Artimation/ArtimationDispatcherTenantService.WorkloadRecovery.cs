using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed partial class ArtimationDispatcherTenantService
{
    internal async Task<ArtimationRunnerRecoveryControl> RecoverExpiredForWorkloadAsync(TenantDbContext db, Guid target,
        ArtimationRunnerWorkloadClaimPin workload, Func<ArtimationJob, ArtimationJobAttempt, CancellationToken, Task> requireCurrent,
        CancellationToken ct = default)
    {
        if (db.ChangeTracker.HasChanges() || db.Database.CurrentTransaction is not null || System.Transactions.Transaction.Current is not null ||
            db.Database.AutoTransactionBehavior == AutoTransactionBehavior.Never)
            throw new ArtimationDispatchException("artimation.dispatch.unit_of_work.invalid", "A clean independently owned recovery scope is required.");
        if (target == Guid.Empty) throw ArtimationRunnerLeaseOperationAuthority.Denied();
        await using var bindingFence = await workload.AcquireAsync(ct);
        await workload.RequireCurrentAsync(workload.Registration, ct);
        var now = DateTime.UtcNow;
        var candidates = await db.ArtimationJobAttempts.AsNoTracking().Where(attempt =>
            attempt.Job.TargetOrganizationId == target && attempt.RunnerInstanceId == workload.Registration.RunnerInstanceId &&
            attempt.WorkloadBindingId == workload.BindingId && attempt.WorkloadIdentityFingerprint == workload.IdentityFingerprint &&
            attempt.AttemptNumber == attempt.Job.AttemptCount &&
            (attempt.Job.State == ArtimationJobStates.Dispatching || attempt.Job.State == ArtimationJobStates.Running) &&
            (attempt.State == ArtimationAttemptStates.Dispatching || attempt.State == ArtimationAttemptStates.Running) &&
            (attempt.LeaseExpiresAtUtc <= now || attempt.StartedAtUtc != null && attempt.StartedAtUtc.Value.AddSeconds(attempt.Job.TimeoutSeconds) <= now))
            .OrderBy(attempt => attempt.LeaseExpiresAtUtc).ThenBy(attempt => attempt.Id)
            .Select(attempt => new { attempt.Id, attempt.JobId, AttemptToken = attempt.ConcurrencyToken, JobToken = attempt.Job.ConcurrencyToken })
            .Take(20).ToArrayAsync(ct);
        var recovered = 0;
        foreach (var selected in candidates)
        {
            ArtimationJobAttempt? settled = null;
            // No source/Actor lock enters cleanup. The local target transaction is independent,
            // and its mandatory callback rereads exact current workload authority after Save.
            await using (var mutation = await ArtimationWorkloadMutationFence.AcquireAsync(db, target, async token =>
            {
                var current = await db.ArtimationJobAttempts.Include(value => value.Job).ThenInclude(value => value.ExecutionBinding)
                    .SingleAsync(value => value.Id == selected.Id, token);
                await requireCurrent(current.Job, current, token);
            }, source: null, ct))
            {
                var job = db.Database.IsRelational()
                    ? await db.ArtimationJobs.FromSqlInterpolated($"SELECT * FROM artimation_jobs WHERE \"Id\"={selected.JobId} AND \"TargetOrganizationId\"={target} FOR UPDATE SKIP LOCKED")
                        .Include(value => value.ExecutionBinding).SingleOrDefaultAsync(ct)
                    : await db.ArtimationJobs.Include(value => value.ExecutionBinding).SingleOrDefaultAsync(value => value.Id == selected.JobId && value.TargetOrganizationId == target, ct);
                if (job is null) continue;
                var attempt = db.Database.IsRelational()
                    ? await db.ArtimationJobAttempts.FromSqlInterpolated($"SELECT * FROM artimation_job_attempts WHERE \"Id\"={selected.Id} AND \"JobId\"={job.Id} FOR UPDATE SKIP LOCKED").SingleOrDefaultAsync(ct)
                    : await db.ArtimationJobAttempts.SingleOrDefaultAsync(value => value.Id == selected.Id && value.JobId == job.Id, ct);
                if (attempt is null || job.ConcurrencyToken != selected.JobToken || attempt.ConcurrencyToken != selected.AttemptToken ||
                    attempt.AttemptNumber != job.AttemptCount || job.State is not (ArtimationJobStates.Dispatching or ArtimationJobStates.Running) ||
                    attempt.State is not (ArtimationAttemptStates.Dispatching or ArtimationAttemptStates.Running)) continue;
                attempt.Job = job;
                now = DateTime.UtcNow;
                if (attempt.LeaseExpiresAtUtc > now && (attempt.StartedAtUtc is not DateTime start || start.AddSeconds(job.TimeoutSeconds) > now)) continue;
                await requireCurrent(job, attempt, ct);
                if (!await StageExpiredAttemptAsync(db, attempt, now, ct)) continue;
                await SaveDispatchAsync(db, ct);
                await mutation.CommitAsync(static _ => Task.CompletedTask, ct);
                settled = attempt;
            }
            db.ChangeTracker.Clear();
            if (settled is not null)
            {
                recovered++;
                await ReleaseCapacityBestEffortAsync(settled, target, settled.JobId, "recovery.capacity_released", ct);
            }
        }
        return new(candidates.Length, recovered);
    }
}