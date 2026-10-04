using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artimation;

/// <summary>
/// Server-owned bridge from a pinned typed workflow to the durable invocation
/// journal. Planning proposals are recomputed from target-owned history before
/// each admission; no runner-supplied node/frame can authorize work.
/// </summary>
public sealed partial class ArtimationWorkflowExecutionTenantService
{
    private readonly
        ArtimationInvocationJournalTenantService
        _journal;

    private readonly TimeProvider _clock;
    private readonly IArtimationConnectionExecutionAuthority _connectionAuthority;

    private readonly ArtimationHumanReviewRuntimeTenantService?
        _humanReview;

    private readonly ArtimationPowerShellRuntimeBinder?
        _powerShellRuntimeBinder;

    public ArtimationWorkflowExecutionTenantService(
        ArtimationInvocationJournalTenantService journal,
        TimeProvider clock)
        : this(
            journal,
            clock,
            humanReview: null,
            powerShellRuntimeBinder: null)
    {
    }

    public ArtimationWorkflowExecutionTenantService(
        ArtimationInvocationJournalTenantService journal,
        TimeProvider clock,
        ArtimationHumanReviewRuntimeTenantService? humanReview)
        : this(
            journal,
            clock,
            humanReview,
            powerShellRuntimeBinder: null)
    {
    }

    public ArtimationWorkflowExecutionTenantService(
        ArtimationInvocationJournalTenantService journal,
        TimeProvider clock,
        ArtimationHumanReviewRuntimeTenantService? humanReview,
        ArtimationPowerShellRuntimeBinder?
            powerShellRuntimeBinder)
        : this(
            journal,
            clock,
            humanReview,
            powerShellRuntimeBinder,
            ArtimationConnectionExecutionAuthorityUnavailable.Instance)
    {
    }

    public ArtimationWorkflowExecutionTenantService(
        ArtimationInvocationJournalTenantService journal,
        TimeProvider clock,
        ArtimationHumanReviewRuntimeTenantService? humanReview,
        ArtimationPowerShellRuntimeBinder? powerShellRuntimeBinder,
        IArtimationConnectionExecutionAuthority connectionAuthority)
    {
        _connectionAuthority = connectionAuthority ??
            throw new ArgumentNullException(nameof(connectionAuthority));
        _journal =
            journal ??
            throw new ArgumentNullException(
                nameof(journal));

        _clock =
            clock ??
            throw new ArgumentNullException(
                nameof(clock));

        _humanReview =
            humanReview;

        _powerShellRuntimeBinder =
            powerShellRuntimeBinder;
    }

    public async Task<ArtimationScheduleDecision>
        PlanAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            ArtimationInvocationLease lease,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);

        var runtime =
            await LoadRuntimeAsync(
                db,
                targetOrganizationId,
                lease,
                cancellationToken);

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

        return ArtimationWorkflowScheduler
            .PlanNext(
                runtime.Context.Model,
                runtime.Context.Context
                    .InitialVariablesJson,
                observations,
                reviewContinuations,
                runtime.Job.StartedAtUtc!.Value,
                UtcNow);
    }

    public Task<ArtimationWorkflowAdmissionResult> AdmitNextAsync(TenantDbContext db, Guid targetOrganizationId,
        ArtimationInvocationLease lease, CancellationToken cancellationToken = default) =>
        AdmitNextCoreAsync(db, targetOrganizationId, lease, null, null, cancellationToken);

    private async Task<ArtimationWorkflowAdmissionResult> AdmitNextCoreAsync(TenantDbContext db, Guid targetOrganizationId,
        ArtimationInvocationLease lease, Func<CancellationToken, Task>? requireWorkload,
        Func<CancellationToken, Task>? requireCommit, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);

        var admitted =
            new List<ArtimationAdmittedAction>();

        ArtimationScheduleDecision decision =
            await PlanAsync(
                db,
                targetOrganizationId,
                lease,
                cancellationToken);

        while (
            decision.State ==
                ArtimationScheduleStates.Ready &&
            decision.Actions.Count > 0)
        {
            var runtime =
                await LoadRuntimeAsync(
                    db,
                    targetOrganizationId,
                    lease,
                    cancellationToken);

            if (
                admitted.Count >=
                    runtime.Context.Limits
                        .MaximumConcurrency)
            {
                break;
            }

            var current =
                await PlanAsync(
                    db,
                    targetOrganizationId,
                    lease,
                    cancellationToken);

            if (
                current.State !=
                    ArtimationScheduleStates.Ready ||
                current.Actions.Count == 0)
            {
                decision =
                    current;

                break;
            }

            var scheduled =
                current.Actions[0];

            var receipt = requireWorkload is null
                ? await _journal.StartScheduledAsync(db, targetOrganizationId, lease, scheduled,
                    current.ExecutionContractFingerprint, cancellationToken)
                : await _journal.StartScheduledForWorkloadAsync(db, targetOrganizationId, lease, scheduled,
                    current.ExecutionContractFingerprint, requireWorkload, cancellationToken);
            if (
                !string.Equals(
                    receipt.Disposition,
                    ArtimationInvocationDispositions
                        .Execute,
                    StringComparison.Ordinal))
            {
                decision =
                    await PlanAsync(
                        db,
                        targetOrganizationId,
                        lease,
                        cancellationToken);

                break;
            }

            var nativeRequest =
                CreateNativeRequest(
                    runtime,
                    scheduled,
                    receipt);

            if (
                string.Equals(
                    scheduled.ActionType,
                    "script.powershell",
                    StringComparison.Ordinal))
            {
                if (_powerShellRuntimeBinder is null)
                {
                    throw Conflict(
                        "artimation.workflow.execution.powershell_binder_unavailable",
                        "Governed PowerShell runtime binding is unavailable.");
                }

                nativeRequest =
                    await _powerShellRuntimeBinder
                        .BindAsync(
                            db,
                            lease,
                            nativeRequest,
                            cancellationToken);
            }

            if (scheduled.ActionType == "browser.download")
                nativeRequest = await new ArtimationWebDownloadRuntimeBinder()
                    .BindAsync(db, nativeRequest, cancellationToken);
            admitted.Add(
                new ArtimationAdmittedAction(
                    receipt,
                    nativeRequest));

            decision =
                await PlanAsync(
                    db,
                    targetOrganizationId,
                    lease,
                    cancellationToken);
        }

        decision =
            await SuspendReviewIfRequiredAsync(
                db,
                targetOrganizationId,
                lease,
                decision,
                cancellationToken, requireWorkload, requireCommit);

        // Planning/review may await after private bytes are prepared. Check the complete pending Script batch without more private dependency calls.
        var scripts = admitted.Where(value => value.Request.ActionType == "script.powershell").Select(value => value.Request).ToArray();
        if (scripts.Length > 0)
        {
            if (_powerShellRuntimeBinder is null) throw Conflict(
                "artimation.workflow.execution.powershell_binder_unavailable", "Governed PowerShell runtime binding is unavailable.");
            await _powerShellRuntimeBinder.RequireDeliveriesAsync(db, lease, scripts, cancellationToken);
        }
        cancellationToken.ThrowIfCancellationRequested();
        return new ArtimationWorkflowAdmissionResult(
            decision,
            admitted);
    }

    public Task<ArtimationWorkflowCompletionResult> CompleteAsync(TenantDbContext db, Guid targetOrganizationId,
        ArtimationInvocationLease lease, ArtimationNativeActionResult result, CancellationToken cancellationToken = default) =>
        CompleteCoreAsync(db, targetOrganizationId, lease, result, null, null, cancellationToken);

    private async Task<ArtimationWorkflowCompletionResult> CompleteCoreAsync(TenantDbContext db, Guid targetOrganizationId,
        ArtimationInvocationLease lease, ArtimationNativeActionResult result,
        Func<CancellationToken, Task>? requireWorkload, Func<CancellationToken, Task>? requireCommit,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(result);

        var command = new CompleteArtimationInvocation(result.InvocationId, result.ExpectedConcurrencyToken,
            result.Succeeded, result.OutputsJson, result.FailureCode, result.FailureMessage);
        var receipt = requireWorkload is null
            ? await _journal.CompleteAsync(db, targetOrganizationId, lease, command, cancellationToken)
            : await _journal.CompleteForWorkloadAsync(db, targetOrganizationId, lease, command, requireWorkload, cancellationToken);
        ArtimationScheduleDecision decision;
        try
        {
            decision = await PlanAsync(db, targetOrganizationId, lease, cancellationToken);
        }
        catch (ArtimationJobTenantException exception) when (!result.Succeeded &&
            exception.Code is "artimation.workflow.execution.connection.source_denied" or
                "artimation.workflow.execution.connection.source_unavailable")
        {
            // Failure settlement already committed. A source denial may block further planning,
            // but must not turn that durable receipt into an apparent failed completion request.
            // Transient authority outages remain Waiting; neither case admits actions or review.
            var settledJob = await db.ArtimationJobs.AsNoTracking().SingleOrDefaultAsync(value =>
                value.Id == lease.JobId && value.TargetOrganizationId == targetOrganizationId, cancellationToken)
                ?? throw NotFound();
            if (!ArtimationGovernanceRules.IsSha256(settledJob.ExecutionContractFingerprint))
                throw Conflict("artimation.workflow.execution.runtime_context.invalid",
                    "The settled workflow execution contract is invalid.");
            var activeInvocations = await db.ArtimationActionInvocations.AsNoTracking().CountAsync(value =>
                value.JobId == lease.JobId && value.State == ArtimationInvocationStates.Running, cancellationToken);
            var blocked = new ArtimationScheduleDecision(
                exception.StatusCode == StatusCodes.Status503ServiceUnavailable
                    ? ArtimationScheduleStates.Waiting : ArtimationScheduleStates.Failed,
                [], [], "{}", null, exception.Code, settledJob.ExecutionContractFingerprint!)
            {
                ActiveInvocationCount = activeInvocations
            };
            return new(receipt, blocked);
        }

        decision =
            await SuspendReviewIfRequiredAsync(
                db,
                targetOrganizationId,
                lease,
                decision,
                cancellationToken, requireWorkload, requireCommit);

        return new ArtimationWorkflowCompletionResult(
            receipt,
            decision);
    }

    private async Task<ArtimationScheduleDecision>
        SuspendReviewIfRequiredAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            ArtimationInvocationLease lease,
            ArtimationScheduleDecision decision,
            CancellationToken cancellationToken, Func<CancellationToken, Task>? requireWorkload = null,
            Func<CancellationToken, Task>? requireCommit = null)
    {
        if (
            !string.Equals(
                decision.State,
                ArtimationScheduleStates.ReviewRequired,
                StringComparison.Ordinal))
        {
            return decision;
        }

        if (_humanReview is null)
        {
            throw Conflict(
                "artimation.workflow.execution.review.runtime_unavailable",
                "Durable human-review suspension is not configured for this execution host.");
        }

        if (requireWorkload is null)
            await _humanReview.SuspendIfRequiredAsync(db, targetOrganizationId, lease, decision, cancellationToken);
        else
            await _humanReview.SuspendForWorkloadAsync(db, targetOrganizationId, lease, decision, requireWorkload, requireCommit ?? throw new InvalidOperationException("Workload review commit authority is required."), cancellationToken);

        return decision;
    }

    private async Task<RuntimeAuthority>
        LoadRuntimeAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            ArtimationInvocationLease lease,
            CancellationToken cancellationToken)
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
            job.State !=
                ArtimationJobStates.Running ||
            job.CancellationRequestedAtUtc
                .HasValue ||
            !job.StartedAtUtc.HasValue ||
            job.StartedAtUtc.Value >
                now ||
            // STEP241D5EE_SCHEDULER_OWNS_EXECUTION_BUDGET
            attempt.State !=
                ArtimationAttemptStates.Running ||
            attempt.AttemptNumber !=
                job.AttemptCount ||
            !attempt.StartedAtUtc.HasValue ||
            attempt.StartedAtUtc.Value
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
            !string.Equals(
                connection.Status,
                ArtimationConnectionStatuses.Active,
                StringComparison.Ordinal) ||
            connection.CurrentPublishedVersionNumber !=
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

        await RequireConnectionAuthorityAsync(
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

        return new RuntimeAuthority(
            job,
            binding,
            attempt,
            connectionVersion,
            plan,
            context);
    }

    private static ArtimationNativeActionRequest
        CreateNativeRequest(
            RuntimeAuthority runtime,
            ArtimationScheduledAction scheduled,
            ArtimationInvocationReceipt receipt)
    {
        return new ArtimationNativeActionRequest(
            receipt.InvocationId,
            receipt.ConcurrencyToken,
            runtime.Job.ExecutionId,
            runtime.Attempt.Id,
            runtime.Attempt.RunnerInstanceId,
            runtime.Binding.ActorOrganizationId,
            runtime.Binding.TargetOrganizationId,
            runtime.Binding.AssessmentId,
            runtime.Binding.ArtimationDefinitionId,
            runtime.Binding.ArtimationVersionId,
            scheduled.ActionType,
            scheduled.ActionVersion,
            receipt.InputsJson,
            scheduled.TimeoutSeconds,
            scheduled.NotAfterUtc,
            ArtimationGovernanceRules
                .DeserializeStringArray(
                    runtime.ConnectionVersion
                        .ApprovedHostsJson),
            ArtimationGovernanceRules
                .DeserializeStringArray(
                    runtime.ConnectionVersion
                        .ApprovedFileRootsJson),
            ArtimationGovernanceRules
                .DeserializeStringArray(
                    runtime.ConnectionVersion
                        .ApprovedRegistryRootsJson));
    }

    private async Task RequireConnectionAuthorityAsync(
        TenantDbContext db, Guid targetOrganizationId, Guid connectionId, Guid connectionVersionId,
        string expectedFingerprint, CancellationToken cancellationToken)
    {
        try
        {
            await _connectionAuthority.RequireAsync(db, targetOrganizationId, connectionId,
                connectionVersionId, expectedFingerprint, cancellationToken);
        }
        catch (ArtimationConnectionAuthorityUnavailableException)
        {
            throw new ArtimationJobTenantException(StatusCodes.Status503ServiceUnavailable,
                "artimation.workflow.execution.connection.source_unavailable",
                "Approved Connection source authority is temporarily unavailable.");
        }
        catch (Exception exception) when (exception is ArtimationNotFoundException or ArtimationPolicyException)
        {
            throw Conflict("artimation.workflow.execution.connection.source_denied",
                "Approved Connection source authority is no longer current for this execution.");
        }
    }
    private DateTime UtcNow =>
        _clock.GetUtcNow()
            .UtcDateTime;

    private static ArtimationJobTenantException
        Forbidden(
            string code,
            string message) =>
        new(
            StatusCodes.Status403Forbidden,
            code,
            message);

    private static ArtimationJobTenantException
        Conflict(
            string code,
            string message) =>
        new(
            StatusCodes.Status409Conflict,
            code,
            message);

    private static ArtimationJobTenantException
        NotFound() =>
        new(
            StatusCodes.Status404NotFound,
            "artimation.workflow.execution.not_found",
            "The typed workflow execution was not found in the active target context.");

    private sealed record RuntimeAuthority(
        ArtimationJob Job,
        ArtimationExecutionBinding Binding,
        ArtimationJobAttempt Attempt,
        ArtimationConnectionVersion ConnectionVersion,
        ArtimationExecutablePlan Plan,
        (
            ArtimationPinnedRuntimeContext Context,
            ArtimationSchedulingLimits Limits,
            ArtimationSchedulingModel Model)
            Context);
}
