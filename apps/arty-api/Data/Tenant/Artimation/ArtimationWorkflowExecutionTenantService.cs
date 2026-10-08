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

    public Task<ArtimationScheduleDecision> PlanAsync(TenantDbContext db, Guid targetOrganizationId,
        ArtimationInvocationLease lease, CancellationToken cancellationToken = default) =>
        PlanCoreAsync(db, targetOrganizationId, lease, cancellationToken, observedFailure: false);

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

            // The scheduler's execution limit can be broader than this claimed job attempt.
            // Persist and deliver only the authority that the attempt actually owns so a
            // browser or script action can never outlive the job's fail-safe timeout.
            var attemptNotAfterUtc = runtime.Attempt.StartedAtUtc!.Value
                .AddSeconds(runtime.Job.TimeoutSeconds);
            if (scheduled.NotAfterUtc > attemptNotAfterUtc)
                scheduled = scheduled with { NotAfterUtc = attemptNotAfterUtc };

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

            nativeRequest = await BindCollectionSessionAsync(db, runtime, nativeRequest, cancellationToken);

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

    private Task<RuntimeAuthority> LoadRuntimeAsync(TenantDbContext db, Guid targetOrganizationId,
        ArtimationInvocationLease lease, CancellationToken cancellationToken) =>
        LoadRuntimeCoreAsync(db, targetOrganizationId, lease, cancellationToken, observedFailure: false);

    private static ArtimationNativeActionRequest
        CreateNativeRequest(
            RuntimeAuthority runtime,
            ArtimationScheduledAction scheduled,
            ArtimationInvocationReceipt receipt)
    {
        var native = new ArtimationNativeActionRequest(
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
        var directory=ArtimationMicrosoftDirectoryMetadata.Read(runtime.ConnectionVersion.MetadataJson);
        if(directory is not null)
        {
            if(!runtime.Attempt.StartedAtUtc.HasValue)throw Conflict("artimation.workflow.execution.authentication.deadline","Started attempt authority is required for browser authentication.");
            native=ArtimationMicrosoftDirectoryMetadata.Bind(native,directory,runtime.Binding.ConnectionId,runtime.Binding.ConnectionVersionId,
                runtime.Binding.ConnectionFingerprint,runtime.Attempt.StartedAtUtc.Value.AddSeconds(runtime.Job.TimeoutSeconds));
        }
        return native;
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
