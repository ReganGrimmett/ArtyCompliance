using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Arty.Application.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artimation;

/// <summary>
/// Durable exceptional suspension boundary for typed Artimation workflows.
/// Review history and the job/attempt transition commit atomically in the
/// Target Organization database. Runner capacity is released only after that
/// tenant commit. A Continue decision queues a fresh attempt; it never revives
/// the suspended runner lease and never approves evidence.
/// </summary>
public sealed partial class ArtimationHumanReviewRuntimeTenantService
{
    private readonly ICurrentSecurityContext _securityContext;
    private readonly IArtimationReviewCapacityLeaseReleaser _capacity;
    private readonly TimeProvider _clock;

    public ArtimationHumanReviewRuntimeTenantService(
        ICurrentSecurityContext securityContext,
        IArtimationReviewCapacityLeaseReleaser capacity,
        TimeProvider clock)
    {
        _securityContext = securityContext ?? throw new ArgumentNullException(nameof(securityContext));
        _capacity = capacity ?? throw new ArgumentNullException(nameof(capacity));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public Task<ArtimationHumanReviewSuspensionResult> SuspendIfRequiredAsync(TenantDbContext db,
        Guid targetOrganizationId, ArtimationInvocationLease lease, ArtimationScheduleDecision serverDecision,
        CancellationToken cancellationToken = default) =>
        SuspendCoreAsync(db, targetOrganizationId, lease, serverDecision, null, null, cancellationToken);

    private async Task<ArtimationHumanReviewSuspensionResult> SuspendCoreAsync(TenantDbContext db,
        Guid targetOrganizationId, ArtimationInvocationLease lease, ArtimationScheduleDecision serverDecision,
        Func<CancellationToken, Task>? requireWorkload, Func<CancellationToken, Task>? requireCommit,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(lease);
        ArgumentNullException.ThrowIfNull(serverDecision);
        RequireCleanUnitOfWork(db);
        if (requireWorkload is not null && requireCommit is null) throw new InvalidOperationException("Workload review commit authority is required.");
        await using var mutation = await ArtimationWorkloadMutationFence.AcquireAsync(db, targetOrganizationId,
            requireCommit, source: null, cancellationToken);

        if (targetOrganizationId == Guid.Empty || lease.JobId == Guid.Empty ||
            lease.AttemptId == Guid.Empty || lease.RunnerInstanceId == Guid.Empty ||
            lease.LeaseToken == Guid.Empty)
            throw Forbidden("review.lease.required", "Current target and runner attempt authority is required.");

        if (serverDecision.State != ArtimationScheduleStates.ReviewRequired ||
            serverDecision.ActiveInvocationCount != 0 || serverDecision.Actions.Count != 0 ||
            serverDecision.Reviews.Count == 0)
            throw Conflict("review.trigger.invalid",
                "Only a drained, server-derived ReviewRequired decision may suspend execution.");

        var job = await db.ArtimationJobs
            .Include(value => value.ExecutionBinding)
            .SingleOrDefaultAsync(value => value.Id == lease.JobId &&
                value.TargetOrganizationId == targetOrganizationId, cancellationToken)
            ?? throw NotFound();
        await db.Entry(job).ReloadAsync(cancellationToken);

        var attempt = await db.ArtimationJobAttempts
            .SingleOrDefaultAsync(value => value.Id == lease.AttemptId && value.JobId == lease.JobId,
                cancellationToken)
            ?? throw Conflict("review.attempt.invalid", "The active runner attempt was not found.");
        await db.Entry(attempt).ReloadAsync(cancellationToken);

        var now = CanonicalNow;
        if (job.State != ArtimationJobStates.Running || job.CancellationRequestedAtUtc.HasValue ||
            attempt.State != ArtimationAttemptStates.Running ||
            attempt.RunnerInstanceId != lease.RunnerInstanceId ||
            attempt.LeaseToken != lease.LeaseToken ||
            attempt.AttemptNumber != job.AttemptCount ||
            attempt.LeaseExpiresAtUtc <= now || !attempt.StartedAtUtc.HasValue ||
            attempt.StartedAtUtc.Value.AddSeconds(job.TimeoutSeconds) <= now)
            throw Conflict("review.lease.invalid",
                "The runner attempt no longer holds authority to enter human review.");

        var binding = await db.ArtimationExecutionBindings.AsNoTracking()
            .SingleOrDefaultAsync(
                value => value.Id == job.ExecutionBindingId,
                cancellationToken);
        if (binding is null || binding.TargetOrganizationId != targetOrganizationId ||
            binding.ExecutionId != job.ExecutionId || binding.CorrelationId != job.CorrelationId ||
            binding.AssessmentId != job.AssessmentId ||
            binding.BindingFingerprint != job.BindingFingerprint ||
            binding.ExecutablePlanFingerprint != job.ExecutablePlanFingerprint ||
            binding.ExecutablePlanSchemaVersion != job.ExecutablePlanSchemaVersion ||
            binding.WorkflowCompatibilityMode != job.WorkflowCompatibilityMode ||
            binding.RunnerType != job.RunnerType || binding.CloudEnvironment != job.CloudEnvironment)
            throw Conflict("review.binding.invalid",
                "The target job no longer matches its immutable execution binding.");

        var connection = await db.ArtimationConnections.SingleOrDefaultAsync(
            value => value.Id == binding.ConnectionId, cancellationToken);
        var connectionVersion = await db.ArtimationConnectionVersions.AsNoTracking().SingleOrDefaultAsync(
            value => value.Id == binding.ConnectionVersionId &&
                value.ArtimationConnectionId == binding.ConnectionId, cancellationToken);
        if (connection is null || connectionVersion is null ||
            connection.TargetOrganizationId != targetOrganizationId ||
            connection.Status != ArtimationConnectionStatuses.Active ||
            connection.CurrentPublishedVersionNumber != connectionVersion.VersionNumber ||
            connection.ServiceType != binding.ServiceType ||
            connectionVersion.CloudEnvironment != binding.CloudEnvironment ||
            connectionVersion.Fingerprint != binding.ConnectionFingerprint)
            throw Conflict("review.connection.invalid",
                "The bound target connection is no longer current and active.");

        if (!job.ExecutablePlanSchemaVersion.HasValue ||
            string.IsNullOrWhiteSpace(job.ExecutablePlanJson) ||
            string.IsNullOrWhiteSpace(job.ExecutablePlanFingerprint) ||
            string.IsNullOrWhiteSpace(job.RuntimeContextFingerprint))
            throw Conflict("review.runtime.required", "Pinned workflow runtime context is required.");

        ArtimationExecutablePlan plan;
        (ArtimationPinnedRuntimeContext Context, ArtimationSchedulingLimits Limits, ArtimationSchedulingModel Model) runtime;
        try
        {
            plan = ArtimationWorkflowCompiler.ValidateCompiledPlan(
                job.ExecutablePlanJson, job.ExecutablePlanFingerprint,
                binding.RunnerType, binding.ServiceType);
            runtime = ArtimationRuntimeContextRules.Restore(
                plan, job.SchedulingContractVersion, job.SchedulingLimitsJson,
                job.InitialVariablesJson, job.ExecutionContractFingerprint,
                job.RuntimeContextFingerprint);
        }
        catch (ArtimationValidationException exception)
        {
            throw Conflict("review.runtime.invalid", exception.Message);
        }

        var observations = await db.ArtimationActionInvocations.AsNoTracking()
            .Where(value => value.JobId == job.Id)
            .OrderBy(value => value.StartedAtUtc).ThenBy(value => value.FramePath)
            .Select(value => new ArtimationScheduleObservation(
                value.FramePath, value.NodeId, value.ActionType, value.ActionVersion,
                value.InputFingerprint, value.State, value.OutputsJson,
                value.OutcomeFingerprint, value.FailureCode, value.FailureMessage,
                value.StartedAtUtc, value.CompletedAtUtc))
            .ToArrayAsync(cancellationToken);

        var continuations = await ArtimationWorkflowReviewContinuationReader.LoadContinuedAsync(
            db, job, cancellationToken);

        var recomputed = ArtimationWorkflowScheduler.PlanNext(
            runtime.Model, runtime.Context.InitialVariablesJson, observations,
            continuations, job.StartedAtUtc!.Value, now);

        if (recomputed.State != ArtimationScheduleStates.ReviewRequired ||
            recomputed.ActiveInvocationCount != 0 || recomputed.Actions.Count != 0 ||
            recomputed.Reviews.Count == 0 ||
            recomputed.ExecutionContractFingerprint != serverDecision.ExecutionContractFingerprint ||
            !EquivalentReviews(recomputed.Reviews, serverDecision.Reviews))
            throw Conflict("review.trigger.changed",
                "The human-review trigger changed before durable suspension was committed.");

        if (await ArtimationInvocationRecovery.HasUnsettledAsync(db, job.Id, cancellationToken))
            throw Conflict("review.invocation_unsettled",
                "Human review cannot suspend while an invocation is running or its outcome is unknown.");

        var unresolved = await PendingRequestCountAsync(db, job.Id, cancellationToken);
        if (unresolved != 0)
            throw Conflict("review.pending", "The job already has an unresolved human-review request.");

        var review = recomputed.Reviews
            .OrderBy(value => value.FramePath, StringComparer.Ordinal)
            .ThenBy(value => value.NodeId, StringComparer.Ordinal)
            .First();

        var requestSnapshot = new ArtimationHumanReviewRequestSnapshot(
            Guid.NewGuid(), targetOrganizationId, job.Id, attempt.Id, job.ExecutionId,
            job.AssessmentId, review.NodeId, review.FramePath,
            job.ExecutablePlanFingerprint!, job.RuntimeContextFingerprint!,
            review.CauseFingerprint, now, Guid.NewGuid());

        db.ArtimationHumanReviewRequests.Add(
            ArtimationHumanReviewRecords.Create(requestSnapshot));

        var previousState = job.State;
        attempt.State = ArtimationAttemptStates.ReviewPending;
        attempt.CompletedAtUtc = now;
        attempt.Retryable = false;
        attempt.FailureCode = null;
        attempt.FailureMessage = null;
        attempt.ConcurrencyToken = Guid.NewGuid();

        job.State = ArtimationJobStates.ReviewPending;
        job.NextAttemptAtUtc = null;
        job.CompletedAtUtc = null;
        job.ConcurrencyToken = Guid.NewGuid();

        await ArtimationJobTenantService.AddTransitionAsync(
            db, job, attempt.Id, previousState, job.State,
            "review.requested", userId: null, attempt.RunnerInstanceId,
            now, cancellationToken);

        if (requireWorkload is not null) await requireWorkload(cancellationToken);
        await SaveMutationAsync(db, "review.suspend", cancellationToken);
        await mutation.CommitAsync(static _ => Task.CompletedTask, cancellationToken);

        var released = false;
        try
        {
            released = await _capacity.ReleaseAsync(
                attempt.RunnerInstanceId, targetOrganizationId, job.Id,
                attempt.Id, attempt.LeaseToken,
                "review.suspended.capacity_released", cancellationToken);
        }
        catch (ArtimationDispatchException)
        {
            // Tenant state is authoritative. Global capacity is fenced by the
            // now-terminal attempt and will expire/reconcile if release races.
        }

        return new ArtimationHumanReviewSuspensionResult(
            requestSnapshot, ArtimationJobTenantService.State(job), attempt.State, released);
    }

    // STEP241D5EF_CURRENT_CONTEXT_READS
    public async Task<ArtimationHumanReviewListResult> ListAsync(
        TenantDbContext db,
        Guid targetOrganizationId,
        int take,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        if (targetOrganizationId == Guid.Empty)
            throw NotFound();
        if (take is < 1 or > 200)
            throw BadRequest(
                "artimation.human_review.take.invalid",
                "Human-review take must be between 1 and 200.");

        var current =
            await _securityContext.GetCurrentAsync(
                cancellationToken);
        try
        {
            _ = ArtimationHumanReviewAuthority.RequireViewScope(
                current,
                targetOrganizationId);
        }
        catch (UnauthorizedAccessException exception)
        {
            throw Forbidden("review.permission_denied", exception.Message);
        }

        var query =
            db.ArtimationHumanReviewRequests
                .AsNoTracking()
                .Where(value =>
                    value.TargetOrganizationId == targetOrganizationId);

        if (current!.AssessmentId.HasValue)
        {
            var assessmentId = current.AssessmentId.Value;
            query = query.Where(value => value.AssessmentId == assessmentId);
        }

        var requests =
            await query
                .OrderByDescending(value => value.RequestedAtUtc)
                .ThenByDescending(value => value.Id)
                .Take(take)
                .ToArrayAsync(cancellationToken);

        var items =
            new List<ArtimationHumanReviewReadItem>(requests.Length);
        foreach (var request in requests)
        {
            items.Add(
                await ReadItemAsync(
                    db,
                    current,
                    targetOrganizationId,
                    request,
                    cancellationToken));
        }

        return new ArtimationHumanReviewListResult(items, take);
    }

    public async Task<ArtimationHumanReviewReadItem> GetAsync(
        TenantDbContext db,
        Guid targetOrganizationId,
        Guid requestId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        if (targetOrganizationId == Guid.Empty || requestId == Guid.Empty)
            throw NotFound();

        var current =
            await _securityContext.GetCurrentAsync(
                cancellationToken);
        try
        {
            _ = ArtimationHumanReviewAuthority.RequireViewScope(
                current,
                targetOrganizationId);
        }
        catch (UnauthorizedAccessException exception)
        {
            throw Forbidden("review.permission_denied", exception.Message);
        }

        var request =
            await db.ArtimationHumanReviewRequests
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id == requestId &&
                        value.TargetOrganizationId == targetOrganizationId,
                    cancellationToken)
            ?? throw NotFound();

        return await ReadItemAsync(
            db,
            current!,
            targetOrganizationId,
            request,
            cancellationToken);
    }

    public async Task<ArtimationHumanReviewDispositionResult> DecideAsync(
        TenantDbContext db,
        Guid targetOrganizationId,
        Guid requestId,
        ArtimationHumanReviewDecisionCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(command);
        RequireCleanUnitOfWork(db);
        if (targetOrganizationId == Guid.Empty || requestId == Guid.Empty)
            throw NotFound();

        ArtimationHumanReviewDecisionCommand normalized;
        try
        {
            normalized = ArtimationHumanReviewRules.NormalizeCommand(command);
        }
        catch (ArtimationValidationException exception)
        {
            throw BadRequest(exception.Code, exception.Message);
        }

        var request = await db.ArtimationHumanReviewRequests
            .SingleOrDefaultAsync(value => value.Id == requestId &&
                value.TargetOrganizationId == targetOrganizationId, cancellationToken)
            ?? throw NotFound();
        try
        {
            ArtimationHumanReviewRecords.Validate(request);
        }
        catch (InvalidOperationException)
        {
            throw Conflict("review.request.integrity", "Persisted human-review request integrity validation failed.");
        }
        var requestSnapshot = ArtimationHumanReviewRecords.Snapshot(request);

        var current = await _securityContext.GetCurrentAsync(cancellationToken);
        ArtimationActorContext actor;
        try
        {
            actor = ArtimationHumanReviewAuthority.Require(
                current, targetOrganizationId, request.AssessmentId,
                ArtimationHumanReviewAuthority.PermissionForDecision(normalized.Decision));
        }
        catch (UnauthorizedAccessException exception)
        {
            throw Forbidden("review.permission_denied", exception.Message);
        }

        var existing = await db.ArtimationHumanReviewDecisions.AsNoTracking()
            .Where(value => value.TargetOrganizationId == targetOrganizationId &&
                (value.RequestId == requestId || value.IdempotencyKey == normalized.IdempotencyKey))
            .ToArrayAsync(cancellationToken);

        if (existing.Length > 0)
        {
            if (existing.Length != 1)
                throw Conflict("review.idempotency.conflict", "Human-review decision identity conflicts with an existing disposition.");
            try
            {
                ArtimationHumanReviewRecords.Validate(existing[0]);
            }
            catch (InvalidOperationException)
            {
                throw Conflict("review.decision.integrity", "Persisted human-review decision integrity validation failed.");
            }
            var replay = ArtimationHumanReviewRecords.Snapshot(existing[0]);
            if (!ArtimationHumanReviewRules.IsExactReplay(requestSnapshot, replay, normalized, actor))
                throw Conflict("review.idempotency.conflict", "The review request or idempotency key already identifies a different disposition.");

            var replayJob = await db.ArtimationJobs.AsNoTracking().SingleOrDefaultAsync(
                value => value.Id == request.JobId && value.TargetOrganizationId == targetOrganizationId,
                cancellationToken) ?? throw NotFound();
            return new ArtimationHumanReviewDispositionResult(
                requestSnapshot, replay, ArtimationJobTenantService.State(replayJob), true);
        }

        var job = await db.ArtimationJobs.SingleOrDefaultAsync(
            value => value.Id == request.JobId && value.TargetOrganizationId == targetOrganizationId,
            cancellationToken) ?? throw NotFound();
        await db.Entry(job).ReloadAsync(cancellationToken);

        if (job.State != ArtimationJobStates.ReviewPending || job.ExecutionId != request.ExecutionId ||
            job.AssessmentId != request.AssessmentId ||
            job.ExecutablePlanFingerprint != request.ExecutablePlanFingerprint ||
            job.RuntimeContextFingerprint != request.RuntimeContextFingerprint)
            throw Conflict("review.job_state.invalid", "The job is not suspended on this exact human-review request.");

        if (normalized.ExpectedJobConcurrencyToken != job.ConcurrencyToken)
            throw Conflict("review.job_concurrency", "The Artimation job changed before the human-review decision was applied.");

        var attempt = await db.ArtimationJobAttempts.SingleOrDefaultAsync(
            value => value.Id == request.AttemptId && value.JobId == request.JobId,
            cancellationToken) ?? throw Conflict("review.attempt.invalid", "The suspended attempt was not found.");
        if (attempt.State != ArtimationAttemptStates.ReviewPending ||
            attempt.AttemptNumber != job.AttemptCount)
            throw Conflict("review.attempt.invalid", "The originating attempt is no longer the suspended review attempt.");

        if (await PendingRequestCountAsync(db, job.Id, cancellationToken) != 1)
            throw Conflict("review.pending.invalid", "The job must have exactly one unresolved human-review request.");

        ArtimationHumanReviewDecisionSnapshot decisionSnapshot;
        try
        {
            decisionSnapshot = ArtimationHumanReviewRules.PrepareDecision(
                requestSnapshot, normalized, actor, CanonicalNow, Guid.NewGuid());
        }
        catch (ArtimationValidationException exception)
        {
            throw Conflict("review.decision.invalid", exception.Message);
        }

        db.ArtimationHumanReviewDecisions.Add(
            ArtimationHumanReviewRecords.Create(decisionSnapshot));

        var now = decisionSnapshot.DecidedAtUtc;
        var previousState = job.State;
        string transitionReason;
        switch (decisionSnapshot.Decision)
        {
            case ArtimationHumanReviewDecisionKinds.Continue:
                job.State = ArtimationJobStates.Queued;
                job.NextAttemptAtUtc = now;
                job.CompletedAtUtc = null;
                transitionReason = "review.continued";
                break;

            case ArtimationHumanReviewDecisionKinds.Reject:
                job.State = ArtimationJobStates.Failed;
                job.NextAttemptAtUtc = null;
                job.CompletedAtUtc = now;
                transitionReason = "review.rejected";
                break;

            case ArtimationHumanReviewDecisionKinds.Cancel:
                job.State = ArtimationJobStates.Cancelled;
                job.NextAttemptAtUtc = null;
                job.CompletedAtUtc = now;
                job.CancellationRequestedAtUtc = now;
                job.CancellationRequestedByUserId = actor.UserId;
                transitionReason = "review.cancelled";
                break;

            default:
                throw new InvalidOperationException("Validated human-review disposition is unsupported.");
        }

        job.ConcurrencyToken = Guid.NewGuid();
        await ArtimationJobTenantService.AddTransitionAsync(
            db, job, request.AttemptId, previousState, job.State,
            transitionReason, actor.UserId, runnerInstanceId: null,
            now, cancellationToken);

        await SaveMutationAsync(db, "review.decision", cancellationToken);

        return new ArtimationHumanReviewDispositionResult(
            requestSnapshot, decisionSnapshot,
            ArtimationJobTenantService.State(job), false);
    }

    private static async Task<ArtimationHumanReviewReadItem> ReadItemAsync(
        TenantDbContext db,
        ActiveSecurityContext current,
        Guid targetOrganizationId,
        ArtimationHumanReviewRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            ArtimationHumanReviewRecords.Validate(request);
            _ = ArtimationHumanReviewAuthority.Require(
                current,
                targetOrganizationId,
                request.AssessmentId,
                ArtyPermissions.Artimation.HumanReview.View);
        }
        catch (UnauthorizedAccessException exception)
        {
            throw Forbidden("review.permission_denied", exception.Message);
        }
        catch (InvalidOperationException)
        {
            throw Conflict(
                "review.request.integrity",
                "Persisted human-review request integrity validation failed.");
        }

        var decision =
            await db.ArtimationHumanReviewDecisions
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.RequestId == request.Id &&
                        value.TargetOrganizationId == targetOrganizationId,
                    cancellationToken);

        ArtimationHumanReviewDecisionSnapshot? decisionSnapshot = null;
        if (decision is not null)
        {
            try
            {
                ArtimationHumanReviewRecords.Validate(decision);
                decisionSnapshot =
                    ArtimationHumanReviewRecords.Snapshot(decision);
            }
            catch (InvalidOperationException)
            {
                throw Conflict(
                    "review.decision.integrity",
                    "Persisted human-review decision integrity validation failed.");
            }
        }

        var job =
            await db.ArtimationJobs
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id == request.JobId &&
                        value.TargetOrganizationId == targetOrganizationId,
                    cancellationToken)
            ?? throw NotFound();

        if (job.ExecutionId != request.ExecutionId ||
            job.AssessmentId != request.AssessmentId ||
            job.ExecutablePlanFingerprint != request.ExecutablePlanFingerprint ||
            job.RuntimeContextFingerprint != request.RuntimeContextFingerprint)
            throw Conflict(
                "review.job_integrity",
                "The human-review request no longer matches its immutable job pins.");

        return new ArtimationHumanReviewReadItem(
            ArtimationHumanReviewRecords.Snapshot(request),
            decisionSnapshot,
            ArtimationJobTenantService.State(job),
            decisionSnapshot is null);
    }

    private static async Task<int> PendingRequestCountAsync(
        TenantDbContext db,
        Guid jobId,
        CancellationToken cancellationToken)
    {
        var requests = await db.ArtimationHumanReviewRequests.AsNoTracking()
            .Where(value => value.JobId == jobId)
            .Select(value => value.Id)
            .ToArrayAsync(cancellationToken);
        if (requests.Length == 0)
            return 0;
        var decided = await db.ArtimationHumanReviewDecisions.AsNoTracking()
            .Where(value => value.JobId == jobId)
            .Select(value => value.RequestId)
            .ToArrayAsync(cancellationToken);
        var set = decided.ToHashSet();
        return requests.Count(value => !set.Contains(value));
    }

    private static bool EquivalentReviews(
        IReadOnlyList<ArtimationScheduledReview> left,
        IReadOnlyList<ArtimationScheduledReview> right)
    {
        var a = left.OrderBy(value => value.FramePath, StringComparer.Ordinal)
            .ThenBy(value => value.NodeId, StringComparer.Ordinal).ToArray();
        var b = right.OrderBy(value => value.FramePath, StringComparer.Ordinal)
            .ThenBy(value => value.NodeId, StringComparer.Ordinal).ToArray();
        if (a.Length != b.Length) return false;
        for (var i = 0; i < a.Length; i++)
            if (a[i] != b[i]) return false;
        return true;
    }

    private static async Task SaveMutationAsync(
        TenantDbContext db,
        string operation,
        CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            throw Conflict(operation + ".concurrency",
                "Human-review orchestration state changed concurrently.");
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            throw Conflict(operation + ".persistence_conflict",
                "Human-review orchestration conflicts with an existing immutable record.");
        }
    }

    private static void RequireCleanUnitOfWork(TenantDbContext db)
    {
        if (db.ChangeTracker.HasChanges())
            throw new InvalidOperationException(
                "Human-review runtime operations require a clean dedicated unit of work.");
        if (System.Transactions.Transaction.Current is not null ||
            db.Database.CurrentTransaction is not null ||
            db.Database.AutoTransactionBehavior == AutoTransactionBehavior.Never)
            throw new InvalidOperationException(
                "Human-review runtime mutations require their own committed SaveChanges transaction.");
    }

    private DateTime CanonicalNow =>
        ArtimationHumanReviewRules.NormalizeTimestamp(_clock.GetUtcNow().UtcDateTime);

    private static ArtimationJobTenantException BadRequest(string code, string message) =>
        new(StatusCodes.Status400BadRequest, code, message);
    private static ArtimationJobTenantException Forbidden(string code, string message) =>
        new(StatusCodes.Status403Forbidden, "artimation.workflow.execution." + code, message);
    private static ArtimationJobTenantException Conflict(string code, string message) =>
        new(StatusCodes.Status409Conflict, "artimation.workflow.execution." + code, message);
    private static ArtimationJobTenantException NotFound() =>
        new(StatusCodes.Status404NotFound, "artimation.workflow.execution.review.not_found",
            "The human-review request was not found in the active target context.");
}