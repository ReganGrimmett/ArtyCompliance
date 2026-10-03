using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed class ArtimationWorkflowRuntimeTenantService
{
    public async Task<IReadOnlyList<ArtimationJobNodeStateView>>
        ListAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid jobId,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);

        var exists =
            await db.ArtimationJobs
                .AsNoTracking()
                .AnyAsync(
                    value =>
                        value.Id == jobId &&
                        value.TargetOrganizationId ==
                            targetOrganizationId,
                    cancellationToken);

        if (!exists)
        {
            throw NotFound();
        }

        return await db.ArtimationJobNodeStates
            .AsNoTracking()
            .Where(
                value =>
                    value.JobId == jobId)
            .OrderBy(
                value =>
                    value.NodeId)
            .Select(
                value =>
                    State(value))
            .ToArrayAsync(
                cancellationToken);
    }

    public async Task<ArtimationJobNodeStateView>
        TransitionAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            TransitionArtimationJobNodeCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(command);

        if (
            command.JobId == Guid.Empty ||
            string.IsNullOrWhiteSpace(
                command.NodeId))
        {
            throw BadRequest(
                "artimation.workflow.node.identity.invalid",
                "Workflow node identity is required.");
        }

        if (!command.AttemptId.HasValue ||
            command.AttemptId.Value == Guid.Empty ||
            command.RunnerInstanceId == Guid.Empty ||
            command.LeaseToken == Guid.Empty)
        {
            throw new ArtimationJobTenantException(
                StatusCodes.Status403Forbidden,
                "artimation.workflow.node.lease.required",
                "Current runner and attempt lease authority is required.");
        }

        var node =
            await db.ArtimationJobNodeStates
                .Include(
                    value =>
                        value.Job)
                    .ThenInclude(
                        value =>
                            value.ExecutionBinding)
                .SingleOrDefaultAsync(
                    value =>
                        value.JobId ==
                            command.JobId &&
                        value.Job.TargetOrganizationId == targetOrganizationId &&
                        value.NodeId ==
                            command.NodeId,
                    cancellationToken);

        if (
            node is null ||
            node.Job.TargetOrganizationId !=
                targetOrganizationId)
        {
            throw NotFound();
        }

        var leaseAttempt = await db.ArtimationJobAttempts
            .SingleOrDefaultAsync(
                value => value.Id == command.AttemptId.Value &&
                    value.JobId == command.JobId &&
                    value.RunnerInstanceId == command.RunnerInstanceId &&
                    value.LeaseToken == command.LeaseToken,
                cancellationToken);

        var binding = node.Job.ExecutionBinding;
        if (leaseAttempt is null || binding is null ||
            binding.TargetOrganizationId != targetOrganizationId ||
            binding.Id != node.Job.ExecutionBindingId ||
            binding.ExecutionId != node.Job.ExecutionId ||
            !string.Equals(binding.BindingFingerprint, node.Job.BindingFingerprint, StringComparison.Ordinal) ||
            !string.Equals(binding.ExecutablePlanFingerprint, node.Job.ExecutablePlanFingerprint, StringComparison.Ordinal) ||
            !string.Equals(binding.RunnerType, node.Job.RunnerType, StringComparison.Ordinal) ||
            node.Job.CancellationRequestedAtUtc.HasValue ||
            node.Job.State != ArtimationJobStates.Running ||
            leaseAttempt.State != ArtimationAttemptStates.Running ||
            leaseAttempt.AttemptNumber != node.Job.AttemptCount ||
            leaseAttempt.LeaseExpiresAtUtc <= DateTime.UtcNow)
        {
            throw new ArtimationJobTenantException(
                StatusCodes.Status409Conflict,
                "artimation.workflow.node.lease.invalid",
                "The workflow attempt no longer holds active execution authority.");
        }

        if (
            node.ConcurrencyToken !=
                command.ExpectedConcurrencyToken)
        {
            throw new ArtimationJobTenantException(
                StatusCodes.Status409Conflict,
                "artimation.workflow.node.concurrency",
                "Workflow node changed before the requested transition was applied.");
        }

        try
        {
            ArtimationWorkflowRuntimeRules
                .ValidateTransition(
                    node.State,
                    command.ToState);
        }
        catch (
            ArtimationValidationException exception)
        {
            throw BadRequest(
                exception.Code,
                exception.Message);
        }

        if (
            command.RetryIncrement < 0 ||
            command.RetryIncrement > 1 ||
            command.IterationIncrement < 0 ||
            command.IterationIncrement > 1)
        {
            throw BadRequest(
                "artimation.workflow.node.counter.increment.invalid",
                "Workflow retry and iteration increments must be zero or one.");
        }

        var plan =
            ResolvePlan(
                node.Job);

        var compiledNode =
            plan.Nodes.Single(
                value =>
                    string.Equals(
                        value.Id,
                        node.NodeId,
                        StringComparison.Ordinal));

        ValidateReentry(
            plan,
            compiledNode,
            node.State,
            command);

        var nextRetryCount =
            checked(
                node.RetryCount +
                command.RetryIncrement);

        if (
            nextRetryCount >
                ArtimationWorkflowLimits.MaxRetryAttempts)
        {
            throw BadRequest(
                "artimation.workflow.node.retry.limit",
                "Workflow node retry count exceeded the configured global limit.");
        }

        var nextIterationCount =
            checked(
                node.IterationCount +
                command.IterationIncrement);

        if (
            nextIterationCount >
                ArtimationWorkflowLimits.MaxRepeatIterations)
        {
            throw BadRequest(
                "artimation.workflow.node.iteration.limit",
                "Workflow node iteration count exceeded the configured global limit.");
        }

        if (
            command.AttemptId.HasValue)
        {
            var validAttempt =
                await db.ArtimationJobAttempts
                    .AsNoTracking()
                    .AnyAsync(
                        value =>
                            value.Id ==
                                command.AttemptId.Value &&
                            value.JobId ==
                                command.JobId,
                        cancellationToken);

            if (!validAttempt)
            {
                throw BadRequest(
                    "artimation.workflow.node.attempt.invalid",
                    "Workflow node attempt does not belong to the target job.");
            }
        }

        if (
            !string.IsNullOrWhiteSpace(
                command.SelectedSuccessorId) &&
            !compiledNode.Successors.Contains(
                command.SelectedSuccessorId,
                StringComparer.Ordinal))
        {
            throw BadRequest(
                "artimation.workflow.node.successor.invalid",
                $"Node '{node.NodeId}' cannot select successor '{command.SelectedSuccessorId}'.");
        }

        string checkpointJson;

        try
        {
            checkpointJson =
                ArtimationWorkflowRuntimeRules
                    .NormalizeCheckpointJson(
                        command.CheckpointJson);
        }
        catch (
            ArtimationValidationException exception)
        {
            throw BadRequest(
                exception.Code,
                exception.Message);
        }

        var now =
            DateTime.UtcNow;

        if (
            string.Equals(
                command.ToState,
                ArtimationWorkflowNodeStates.Running,
                StringComparison.Ordinal) &&
            !string.Equals(
                node.State,
                ArtimationWorkflowNodeStates.Running,
                StringComparison.Ordinal))
        {
            node.ExecutionCount =
                checked(
                    node.ExecutionCount + 1);
        }

        node.State =
            command.ToState;

        node.RetryCount =
            nextRetryCount;

        node.IterationCount =
            nextIterationCount;

        node.LastAttemptId =
            command.AttemptId;

        node.SelectedSuccessorId =
            string.IsNullOrWhiteSpace(
                command.SelectedSuccessorId)
                ? null
                : command.SelectedSuccessorId.Trim();

        node.CheckpointJson =
            checkpointJson;

        if (
            string.Equals(
                command.ToState,
                ArtimationWorkflowNodeStates.Failed,
                StringComparison.Ordinal))
        {
            node.FailureCode =
                NormalizeFailureCode(
                    command.FailureCode);

            node.FailureMessage =
                ArtimationOrchestrationRules
                    .SanitizeFailureMessage(
                        command.FailureMessage);
        }
        else
        {
            node.FailureCode =
                null;

            node.FailureMessage =
                null;
        }

        node.UpdatedAtUtc =
            now;

        node.ConcurrencyToken =
            Guid.NewGuid();

        if (leaseAttempt.LeaseExpiresAtUtc <= DateTime.UtcNow)
        {
            throw new ArtimationJobTenantException(
                StatusCodes.Status409Conflict,
                "artimation.workflow.node.lease.invalid",
                "The workflow attempt lease expired before persistence.");
        }
        node.Job.ConcurrencyToken = Guid.NewGuid();
        leaseAttempt.ConcurrencyToken = Guid.NewGuid();

        try
        {
            await db.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ArtimationJobTenantException(
                StatusCodes.Status409Conflict,
                "artimation.workflow.node.concurrency",
                "Workflow node changed before the requested transition was committed.");
        }

        return State(node);
    }

    private static ArtimationExecutablePlan ResolvePlan(
        ArtimationJob job)
    {
        if (
            !job.ExecutablePlanSchemaVersion.HasValue ||
            string.IsNullOrWhiteSpace(
                job.ExecutablePlanJson) ||
            string.IsNullOrWhiteSpace(
                job.ExecutablePlanFingerprint) ||
            string.IsNullOrWhiteSpace(
                job.WorkflowCompatibilityMode))
        {
            throw new ArtimationJobTenantException(
                StatusCodes.Status409Conflict,
                "artimation.workflow.job.plan.required",
                "Target Artimation job does not contain a compiled executable plan.");
        }

        ArtimationExecutablePlan plan;

        try
        {
            plan =
                ArtimationWorkflowCompiler
                    .ValidateCompiledPlan(
                        job.ExecutablePlanJson,
                        job.ExecutablePlanFingerprint,
                        job.RunnerType,
                        /*
                         * Service type lives on the immutable execution
                         * binding. It is resolved by the caller below.
                         */
                        ResolveServiceType(
                            job));
        }
        catch (
            ArtimationValidationException exception)
        {
            throw new ArtimationJobTenantException(
                StatusCodes.Status409Conflict,
                "artimation.workflow.job.plan.invalid",
                exception.Message);
        }

        if (
            job.ExecutablePlanSchemaVersion !=
                plan.PlanSchemaVersion ||
            !string.Equals(
                job.WorkflowCompatibilityMode,
                plan.CompatibilityMode,
                StringComparison.Ordinal))
        {
            throw new ArtimationJobTenantException(
                StatusCodes.Status409Conflict,
                "artimation.workflow.job.plan.metadata_mismatch",
                "Target job executable-plan metadata does not match the verified plan.");
        }

        return plan;
    }

    private static string ResolveServiceType(
        ArtimationJob job)
    {
        if (
            job.ExecutionBinding is null ||
            string.IsNullOrWhiteSpace(
                job.ExecutionBinding.ServiceType))
        {
            throw new ArtimationJobTenantException(
                StatusCodes.Status409Conflict,
                "artimation.workflow.job.binding.required",
                "Target job execution binding is required to validate the compiled plan.");
        }

        return job.ExecutionBinding.ServiceType;
    }

    private static void ValidateReentry(
        ArtimationExecutablePlan plan,
        ArtimationExecutableNode node,
        string currentState,
        TransitionArtimationJobNodeCommand command)
    {
        var isReentry =
            string.Equals(
                command.ToState,
                ArtimationWorkflowNodeStates.Ready,
                StringComparison.Ordinal) &&
            (
                string.Equals(
                    currentState,
                    ArtimationWorkflowNodeStates.Succeeded,
                    StringComparison.Ordinal) ||
                string.Equals(
                    currentState,
                    ArtimationWorkflowNodeStates.Failed,
                    StringComparison.Ordinal) ||
                string.Equals(
                    currentState,
                    ArtimationWorkflowNodeStates.Skipped,
                    StringComparison.Ordinal)
            );

        if (!isReentry)
        {
            return;
        }

        if (
            string.Equals(
                currentState,
                ArtimationWorkflowNodeStates.Failed,
                StringComparison.Ordinal))
        {
            if (
                command.RetryIncrement != 1 ||
                command.IterationIncrement != 0 ||
                !IsRetryTarget(
                    plan,
                    node.Id))
            {
                throw BadRequest(
                    "artimation.workflow.node.reentry.invalid",
                    "Failed workflow nodes may re-enter only through a bounded retry-capable graph node.");
            }

            return;
        }

        if (
            command.IterationIncrement != 1 ||
            command.RetryIncrement != 0 ||
            !IsLoopBody(
                plan,
                node.Id))
        {
            throw BadRequest(
                "artimation.workflow.node.reentry.invalid",
                "Completed workflow nodes may re-enter only through a bounded loop body.");
        }
    }

    private static bool IsRetryTarget(
        ArtimationExecutablePlan plan,
        string nodeId)
    {
        return plan.Nodes.Any(
            value =>
                (
                    string.Equals(
                        value.Type,
                        ArtimationWorkflowNodeTypes.Retry,
                        StringComparison.Ordinal) ||
                    string.Equals(
                        value.Type,
                        ArtimationWorkflowNodeTypes.AttemptGroup,
                        StringComparison.Ordinal) ||
                    string.Equals(
                        value.Type,
                        ArtimationWorkflowNodeTypes.Fallback,
                        StringComparison.Ordinal)
                ) &&
                value.Successors.Contains(
                    nodeId,
                    StringComparer.Ordinal));
    }

    private static bool IsLoopBody(
        ArtimationExecutablePlan plan,
        string nodeId)
    {
        return plan.Nodes.Any(
            value =>
                (
                    string.Equals(
                        value.Type,
                        ArtimationWorkflowNodeTypes.ForEach,
                        StringComparison.Ordinal) ||
                    string.Equals(
                        value.Type,
                        ArtimationWorkflowNodeTypes.RepeatUntil,
                        StringComparison.Ordinal)
                ) &&
                value.Successors.Contains(
                    nodeId,
                    StringComparer.Ordinal));
    }

    private static string? NormalizeFailureCode(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed =
            value.Trim();

        return trimmed[
            ..Math.Min(
                trimmed.Length,
                128)];
    }

    private static ArtimationJobNodeStateView State(
        ArtimationJobNodeState value)
    {
        return new ArtimationJobNodeStateView(
            value.Id,
            value.JobId,
            value.NodeId,
            value.NodeType,
            value.State,
            value.ExecutionCount,
            value.RetryCount,
            value.IterationCount,
            value.LastAttemptId,
            value.SelectedSuccessorId,
            value.CheckpointJson,
            value.FailureCode,
            value.FailureMessage,
            value.CreatedAtUtc,
            value.UpdatedAtUtc,
            value.ConcurrencyToken);
    }

    private static ArtimationJobTenantException BadRequest(
        string code,
        string message)
    {
        return new ArtimationJobTenantException(
            StatusCodes.Status400BadRequest,
            code,
            message);
    }

    private static ArtimationJobTenantException NotFound()
    {
        return new ArtimationJobTenantException(
            StatusCodes.Status404NotFound,
            "artimation.workflow.node.not_found",
            "Target Artimation workflow node was not found.");
    }
}