using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Artimation;

/// <summary>Immutable metadata only. No action admission, private source, credential lookup, tenant mutation or retry.</summary>
internal static class ArtimationRunnerRequestSettlementProof
{
    private static readonly string[] Markers = ["dispatch.workflow_succeeded", "dispatch.workflow_failed",
        "dispatch.cancelled", "dispatch.cancelled.before_start", "recovery.cancelled", "recovery.timeout.retry_queued",
        "recovery.timeout.final", "recovery.lease_lost.retry_queued", "recovery.lease_lost.final", "review.requested"];
    internal static async Task<bool> RequireAsync(TenantDbContext db, ArtimationJob job, ArtimationJobAttempt attempt, CancellationToken ct)
    {
        if (attempt.CompletedAtUtc is null) return false;
        try
        {
            var end = attempt.CompletedAtUtc.Value; var binding = job.ExecutionBinding;
            if (end.Kind != DateTimeKind.Utc || end == default || end > DateTime.UtcNow || attempt.LeaseAcquiredAtUtc.Kind != DateTimeKind.Utc ||
                end < attempt.LeaseAcquiredAtUtc || attempt.LeaseExpiresAtUtc.Kind != DateTimeKind.Utc ||
                attempt.StartedAtUtc is DateTime start && (start.Kind != DateTimeKind.Utc || start < attempt.LeaseAcquiredAtUtc || start > end) ||
                binding is null || ArtimationExecutionBindingFingerprint.Compute(binding) != binding.BindingFingerprint ||
                job.ExecutablePlanSchemaVersion != binding.ExecutablePlanSchemaVersion ||
                ArtimationFingerprint.CanonicalizeJson(job.ExecutablePlanJson!) != ArtimationFingerprint.CanonicalizeJson(binding.ExecutablePlanJson!))
                throw Invalid();
            var version = await db.ArtimationConnectionVersions.AsNoTracking().SingleOrDefaultAsync(v =>
                v.Id == binding.ConnectionVersionId && v.ArtimationConnectionId == binding.ConnectionId, ct) ?? throw Invalid();
            var connection = await db.ArtimationConnections.AsNoTracking().SingleOrDefaultAsync(v =>
                v.Id == binding.ConnectionId && v.TargetOrganizationId == job.TargetOrganizationId, ct) ?? throw Invalid();
            if (version.Fingerprint != binding.ConnectionFingerprint || version.CloudEnvironment != job.CloudEnvironment ||
                connection.ServiceType != binding.ServiceType || version.VersionNumber < 1) throw Invalid();
            _ = ArtimationConnectionTenantService.ReadVerifiedDraft(connection, version);
            var plan = ArtimationWorkflowCompiler.ValidateCompiledPlan(job.ExecutablePlanJson!, job.ExecutablePlanFingerprint!, binding.RunnerType, binding.ServiceType);
            if (plan.PlanSchemaVersion != job.ExecutablePlanSchemaVersion || plan.CompatibilityMode != ArtimationWorkflowCompatibilityModes.TypedGraph ||
                binding.ExecutablePlanFingerprint != job.ExecutablePlanFingerprint || binding.WorkflowCompatibilityMode != plan.CompatibilityMode) throw Invalid();
            var restored = ArtimationRuntimeContextRules.Restore(plan, job.SchedulingContractVersion, job.SchedulingLimitsJson,
                job.InitialVariablesJson, job.ExecutionContractFingerprint, job.RuntimeContextFingerprint);
            var policy = ArtimationOrchestrationRules.NormalizePolicy(job.RunnerType, job.MaxAttempts, job.RetryBaseDelaySeconds, job.TimeoutSeconds);
            await ArtimationRunAdmissionService.RequireHistoricalReceiptAsync(db, job, binding, policy, restored.Context, ct);
            var markers = await db.ArtimationJobTransitions.AsNoTracking().Where(v => v.JobId == job.Id && v.AttemptId == attempt.Id &&
                v.RunnerInstanceId == attempt.RunnerInstanceId && v.OccurredAtUtc == end && Markers.Contains(v.ReasonCode)).Take(2).ToArrayAsync(ct);
            if (markers.Length != 1 || markers[0].UserId.HasValue || markers[0].FromState is not (ArtimationJobStates.Running or ArtimationJobStates.Dispatching) ||
                await db.ArtimationActionInvocations.AsNoTracking().AnyAsync(v => v.JobId == job.Id && v.AttemptId == attempt.Id && v.State == ArtimationInvocationStates.Running, ct))
                throw Invalid();
            var marker = markers[0];
            switch (attempt.State)
            {
                case ArtimationAttemptStates.Succeeded:
                case ArtimationAttemptStates.Failed:
                {
                    var succeeded = attempt.State == ArtimationAttemptStates.Succeeded;
                    if (marker.ReasonCode != (succeeded ? "dispatch.workflow_succeeded" : "dispatch.workflow_failed") ||
                        marker.FromState != ArtimationJobStates.Running || marker.ToState != attempt.State || attempt.Retryable ||
                        attempt.AttemptNumber != job.AttemptCount || job.State != attempt.State || job.CompletedAtUtc != end ||
                        job.CancellationRequestedAtUtc.HasValue || attempt.StartedAtUtc is null || job.StartedAtUtc is null ||
                        succeeded && (attempt.FailureCode is not null || attempt.FailureMessage is not null) ||
                        !succeeded && attempt.FailureCode != "workflow.plan.failed" ||
                        await ArtimationInvocationRecovery.HasUnsettledAsync(db, job.Id, ct)) throw Invalid();
                    var observations = await db.ArtimationActionInvocations.AsNoTracking().Where(v => v.JobId == job.Id)
                        .OrderBy(v => v.StartedAtUtc).ThenBy(v => v.FramePath).Select(v => new ArtimationScheduleObservation(v.FramePath,
                            v.NodeId, v.ActionType, v.ActionVersion, v.InputFingerprint, v.State, v.OutputsJson, v.OutcomeFingerprint,
                            v.FailureCode, v.FailureMessage, v.StartedAtUtc, v.CompletedAtUtc)).ToArrayAsync(ct);
                    var continued = await ArtimationWorkflowReviewContinuationReader.LoadContinuedAsync(db, job, ct);
                    var decision = ArtimationWorkflowScheduler.PlanNext(restored.Model, restored.Context.InitialVariablesJson,
                        observations, continued, job.StartedAtUtc.Value, end);
                    if (decision.State != (succeeded ? ArtimationScheduleStates.Succeeded : ArtimationScheduleStates.Failed) ||
                        decision.ActiveInvocationCount != 0 || decision.Actions.Count != 0 || decision.Reviews.Count != 0 ||
                        decision.ExecutionContractFingerprint != job.ExecutionContractFingerprint) throw Invalid();
                    break;
                }
                case ArtimationAttemptStates.Cancelled:
                    if (marker.ReasonCode is not ("dispatch.cancelled" or "dispatch.cancelled.before_start" or "recovery.cancelled") ||
                        marker.ToState != ArtimationJobStates.Cancelled || attempt.Retryable || job.State != ArtimationJobStates.Cancelled ||
                        job.CompletedAtUtc != end || job.CancellationRequestedAtUtc is not DateTime cancelled || cancelled > end) throw Invalid();
                    break;
                case ArtimationAttemptStates.TimedOut:
                case ArtimationAttemptStates.LeaseLost:
                {
                    var timeout = attempt.State == ArtimationAttemptStates.TimedOut;
                    var expected = "recovery." + (timeout ? "timeout" : "lease_lost") + (attempt.Retryable ? ".retry_queued" : ".final");
                    if (marker.ReasonCode != expected || job.CancellationRequestedAtUtc is DateTime priorCancellation && priorCancellation <= end ||
                        timeout && (attempt.StartedAtUtc is not DateTime started || started.AddSeconds(job.TimeoutSeconds) > end) ||
                        !timeout && attempt.LeaseExpiresAtUtc > end ||
                        marker.ToState != (attempt.Retryable ? ArtimationJobStates.Queued : timeout && attempt.FailureCode != "runner.session_lost"
                            ? ArtimationJobStates.TimedOut : ArtimationJobStates.Failed)) throw Invalid();
                    var browser = job.RunnerType == ArtimationRunnerTypes.Web &&
                        await ArtimationInvocationRecovery.HasCommittedSessionStateAsync(db, job.Id, attempt.Id, ct);
                    if (attempt.FailureCode != (browser ? "runner.session_lost" : timeout ? "execution.timeout" : "runner.lease_lost") ||
                        browser && attempt.Retryable) throw Invalid();
                    break;
                }
                case ArtimationAttemptStates.ReviewPending:
                {
                    if (marker.ReasonCode != "review.requested" || marker.ToState != ArtimationJobStates.ReviewPending ||
                        marker.FromState != ArtimationJobStates.Running || attempt.Retryable || attempt.FailureCode is not null ||
                        attempt.FailureMessage is not null || attempt.StartedAtUtc is null) throw Invalid();
                    var reviews = await db.ArtimationHumanReviewRequests.AsNoTracking().Where(v => v.JobId == job.Id &&
                        v.AttemptId == attempt.Id && v.TargetOrganizationId == job.TargetOrganizationId && v.RequestedAtUtc == end).Take(2).ToArrayAsync(ct);
                    if (reviews.Length != 1) throw Invalid();
                    ArtimationHumanReviewRecords.Validate(reviews[0]);
                    if (reviews[0].ExecutionId != job.ExecutionId || reviews[0].AssessmentId != job.AssessmentId ||
                        reviews[0].ExecutablePlanFingerprint != job.ExecutablePlanFingerprint ||
                        reviews[0].RuntimeContextFingerprint != job.RuntimeContextFingerprint) throw Invalid();
                    break;
                }
                default: throw Invalid();
            }
            return true;
        }
        catch (Exception exception) when (exception is ArtimationValidationException or ArtimationPolicyException or
            ArtimationRunAdmissionException or ArgumentException or JsonException or InvalidOperationException or ArtimationJobTenantException)
        { throw Invalid(); }
    }
    internal static ArtimationDispatchException Invalid() => new(409, "artimation.runner.settlement.proof_required",
        "The original request does not have an exact durable server settlement proof.");
}