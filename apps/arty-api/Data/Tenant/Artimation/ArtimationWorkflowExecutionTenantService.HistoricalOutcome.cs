using System.Text.Json;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed partial class ArtimationWorkflowExecutionTenantService
{
    // Metadata-only server proof. Never prepares an action, reads private Script content or resolves credentials.
    internal Task<ArtimationScheduleDecision> PlanObservedFailureAsync(TenantDbContext db, Guid targetOrganizationId,
        ArtimationInvocationLease lease, CancellationToken cancellationToken = default) =>
        PlanCoreAsync(db, targetOrganizationId, lease, cancellationToken, observedFailure: true);
    private static bool SameHistoricalJson(string? left, string? right) => left is not null && right is not null &&
        ArtimationFingerprint.CanonicalizeJson(left) == ArtimationFingerprint.CanonicalizeJson(right);

    private async Task<ArtimationScheduleDecision>
        PlanCoreAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            ArtimationInvocationLease lease,
            CancellationToken cancellationToken, bool observedFailure)
    {
        ArgumentNullException.ThrowIfNull(db);

        var runtime =
            await LoadRuntimeCoreAsync(
                db,
                targetOrganizationId,
                lease,
                cancellationToken, observedFailure);

        var observations =
            await db.ArtimationActionInvocations
                .AsNoTracking()
                .Where(
                    value =>
                        value.JobId ==
                            lease.JobId)
                .OrderBy(
                    value =>
                        value.StartedAtUtc)
                .ThenBy(
                    value =>
                        value.FramePath)
                .Select(
                    value =>
                        new ArtimationScheduleObservation(
                            value.FramePath,
                            value.NodeId,
                            value.ActionType,
                            value.ActionVersion,
                            value.InputFingerprint,
                            value.State,
                            value.OutputsJson,
                            value.OutcomeFingerprint,
                            value.FailureCode,
                            value.FailureMessage,
                            value.StartedAtUtc,
                            value.CompletedAtUtc))
                .ToArrayAsync(
                    cancellationToken);

        var reviewContinuations =
            await ArtimationWorkflowReviewContinuationReader
                .LoadContinuedAsync(
                    db,
                    runtime.Job,
                    cancellationToken);

        try
        {
        return ArtimationWorkflowScheduler
            .PlanNext(
                runtime.Context.Model,
                runtime.Context.Context
                    .InitialVariablesJson,
                observations,
                reviewContinuations,
                runtime.Job.StartedAtUtc!.Value,
                observedFailure && runtime.Attempt.State == ArtimationAttemptStates.Failed
                    ? runtime.Attempt.CompletedAtUtc!.Value : UtcNow);
        }
        catch (ArtimationValidationException) when (observedFailure)
        {
            throw Conflict("artimation.workflow.execution.history.invalid", "Persisted workflow outcome integrity validation failed.");
        }
    }

    private async Task<RuntimeAuthority>
        LoadRuntimeCoreAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            ArtimationInvocationLease lease,
            CancellationToken cancellationToken, bool observedFailure)
    {
        if (
            targetOrganizationId ==
                Guid.Empty ||
            lease.JobId ==
                Guid.Empty ||
            lease.AttemptId ==
                Guid.Empty ||
            lease.RunnerInstanceId ==
                Guid.Empty ||
            lease.LeaseToken ==
                Guid.Empty)
        {
            throw Forbidden(
                "artimation.workflow.execution.lease.required",
                "Current target and runner attempt authority is required.");
        }

        var job =
            await db.ArtimationJobs
                .AsNoTracking()
                .Include(
                    value =>
                        value.ExecutionBinding)
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            lease.JobId &&
                        value.TargetOrganizationId ==
                            targetOrganizationId,
                    cancellationToken);

        if (job is null)
        {
            throw NotFound();
        }

        var attempt =
            await db.ArtimationJobAttempts
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            lease.AttemptId &&
                        value.JobId ==
                            lease.JobId,
                    cancellationToken);

        if (
            attempt is null ||
            attempt.RunnerInstanceId !=
                lease.RunnerInstanceId ||
            attempt.LeaseToken !=
                lease.LeaseToken)
        {
            throw Conflict(
                "artimation.workflow.execution.lease.invalid",
                "The runner attempt does not hold the requested workflow execution lease.");
        }

        var binding =
            job.ExecutionBinding;

        if (
            binding is null ||
            observedFailure && ArtimationExecutionBindingFingerprint.Compute(binding) != binding.BindingFingerprint ||
            binding.TargetOrganizationId !=
                targetOrganizationId ||
            binding.Id !=
                job.ExecutionBindingId ||
            binding.ExecutionId !=
                job.ExecutionId ||
            binding.CorrelationId !=
                job.CorrelationId ||
            binding.AssessmentId !=
                job.AssessmentId ||
            !string.Equals(
                binding.BindingFingerprint,
                job.BindingFingerprint,
                StringComparison.Ordinal) ||
            !string.Equals(
                binding.ExecutablePlanFingerprint,
                job.ExecutablePlanFingerprint,
                StringComparison.Ordinal) ||
            binding.ExecutablePlanSchemaVersion !=
                job.ExecutablePlanSchemaVersion ||
            !string.Equals(
                binding.WorkflowCompatibilityMode,
                job.WorkflowCompatibilityMode,
                StringComparison.Ordinal) ||
            !string.Equals(
                binding.RunnerType,
                job.RunnerType,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "artimation.workflow.execution.binding.invalid",
                "The target job no longer matches its immutable execution binding.");
        }

        var now =
            UtcNow;

        if (
            (job.State != ArtimationJobStates.Running && !(observedFailure && job.State == ArtimationJobStates.Failed &&
                attempt.State == ArtimationAttemptStates.Failed && job.CompletedAtUtc.HasValue &&
                job.CompletedAtUtc == attempt.CompletedAtUtc && !attempt.Retryable)) ||
            job.CancellationRequestedAtUtc
                .HasValue ||
            !job.StartedAtUtc.HasValue ||
            job.StartedAtUtc.Value >
                now ||
            // STEP241D5EE_SCHEDULER_OWNS_EXECUTION_BUDGET
            (attempt.State != ArtimationAttemptStates.Running && !(observedFailure && attempt.State == ArtimationAttemptStates.Failed &&
                job.State == ArtimationJobStates.Failed)) ||
            attempt.AttemptNumber !=
                job.AttemptCount ||
            !attempt.StartedAtUtc.HasValue ||
            (!observedFailure || attempt.State == ArtimationAttemptStates.Running) && attempt.StartedAtUtc.Value
                .AddSeconds(
                    job.TimeoutSeconds) <=
                now ||
            attempt.LeaseExpiresAtUtc <=
                now)
        {
            throw Conflict(
                "artimation.workflow.execution.lease.invalid",
                "The workflow attempt no longer holds active execution authority.");
        }

        var connection =
            await db.ArtimationConnections
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            binding.ConnectionId,
                    cancellationToken);

        var connectionVersion =
            await db.ArtimationConnectionVersions
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            binding.ConnectionVersionId &&
                        value.ArtimationConnectionId ==
                            binding.ConnectionId,
                    cancellationToken);

        if (
            connection is null ||
            connectionVersion is null ||
            connection.TargetOrganizationId !=
                targetOrganizationId ||
            !observedFailure && !string.Equals(
                connection.Status,
                ArtimationConnectionStatuses.Active,
                StringComparison.Ordinal) ||
            !observedFailure && connection.CurrentPublishedVersionNumber !=
                connectionVersion.VersionNumber ||
            !string.Equals(
                connection.ServiceType,
                binding.ServiceType,
                StringComparison.Ordinal) ||
            !string.Equals(
                connectionVersion.CloudEnvironment,
                binding.CloudEnvironment,
                StringComparison.Ordinal) ||
            !string.Equals(
                connectionVersion.Fingerprint,
                binding.ConnectionFingerprint,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "artimation.workflow.execution.connection.invalid",
                "The bound target connection is no longer current and active.");
        }

        if (!observedFailure) await RequireConnectionAuthorityAsync(
            db,
            targetOrganizationId,
            binding.ConnectionId,
            binding.ConnectionVersionId,
            binding.ConnectionFingerprint,
            cancellationToken);

        if (
            !job.ExecutablePlanSchemaVersion
                .HasValue ||
            string.IsNullOrWhiteSpace(
                job.ExecutablePlanJson) ||
            string.IsNullOrWhiteSpace(
                job.ExecutablePlanFingerprint))
        {
            throw Conflict(
                "artimation.workflow.execution.plan.required",
                "A pinned compiled workflow plan is required.");
        }

        ArtimationExecutablePlan plan;

        try
        {
            plan =
                ArtimationWorkflowCompiler
                    .ValidateCompiledPlan(
                        job.ExecutablePlanJson,
                        job.ExecutablePlanFingerprint,
                        binding.RunnerType,
                        binding.ServiceType);
        }
        catch (ArtimationValidationException)
        {
            throw Conflict(
                "artimation.workflow.execution.plan.invalid",
                "Pinned workflow plan integrity validation failed.");
        }

        if (
            !string.Equals(
                plan.CompatibilityMode,
                ArtimationWorkflowCompatibilityModes
                    .TypedGraph,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "artimation.workflow.execution.legacy",
                "Legacy recipes continue through their compatibility runner and are not admitted by the typed scheduler.");
        }

        (
            ArtimationPinnedRuntimeContext Context,
            ArtimationSchedulingLimits Limits,
            ArtimationSchedulingModel Model)
            context;

        try
        {
            context =
                ArtimationRuntimeContextRules
                    .Restore(
                        plan,
                        job.SchedulingContractVersion,
                        job.SchedulingLimitsJson,
                        job.InitialVariablesJson,
                        job.ExecutionContractFingerprint,
                        job.RuntimeContextFingerprint);
        }
        catch (ArtimationValidationException exception)
        {
            throw Conflict(
                "artimation.workflow.execution.runtime_context.invalid",
                exception.Message);
        }

        if (observedFailure)
        {
            try
            {
                if (connectionVersion.VersionNumber < 1 || binding.CloudEnvironment != job.CloudEnvironment ||
                    plan.PlanSchemaVersion != job.ExecutablePlanSchemaVersion ||
                    !SameHistoricalJson(job.ExecutablePlanJson, binding.ExecutablePlanJson) ||
                    job.SchedulingContractVersion != context.Context.SchedulingContractVersion ||
                    job.ExecutionContractFingerprint != context.Context.ExecutionContractFingerprint ||
                    job.RuntimeContextFingerprint != context.Context.RuntimeContextFingerprint ||
                    !SameHistoricalJson(job.SchedulingLimitsJson, context.Context.SchedulingLimitsJson) ||
                    !SameHistoricalJson(job.InitialVariablesJson, context.Context.InitialVariablesJson) ||
                    (attempt.WorkloadBindingId is null || attempt.WorkloadBindingId == Guid.Empty))
                    throw new InvalidOperationException("Historical execution pins are incomplete.");
                if (!ArtimationGovernanceRules.IsSha256(attempt.WorkloadIdentityFingerprint) ||
                    attempt.State == ArtimationAttemptStates.Failed && (attempt.CompletedAtUtc is not DateTime end ||
                        end.Kind != DateTimeKind.Utc || end > now || end < attempt.StartedAtUtc!.Value))
                    throw new InvalidOperationException("Historical attempt proof is incomplete.");
                _ = ArtimationConnectionTenantService.ReadVerifiedDraft(connection, connectionVersion);
                var policy = ArtimationOrchestrationRules.NormalizePolicy(job.RunnerType,
                    job.MaxAttempts, job.RetryBaseDelaySeconds, job.TimeoutSeconds);
                if (policy.MaxAttempts != job.MaxAttempts || policy.RetryBaseDelaySeconds != job.RetryBaseDelaySeconds ||
                    policy.TimeoutSeconds != job.TimeoutSeconds) throw new InvalidOperationException("Historical execution policy is invalid.");
                await ArtimationRunAdmissionService.RequireHistoricalReceiptAsync(db, job, binding, policy, context.Context, cancellationToken);
            }
            catch (Exception exception) when (exception is ArtimationPolicyException or ArtimationValidationException or
                ArtimationRunAdmissionException or ArgumentException or JsonException or InvalidOperationException)
            {
                throw Conflict("artimation.workflow.execution.history.invalid", "The immutable execution admission and runtime proof is invalid.");
            }
        }

        return new RuntimeAuthority(
            job,
            binding,
            attempt,
            connectionVersion,
            plan,
            context);
    }

}
