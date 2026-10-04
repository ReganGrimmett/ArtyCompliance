using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed partial class ArtimationDispatcherTenantService
{
    private async Task<ArtimationJobState?> TryCompleteFailedPlanAsync(TenantDbContext db, ArtimationInvocationLease lease,
        ArtimationJob originalJob, ArtimationJobAttempt originalAttempt, ArtimationWorkflowExecutionTenantService workflow,
        Func<CancellationToken, Task> requireWorkload, Func<CancellationToken, Task>? requireTerminalFailureWorkload, CancellationToken ct)
    {
        if (originalJob.State is not (ArtimationJobStates.Running or ArtimationJobStates.Failed)) return null;
        if (originalJob.State == ArtimationJobStates.Failed)
            await RequireFailedWorkflowMarkerAsync(db, originalJob, originalAttempt, lease, ct);
        var preliminary = await workflow.PlanObservedFailureAsync(db, originalJob.TargetOrganizationId, lease, ct);
        if (preliminary.State != ArtimationScheduleStates.Failed)
        {
            if (originalJob.State == ArtimationJobStates.Failed) throw FailedWorkflowProof();
            return null;
        }
        await RequireDrainedFailureAsync(db, originalJob, preliminary, ct);
        var newWrite = false; var terminalReplayProven = false;
        async Task Guard(CancellationToken token)
        {
            await (terminalReplayProven ? requireTerminalFailureWorkload ?? requireWorkload : requireWorkload)(token);
            EnsureLeaseAlive(originalAttempt, DateTime.UtcNow);
            if (newWrite && (originalAttempt.StartedAtUtc is not DateTime started ||
                started.AddSeconds(originalJob.TimeoutSeconds) <= DateTime.UtcNow))
                throw new ArtimationDispatchException("artimation.dispatch.workflow.expired", "The original workflow execution budget has expired.");
        }
        await using var mutation = await ArtimationWorkloadMutationFence.AcquireAsync(db,
            originalJob.TargetOrganizationId, Guard, source: null, ct);
        // Entry is clean and this local transaction is ours. Before-wait tracked rows never authorize settlement.
        db.ChangeTracker.Clear();
        var job = db.Database.IsRelational()
            ? await db.ArtimationJobs.FromSqlInterpolated($"SELECT * FROM artimation_jobs WHERE \"Id\"={lease.JobId} AND \"TargetOrganizationId\"={originalJob.TargetOrganizationId} FOR UPDATE")
                .Include(v => v.ExecutionBinding).SingleOrDefaultAsync(ct)
            : await db.ArtimationJobs.Include(v => v.ExecutionBinding).SingleOrDefaultAsync(v => v.Id == lease.JobId && v.TargetOrganizationId == originalJob.TargetOrganizationId, ct);
        var attempt = db.Database.IsRelational()
            ? await db.ArtimationJobAttempts.FromSqlInterpolated($"SELECT * FROM artimation_job_attempts WHERE \"Id\"={lease.AttemptId} AND \"JobId\"={lease.JobId} FOR UPDATE").SingleOrDefaultAsync(ct)
            : await db.ArtimationJobAttempts.SingleOrDefaultAsync(v => v.Id == lease.AttemptId && v.JobId == lease.JobId, ct);
        if (job is null || attempt is null || attempt.RunnerInstanceId != lease.RunnerInstanceId || attempt.LeaseToken != lease.LeaseToken ||
            attempt.WorkloadBindingId != originalAttempt.WorkloadBindingId || attempt.WorkloadIdentityFingerprint != originalAttempt.WorkloadIdentityFingerprint ||
            attempt.AttemptNumber != job.AttemptCount || job.CancellationRequestedAtUtc.HasValue) throw FailedWorkflowProof();
        attempt.Job = job; originalJob = job; originalAttempt = attempt;
        if (job.State != ArtimationJobStates.Failed) await Guard(ct);
        var decision = await workflow.PlanObservedFailureAsync(db, job.TargetOrganizationId, lease, ct);
        await RequireDrainedFailureAsync(db, job, decision, ct);
        if (job.State == ArtimationJobStates.Failed && attempt.State == ArtimationAttemptStates.Failed)
        {
            await RequireFailedWorkflowMarkerAsync(db, job, attempt, lease, ct);
            terminalReplayProven = true;
            await Guard(ct);
            await mutation.CommitAsync(static _ => Task.CompletedTask, ct);
            await ReleaseCapacityBestEffortAsync(attempt, job.TargetOrganizationId, job.Id,
                "dispatch.attempt_terminal.capacity_released", ct);
            return ArtimationJobTenantService.State(job);
        }
        if (job.State != ArtimationJobStates.Running || attempt.State != ArtimationAttemptStates.Running ||
            attempt.CompletedAtUtc.HasValue) throw FailedWorkflowProof();
        newWrite = true;
        await Guard(ct);
        return await CompleteOutcomeAsync(db, job, attempt, lease.RunnerInstanceId,
            new ArtimationAttemptCompletion(false, false, "workflow.plan.failed", "The approved workflow has a durable terminal failure."),
            new DateTime(DateTime.UtcNow.Ticks / 10 * 10, DateTimeKind.Utc),
            token => mutation.CommitAsync(static _ => Task.CompletedTask, token), ct,
            beforeSaveAuthority: Guard, failedReason: "dispatch.workflow_failed");
    }

    private static async Task RequireDrainedFailureAsync(TenantDbContext db, ArtimationJob job,
        ArtimationScheduleDecision decision, CancellationToken ct)
    {
        if (decision.State != ArtimationScheduleStates.Failed || decision.ActiveInvocationCount != 0 ||
            decision.Actions.Count != 0 || decision.Reviews.Count != 0 ||
            decision.ExecutionContractFingerprint != job.ExecutionContractFingerprint ||
            await ArtimationInvocationRecovery.HasUnsettledAsync(db, job.Id, ct) ||
            await db.ArtimationHumanReviewRequests.AsNoTracking().AnyAsync(v => v.JobId == job.Id &&
                v.TargetOrganizationId == job.TargetOrganizationId && !db.ArtimationHumanReviewDecisions.Any(d =>
                    d.RequestId == v.Id && d.JobId == job.Id && d.TargetOrganizationId == job.TargetOrganizationId), ct))
            throw FailedWorkflowProof();
    }

    private static async Task RequireFailedWorkflowMarkerAsync(TenantDbContext db, ArtimationJob job,
        ArtimationJobAttempt attempt, ArtimationInvocationLease lease, CancellationToken ct)
    {
        if (job.State != ArtimationJobStates.Failed || attempt.State != ArtimationAttemptStates.Failed ||
            job.CompletedAtUtc is not DateTime completed || attempt.CompletedAtUtc != completed || attempt.Retryable ||
            !await db.ArtimationJobTransitions.AsNoTracking().AnyAsync(v => v.JobId == job.Id && v.AttemptId == attempt.Id &&
                v.RunnerInstanceId == lease.RunnerInstanceId && v.FromState == ArtimationJobStates.Running &&
                v.ToState == ArtimationJobStates.Failed && v.OccurredAtUtc == completed &&
                v.ReasonCode == "dispatch.workflow_failed", ct)) throw FailedWorkflowProof();
    }
    private static ArtimationDispatchException FailedWorkflowProof() => new(409,
        "artimation.dispatch.workflow.failure_proof_required", "An exact durable server workflow failure proof is required.");
}
