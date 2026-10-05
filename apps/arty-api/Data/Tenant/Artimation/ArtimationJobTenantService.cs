using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed class ArtimationJobTenantService
{
    private readonly IArtimationConnectionExecutionAuthority _connectionAuthority;

    public ArtimationJobTenantService()
        : this(ArtimationConnectionExecutionAuthorityUnavailable.Instance)
    {
    }

    public ArtimationJobTenantService(
        IArtimationConnectionExecutionAuthority connectionAuthority)
    {
        _connectionAuthority = connectionAuthority ??
            throw new ArgumentNullException(nameof(connectionAuthority));
    }
    public Task<ArtimationJobState> CreateAsync(
        TenantDbContext db, Guid targetOrganizationId, CreateArtimationJobCommand command,
        CancellationToken cancellationToken = default) =>
        CreateCoreAsync(db, targetOrganizationId, command, null, null, cancellationToken);

    internal Task<ArtimationJobState> StageCreateAsync(
        TenantDbContext db, Guid targetOrganizationId, CreateArtimationJobCommand command,
        ArtimationExecutionBinding verifiedBinding, ArtimationConnectionAuthorityLease authority,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(verifiedBinding);
        ArgumentNullException.ThrowIfNull(authority);
        return CreateCoreAsync(db, targetOrganizationId, command, verifiedBinding, authority, cancellationToken);
    }

    private async Task<ArtimationJobState> CreateCoreAsync(
        TenantDbContext db, Guid targetOrganizationId, CreateArtimationJobCommand command,
        ArtimationExecutionBinding? stagedBinding, ArtimationConnectionAuthorityLease? admittedAuthority,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(command);

        ArtimationGovernanceRules
            .ValidateExecutionActor(
                command.Actor,
                targetOrganizationId);

        var binding =
            stagedBinding ?? await db.ArtimationExecutionBindings
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            command.ExecutionBindingId,
                    cancellationToken);

        if (binding is null)
        {
            throw new ArtimationJobTenantException(
                StatusCodes.Status404NotFound,
                "artimation.job.binding.not_found",
                "Artimation execution binding was not found.");
        }

        if (command.AssessmentScopeId.HasValue && binding.AssessmentId != command.AssessmentScopeId)
            throw new ArtimationJobTenantException(StatusCodes.Status404NotFound,
                "artimation.job.binding.not_found", "Artimation execution binding was not found in the active Assessment.");
        ValidateBindingActor(
            binding,
            command.Actor,
            targetOrganizationId);

        var connectionVersion =
            await db.ArtimationConnectionVersions
                .AsNoTracking()
                .Include(value => value.Connection)
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            binding.ConnectionVersionId &&
                        value.ArtimationConnectionId ==
                            binding.ConnectionId,
                    cancellationToken);

        if (
            connectionVersion is null ||
            connectionVersion.Connection
                .TargetOrganizationId !=
                    targetOrganizationId ||
            !string.Equals(
                connectionVersion.Connection.Status,
                ArtimationConnectionStatuses.Active,
                StringComparison.Ordinal) ||
            connectionVersion.Connection
                .CurrentPublishedVersionNumber !=
                    connectionVersion.VersionNumber ||
            !string.Equals(
                connectionVersion.Fingerprint,
                binding.ConnectionFingerprint,
                StringComparison.Ordinal))
        {
            throw new ArtimationJobTenantException(
                StatusCodes.Status409Conflict,
                "artimation.job.connection.stale",
                "The bound Artimation Connection is no longer current and active.");
        }

        await using var ownedAuthority = admittedAuthority is null
            ? await _connectionAuthority.AcquireAsync(db, targetOrganizationId, binding.ConnectionId,
                binding.ConnectionVersionId, binding.ConnectionFingerprint, cancellationToken)
            : null;
        var connectionAuthority = admittedAuthority ?? ownedAuthority!;
        var verified = connectionAuthority.State.Descriptor;
        if (binding.Id != command.ExecutionBindingId || connectionAuthority.IsDisposed || connectionAuthority.IsCommitted ||
            verified.TargetOrganizationId != targetOrganizationId || verified.ConnectionId != binding.ConnectionId ||
            verified.ConnectionVersionId != binding.ConnectionVersionId || verified.Fingerprint != binding.ConnectionFingerprint ||
            verified.ServiceType != binding.ServiceType)
            throw new ArtimationPolicyException("artimation.job.authority_mismatch",
                "The Connection authority does not match the exact staged job.");

        ArtimationJobPolicy policy;

        string idempotencyKey;

        try
        {
            idempotencyKey =
                ArtimationOrchestrationRules
                    .NormalizeIdempotencyKey(
                        command.IdempotencyKey);

            policy =
                ArtimationOrchestrationRules
                    .NormalizePolicy(
                        binding.RunnerType,
                        command.MaxAttempts,
                        command.RetryBaseDelaySeconds,
                        command.TimeoutSeconds);
        }
        catch (
            ArgumentException exception)
        {
            throw new ArtimationJobTenantException(
                StatusCodes.Status400BadRequest,
                "artimation.job.request.invalid",
                exception.Message);
        }

        var executablePlan =
            RequireExecutablePlan(
                binding);

        var runtimeContext =
            ResolveRuntimeContext(
                executablePlan,
                command);

        var existingByKey =
            await db.ArtimationJobs
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.IdempotencyKey ==
                            idempotencyKey,
                    cancellationToken);

        if (existingByKey is not null)
        {
            if (
                existingByKey.ExecutionBindingId ==
                    binding.Id &&
                existingByKey.MaxAttempts ==
                    policy.MaxAttempts &&
                existingByKey.RetryBaseDelaySeconds ==
                    policy.RetryBaseDelaySeconds &&
                existingByKey.TimeoutSeconds ==
                    policy.TimeoutSeconds &&
                string.Equals(
                    existingByKey.RuntimeContextFingerprint,
                    runtimeContext
                        ?.RuntimeContextFingerprint,
                    StringComparison.Ordinal))
            {
                if (admittedAuthority is null) await connectionAuthority.CommitAsync(cancellationToken);
                return State(existingByKey);
            }

            throw new ArtimationJobTenantException(
                StatusCodes.Status409Conflict,
                "artimation.job.idempotency.conflict",
                "The Artimation idempotency key already identifies a different immutable job request.");
        }

        var existingForBinding =
            await db.ArtimationJobs
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.ExecutionBindingId ==
                            binding.Id,
                    cancellationToken);

        if (existingForBinding is not null)
        {
            throw new ArtimationJobTenantException(
                StatusCodes.Status409Conflict,
                "artimation.job.binding.already_queued",
                "The execution binding is already associated with an Artimation job.");
        }

        var now =
            DateTime.UtcNow;

        var job =
            new ArtimationJob
            {
                ExecutionBindingId =
                    binding.Id,
                ExecutionId =
                    binding.ExecutionId,
                CorrelationId =
                    binding.CorrelationId,
                TargetOrganizationId =
                    binding.TargetOrganizationId,
                AssessmentId =
                    binding.AssessmentId,
                IdempotencyKey =
                    idempotencyKey,
                BindingFingerprint =
                    binding.BindingFingerprint,
                                ExecutablePlanSchemaVersion =
                    executablePlan.PlanSchemaVersion,
                ExecutablePlanJson =
                    binding.ExecutablePlanJson,
                ExecutablePlanFingerprint =
                    executablePlan.Fingerprint,
                WorkflowCompatibilityMode =
                    executablePlan.CompatibilityMode,
                SchedulingContractVersion =
                    runtimeContext
                        ?.SchedulingContractVersion,
                SchedulingLimitsJson =
                    runtimeContext
                        ?.SchedulingLimitsJson,
                InitialVariablesJson =
                    runtimeContext
                        ?.InitialVariablesJson,
                ExecutionContractFingerprint =
                    runtimeContext
                        ?.ExecutionContractFingerprint,
                RuntimeContextFingerprint =
                    runtimeContext
                        ?.RuntimeContextFingerprint,
                RunnerType =
                    binding.RunnerType,
                CloudEnvironment =
                    binding.CloudEnvironment,
                State =
                    ArtimationJobStates.Queued,
                MaxAttempts =
                    policy.MaxAttempts,
                AttemptCount =
                    0,
                RetryBaseDelaySeconds =
                    policy.RetryBaseDelaySeconds,
                TimeoutSeconds =
                    policy.TimeoutSeconds,
                NextAttemptAtUtc =
                    now,
                CreatedAtUtc =
                    now,
                QueuedAtUtc =
                    now,
                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.ArtimationJobs.Add(job);
        foreach (var node in executablePlan.Nodes)
        {
            db.ArtimationJobNodeStates.Add(
                new ArtimationJobNodeState
                {
                    JobId =
                        job.Id,
                    NodeId =
                        node.Id,
                    NodeType =
                        node.Type,
                    State =
                        string.Equals(
                            node.Id,
                            executablePlan.EntryNodeId,
                            StringComparison.Ordinal)
                            ? ArtimationWorkflowNodeStates.Ready
                            : ArtimationWorkflowNodeStates.Pending,
                    ExecutionCount =
                        0,
                    RetryCount =
                        0,
                    IterationCount =
                        0,
                    CheckpointJson =
                        "{}",
                    CreatedAtUtc =
                        now,
                    UpdatedAtUtc =
                        now,
                    ConcurrencyToken =
                        Guid.NewGuid()
                });
        }

        db.ArtimationJobTransitions.Add(
            new ArtimationJobTransition
            {
                JobId =
                    job.Id,
                SequenceNumber =
                    1,
                FromState =
                    null,
                ToState =
                    ArtimationJobStates.Queued,
                ReasonCode =
                    "job.queued",
                UserId =
                    command.Actor.UserId,
                OccurredAtUtc =
                    now
            });

        if (admittedAuthority is null)
        {
            await SaveAsync(db, cancellationToken);
            await connectionAuthority.CommitAsync(cancellationToken);
        }

        return State(job);
    }

    public async Task<IReadOnlyList<ArtimationJobState>>
        ListAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            ArtimationActorContext actor,
            int take,
            CancellationToken cancellationToken = default,
            Guid? assessmentScopeId = null)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(actor);

        ArtimationGovernanceRules
            .ValidateExecutionActor(
                actor,
                targetOrganizationId);

        var boundedTake =
            Math.Clamp(
                take <= 0
                    ? 50
                    : take,
                1,
                200);

        return await db.ArtimationJobs
            .AsNoTracking()
            .Where(
                value =>
                    value.TargetOrganizationId ==
                        targetOrganizationId && (!assessmentScopeId.HasValue || value.AssessmentId == assessmentScopeId))
            .OrderByDescending(
                value => value.CreatedAtUtc)
            .Take(boundedTake)
            .Select(
                value =>
                    new ArtimationJobState(
                        value.Id,
                        value.ExecutionBindingId,
                        value.ExecutionId,
                        value.CorrelationId,
                        value.TargetOrganizationId,
                        value.AssessmentId,
                        value.IdempotencyKey,
                        value.RunnerType,
                        value.CloudEnvironment,
                        value.State,
                        value.MaxAttempts,
                        value.AttemptCount,
                        value.RetryBaseDelaySeconds,
                        value.TimeoutSeconds,
                        value.NextAttemptAtUtc,
                        value.CancellationRequestedAtUtc
                            .HasValue,
                        value.CreatedAtUtc,
                        value.QueuedAtUtc,
                        value.StartedAtUtc,
                        value.CompletedAtUtc,
                        value.ConcurrencyToken))
            .ToArrayAsync(
                cancellationToken);
    }

    public async Task<ArtimationJobState>
        GetAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid jobId,
            ArtimationActorContext actor,
            CancellationToken cancellationToken = default,
            Guid? assessmentScopeId = null, bool includeArtifactOrigin = false)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(actor);

        ArtimationGovernanceRules
            .ValidateExecutionActor(
                actor,
                targetOrganizationId);

        var job =
            await db.ArtimationJobs
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id == jobId &&
                        value.TargetOrganizationId ==
                            targetOrganizationId && (!assessmentScopeId.HasValue || value.AssessmentId == assessmentScopeId),
                    cancellationToken);

        if (job is null) throw new ArtimationJobTenantException(StatusCodes.Status404NotFound, "artimation.job.not_found", "Artimation job was not found.");
        var state = State(job);
        if (!includeArtifactOrigin) return state;
        var origin = await (from o in db.Set<ArtifactArtimationOrigin>().AsNoTracking()
            join b in db.ArtimationExecutionBindings.AsNoTracking() on o.ArtifactDefinitionId equals b.ArtifactDefinitionId
            where b.Id == job.ExecutionBindingId && b.TargetOrganizationId == targetOrganizationId && o.TargetOrganizationId == targetOrganizationId
            select (Guid?)o.ArtifactId).SingleOrDefaultAsync(cancellationToken);
        return state with { OriginArtifactId = origin };
    }
    public async Task<ArtimationJobState>
        CancelAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            CancelArtimationJobCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(command);

        ArtimationGovernanceRules
            .ValidateExecutionActor(
                command.Actor,
                targetOrganizationId);

        var job =
            await db.ArtimationJobs
                .SingleOrDefaultAsync(
                    value =>
                        value.Id == command.JobId &&
                        value.TargetOrganizationId ==
                            targetOrganizationId && (!command.AssessmentScopeId.HasValue || value.AssessmentId == command.AssessmentScopeId),
                    cancellationToken);

        if (job is null)
        {
            throw new ArtimationJobTenantException(
                StatusCodes.Status404NotFound,
                "artimation.job.not_found",
                "Artimation job was not found.");
        }

        if (
            string.Equals(
                job.State,
                ArtimationJobStates.ReviewPending,
                StringComparison.Ordinal))
        {
            throw new ArtimationJobTenantException(
                StatusCodes.Status409Conflict,
                "artimation.job.review_pending_requires_review_cancel",
                "A ReviewPending Artimation job must be cancelled through its governed human-review disposition.");
        }

        if (
            ArtimationJobStates.IsTerminal(
                job.State))
        {
            return State(job);
        }

        if (
            command.ExpectedConcurrencyToken ==
                Guid.Empty ||
            command.ExpectedConcurrencyToken !=
                job.ConcurrencyToken)
        {
            throw new ArtimationJobTenantException(
                StatusCodes.Status409Conflict,
                "artimation.job.concurrency",
                "Artimation job changed before the cancellation request was applied.");
        }

        if (
            job.CancellationRequestedAtUtc
                .HasValue)
        {
            return State(job);
        }

        var now =
            DateTime.UtcNow;

        job.CancellationRequestedAtUtc =
            now;

        job.CancellationRequestedByUserId =
            command.Actor.UserId;

        var previousState =
            job.State;

        if (
            string.Equals(
                job.State,
                ArtimationJobStates.Queued,
                StringComparison.Ordinal))
        {
            job.State =
                ArtimationJobStates.Cancelled;

            job.CompletedAtUtc =
                now;

            job.NextAttemptAtUtc =
                null;
        }

        job.ConcurrencyToken =
            Guid.NewGuid();

        await AddTransitionAsync(
            db,
            job,
            attemptId: null,
            fromState:
                previousState,
            toState:
                job.State,
            reasonCode:
                string.Equals(
                    job.State,
                    ArtimationJobStates.Cancelled,
                    StringComparison.Ordinal)
                    ? "job.cancelled.before_dispatch"
                    : "job.cancellation.requested",
            userId:
                command.Actor.UserId,
            runnerInstanceId:
                null,
            now,
            cancellationToken);

        await SaveAsync(
            db,
            cancellationToken);

        return State(job);
    }

    internal static async Task AddTransitionAsync(
        TenantDbContext db,
        ArtimationJob job,
        Guid? attemptId,
        string? fromState,
        string toState,
        string reasonCode,
        Guid? userId,
        Guid? runnerInstanceId,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var persistedSequence =
            await db.ArtimationJobTransitions
                .AsNoTracking()
                .Where(
                    value =>
                        value.JobId ==
                            job.Id)
                .OrderByDescending(
                    value =>
                        value.SequenceNumber)
                .Select(
                    value =>
                        (int?)
                        value.SequenceNumber)
                .FirstOrDefaultAsync(
                    cancellationToken) ??
            0;

        var trackedSequence =
            db.ChangeTracker
                .Entries<ArtimationJobTransition>()
                .Where(
                    entry =>
                        entry.State ==
                            EntityState.Added &&
                        entry.Entity.JobId ==
                            job.Id)
                .Select(
                    entry =>
                        entry.Entity.SequenceNumber)
                .DefaultIfEmpty(0)
                .Max();

        var next =
            Math.Max(
                persistedSequence,
                trackedSequence) +
            1;

        db.ArtimationJobTransitions.Add(
            new ArtimationJobTransition
            {
                JobId =
                    job.Id,
                AttemptId =
                    attemptId,
                SequenceNumber =
                    next,
                FromState =
                    fromState,
                ToState =
                    toState,
                ReasonCode =
                    reasonCode,
                UserId =
                    userId,
                RunnerInstanceId =
                    runnerInstanceId,
                OccurredAtUtc =
                    nowUtc
            });
    }

    private static ArtimationExecutablePlan
        RequireExecutablePlan(
            ArtimationExecutionBinding binding)
    {
        if (
            !binding.ExecutablePlanSchemaVersion.HasValue ||
            string.IsNullOrWhiteSpace(
                binding.ExecutablePlanJson) ||
            string.IsNullOrWhiteSpace(
                binding.ExecutablePlanFingerprint) ||
            string.IsNullOrWhiteSpace(
                binding.WorkflowCompatibilityMode))
        {
            throw new ArtimationJobTenantException(
                StatusCodes.Status409Conflict,
                "artimation.job.plan.required",
                "Execution binding does not contain a validated executable plan.");
        }

        ArtimationExecutablePlan executablePlan;

        try
        {
            executablePlan =
                ArtimationWorkflowCompiler
                    .ValidateCompiledPlan(
                        binding.ExecutablePlanJson,
                        binding.ExecutablePlanFingerprint,
                        binding.RunnerType,
                        binding.ServiceType);
        }
        catch (
            ArtimationValidationException exception)
        {
            throw new ArtimationJobTenantException(
                StatusCodes.Status409Conflict,
                "artimation.job.plan.invalid",
                exception.Message);
        }

        if (
            binding.ExecutablePlanSchemaVersion !=
                executablePlan.PlanSchemaVersion ||
            !string.Equals(
                binding.WorkflowCompatibilityMode,
                executablePlan.CompatibilityMode,
                StringComparison.Ordinal))
        {
            throw new ArtimationJobTenantException(
                StatusCodes.Status409Conflict,
                "artimation.job.plan.metadata_mismatch",
                "Execution binding executable-plan metadata does not match the verified plan.");
        }

        return executablePlan;
    }

    internal static ArtimationPinnedRuntimeContext?
        ResolveRuntimeContext(
            ArtimationExecutablePlan executablePlan,
            CreateArtimationJobCommand command)
    {
        if (
            !string.Equals(
                executablePlan.CompatibilityMode,
                ArtimationWorkflowCompatibilityModes.TypedGraph,
                StringComparison.Ordinal))
        {
            string variablesJson;

            try
            {
                variablesJson =
                    string.IsNullOrWhiteSpace(
                        command.InitialVariablesJson)
                        ? "{}"
                        : ArtimationFingerprint.CanonicalizeJson(
                            command.InitialVariablesJson);
            }
            catch (Exception exception)
                when (
                    exception is
                        System.Text.Json.JsonException or
                        ArgumentException)
            {
                throw new ArtimationJobTenantException(
                    StatusCodes.Status400BadRequest,
                    "artimation.job.runtime_context.invalid",
                    "Initial scheduling variables must contain valid JSON.");
            }

            if (
                command.SchedulingLimits is not null ||
                !string.Equals(
                    variablesJson,
                    "{}",
                    StringComparison.Ordinal))
            {
                throw new ArtimationJobTenantException(
                    StatusCodes.Status400BadRequest,
                    "artimation.job.runtime_context.legacy",
                    "Legacy Artimation jobs do not accept typed scheduling variables or limits.");
            }

            return null;
        }

        try
        {
            return ArtimationRuntimeContextRules
                .Pin(
                    executablePlan,
                    command.InitialVariablesJson,
                    command.SchedulingLimits);
        }
        catch (
            Exception exception)
            when (
                exception is
                    ArtimationValidationException or
                    ArgumentException or
                    InvalidOperationException)
        {
            throw new ArtimationJobTenantException(
                StatusCodes.Status400BadRequest,
                "artimation.job.runtime_context.invalid",
                exception.Message);
        }
    }

    private static void ValidateBindingActor(
        ArtimationExecutionBinding binding,
        ArtimationActorContext actor,
        Guid targetOrganizationId)
    {
        if (
            binding.TargetOrganizationId !=
                targetOrganizationId ||
            binding.RequestedByUserId !=
                actor.UserId ||
            binding.ActorOrganizationId !=
                actor.ActorOrganizationId ||
            !string.Equals(
                binding.AccessPath,
                actor.AccessPath,
                StringComparison.Ordinal) ||
            !string.Equals(
                binding.Designation,
                actor.Designation,
                StringComparison.Ordinal) ||
            binding.AccessGrantId !=
                actor.AccessGrantId)
        {
            throw new ArtimationJobTenantException(
                StatusCodes.Status403Forbidden,
                "artimation.job.binding_context_mismatch",
                "The immutable execution binding does not belong to the active Actor/Target security context.");
        }
    }

    private static async Task SaveAsync(
        TenantDbContext db,
        CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ArtimationJobTenantException(
                StatusCodes.Status409Conflict,
                "artimation.job.concurrency",
                "Artimation orchestration state changed concurrently.");
        }
        catch (DbUpdateException)
        {
            throw new ArtimationJobTenantException(
                StatusCodes.Status409Conflict,
                "artimation.job.persistence_conflict",
                "Artimation orchestration state conflicts with an existing immutable job record.");
        }
    }

    internal static ArtimationJobState State(
        ArtimationJob job)
    {
        return new ArtimationJobState(
            job.Id,
            job.ExecutionBindingId,
            job.ExecutionId,
            job.CorrelationId,
            job.TargetOrganizationId,
            job.AssessmentId,
            job.IdempotencyKey,
            job.RunnerType,
            job.CloudEnvironment,
            job.State,
            job.MaxAttempts,
            job.AttemptCount,
            job.RetryBaseDelaySeconds,
            job.TimeoutSeconds,
            job.NextAttemptAtUtc,
            job.CancellationRequestedAtUtc.HasValue,
            job.CreatedAtUtc,
            job.QueuedAtUtc,
            job.StartedAtUtc,
            job.CompletedAtUtc,
            job.ConcurrencyToken);
    }
}