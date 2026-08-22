using Arty.Api.Data;
using Arty.Api.Data.Authority;
using Arty.Api.Data.Entities;
using Arty.Application.Deployment;
using Arty.Application.ProviderOperations;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Authority;

public sealed class ProviderOperationsException
    : Exception
{
    public ProviderOperationsException(
        int statusCode,
        string code,
        string message)
        : base(message)
    {
        StatusCode = statusCode;
        Code = code;
    }

    public int StatusCode { get; }

    public string Code { get; }
}

public sealed class ProviderOperationsAuthorityService
{
    private readonly ArtyDbContext _db;

    private readonly ICurrentSecurityContext
        _securityContext;

    private readonly OrganizationDataAuthorityResolver
        _authorityResolver;

    public ProviderOperationsAuthorityService(
        ArtyDbContext db,
        ICurrentSecurityContext securityContext,
        OrganizationDataAuthorityResolver
            authorityResolver)
    {
        _db =
            db;

        _securityContext =
            securityContext;

        _authorityResolver =
            authorityResolver;
    }

    public async Task<OrganizationAuthoritySummary>
        GetAuthorityAsync(
            Guid organizationId,
            CancellationToken cancellationToken = default)
    {
        _ =
            await RequireContextAsync(
                organizationId,
                ArtyPermissions.ProviderOperations.View,
                cancellationToken);

        var state =
            await RequireAuthorityStateAsync(
                organizationId,
                cancellationToken);

        return await BuildAuthoritySummaryAsync(
            state,
            cancellationToken);
    }

    public async Task<
        IReadOnlyList<
            OrganizationAuthorityTransitionSummary>>
        ListTransitionsAsync(
            Guid organizationId,
            CancellationToken cancellationToken = default)
    {
        _ =
            await RequireContextAsync(
                organizationId,
                ArtyPermissions.ProviderOperations.View,
                cancellationToken);

        return await _db
            .OrganizationAuthorityTransitions
            .AsNoTracking()
            .Where(
                value =>
                    value.OrganizationId ==
                        organizationId)
            .OrderByDescending(
                value =>
                    value.RequestedAtUtc)
            .Select(
                value =>
                    ToTransitionSummary(
                        value))
            .ToListAsync(
                cancellationToken);
    }

    public async Task<OrganizationDataInstanceSummary>
        RegisterReplicaAsync(
            Guid organizationId,
            RegisterOrganizationReplicaRequest request,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            request);

        var current =
            await RequireContextAsync(
                organizationId,
                ArtyPermissions.ProviderOperations.Manage,
                cancellationToken);

        RequireIdempotencyKey(
            request.IdempotencyKey);

        var state =
            await RequireAuthorityStateAsync(
                organizationId,
                cancellationToken);

        RequireStable(
            state);

        var existing =
            await _db.OrganizationDataInstances
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.OrganizationId ==
                            organizationId &&
                        value.RegistrationIdempotencyKey ==
                            request.IdempotencyKey,
                    cancellationToken);

        var hostingModel =
            NormalizeHostingForRegistration(
                current,
                request);

        var serverHost =
            Step181ProviderOperationsRules
                .RequireServerHost(
                    request.ServerHost);

        var databaseName =
            Step181ProviderOperationsRules
                .RequireDatabaseName(
                    request.DatabaseName);

        var storageBindingKey =
            Step181ProviderOperationsRules
                .RequireStorageBindingKey(
                    request.StorageBindingKey);

        var databaseCredentialReference =
            Step182DeploymentRules
                .NormalizeOptionalSecretReference(
                    request.DatabaseCredentialReference);

        if (
            !string.Equals(
                hostingModel,
                OrganizationDataHostingModels.Hosted,
                StringComparison.Ordinal) &&
            string.IsNullOrWhiteSpace(
                databaseCredentialReference))
        {
            throw BadRequest(
                "authority.database_credential_reference_required",
                "Externally hosted Organization data instances require a database secret reference.");
        }

        if (existing is not null)
        {
            if (
                !string.Equals(
                    existing.HostingModel,
                    hostingModel,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    existing.ServerHost,
                    serverHost,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    existing.DatabaseName,
                    databaseName,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    existing.DatabaseCredentialReference,
                    databaseCredentialReference,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    existing.StorageBindingKey,
                    storageBindingKey,
                    StringComparison.Ordinal) ||
                existing.ProviderOrganizationId !=
                    request.ProviderOrganizationId)
            {
                throw Conflict(
                    "replica.idempotency_conflict",
                    "Replica registration idempotency key is already bound to a different request.");
            }

            return ToInstanceSummary(
                existing);
        }

        var source =
            await RequireInstanceAsync(
                organizationId,
                state.CurrentInstanceId,
                tracking: false,
                cancellationToken);

        if (
            !string.Equals(
                source.StorageBindingKey,
                storageBindingKey,
                StringComparison.Ordinal))
        {
            await RequireValidatedStorageBindingAsync(
                organizationId,
                storageBindingKey,
                cancellationToken);
        }

        var duplicatePhysical =
            await _db.OrganizationDataInstances
                .AsNoTracking()
                .AnyAsync(
                    value =>
                        value.OrganizationId ==
                            organizationId &&
                        value.ServerHost ==
                            serverHost &&
                        value.DatabaseName ==
                            databaseName,
                    cancellationToken);

        if (duplicatePhysical)
        {
            throw Conflict(
                "replica.physical_duplicate",
                "The physical Organization data instance is already registered.");
        }

        var now =
            DateTime.UtcNow;

        var instance =
            new OrganizationDataInstance
            {
                OrganizationId =
                    organizationId,

                RegistrationIdempotencyKey =
                    request.IdempotencyKey,

                ProviderOrganizationId =
                    request.ProviderOrganizationId,

                HostingModel =
                    hostingModel,

                Purpose =
                    OrganizationDataInstancePurposes.Replica,

                LifecycleState =
                    OrganizationDataInstanceLifecycleStates.Syncing,

                ServerHost =
                    serverHost,

                DatabaseName =
                    databaseName,

                DatabaseCredentialReference =
                    databaseCredentialReference,

                StorageBindingKey =
                    storageBindingKey,

                SourceInstanceId =
                    state.CurrentInstanceId,

                RegisteredByUserId =
                    current.UserId,

                RegisteredByActorOrganizationId =
                    current.ActorOrganizationId,

                RegisteredAccessPath =
                    current.AccessPath.ToString(),

                RegisteredAccessGrantId =
                    current.AccessGrantId,

                CreatedAtUtc =
                    now,

                UpdatedAtUtc =
                    now
            };

        _db.OrganizationDataInstances.Add(
            instance);

        await SaveChangesAsync(
            cancellationToken);

        return ToInstanceSummary(
            instance);
    }

    public async Task<OrganizationReplicaCheckpointSummary>
        ReportReplicaCheckpointAsync(
            Guid organizationId,
            Guid replicaInstanceId,
            ReportOrganizationReplicaCheckpointRequest
                request,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            request);

        var current =
            await RequireContextAsync(
                organizationId,
                ArtyPermissions.Replica.Manage,
                cancellationToken);

        RequireIdempotencyKey(
            request.IdempotencyKey);

        var state =
            await RequireAuthorityStateAsync(
                organizationId,
                cancellationToken);

        if (
            state.AuthorityEpoch !=
                request.ExpectedAuthorityEpoch)
        {
            throw Conflict(
                "replica.authority_epoch_conflict",
                "Replica checkpoint authority epoch is stale.");
        }

        var existing =
            await _db.OrganizationReplicaCheckpoints
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.OrganizationId ==
                            organizationId &&
                        value.ReplicaInstanceId ==
                            replicaInstanceId &&
                        value.IdempotencyKey ==
                            request.IdempotencyKey,
                    cancellationToken);

        var sourceFingerprint =
            Step181ProviderOperationsRules
                .RequireFingerprint(
                    request.SourceFingerprint);

        var replicaFingerprint =
            Step181ProviderOperationsRules
                .RequireFingerprint(
                    request.ReplicaFingerprint);

        var replicaStatus =
            Step181ProviderOperationsRules
                .ClassifyReplica(
                    request.SourceSequence,
                    request.ReplicaSequence,
                    sourceFingerprint,
                    replicaFingerprint);

        if (existing is not null)
        {
            if (
                existing.AuthorityEpoch !=
                    request.ExpectedAuthorityEpoch ||
                existing.SourceSequence !=
                    request.SourceSequence ||
                existing.ReplicaSequence !=
                    request.ReplicaSequence ||
                !string.Equals(
                    existing.SourceFingerprint,
                    sourceFingerprint,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    existing.ReplicaFingerprint,
                    replicaFingerprint,
                    StringComparison.Ordinal))
            {
                throw Conflict(
                    "replica.checkpoint_idempotency_conflict",
                    "Replica checkpoint idempotency key is already bound to different state.");
            }

            return ToCheckpointSummary(
                existing);
        }

        var replica =
            await RequireInstanceAsync(
                organizationId,
                replicaInstanceId,
                tracking: true,
                cancellationToken);

        if (
            replica.Id ==
                state.CurrentInstanceId ||
            !string.Equals(
                replica.Purpose,
                OrganizationDataInstancePurposes.Replica,
                StringComparison.Ordinal) ||
            replica.SourceInstanceId !=
                state.CurrentInstanceId)
        {
            throw Conflict(
                "replica.source_binding_invalid",
                "Replica is not bound to the current authoritative instance.");
        }

        var source =
            await RequireInstanceAsync(
                organizationId,
                state.CurrentInstanceId,
                tracking: false,
                cancellationToken);

        if (
            !string.Equals(
                replica.StorageBindingKey,
                source.StorageBindingKey,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "replica.storage_boundary_mismatch",
                "Replica storage boundary does not match the current authority.");
        }

        var now =
            DateTime.UtcNow;

        var checkpoint =
            new OrganizationReplicaCheckpoint
            {
                OrganizationId =
                    organizationId,

                IdempotencyKey =
                    request.IdempotencyKey,

                SourceAuthorityInstanceId =
                    state.CurrentInstanceId,

                ReplicaInstanceId =
                    replica.Id,

                AuthorityEpoch =
                    state.AuthorityEpoch,

                SourceSequence =
                    request.SourceSequence,

                ReplicaSequence =
                    request.ReplicaSequence,

                SourceFingerprint =
                    sourceFingerprint,

                ReplicaFingerprint =
                    replicaFingerprint,

                Status =
                    replicaStatus,

                ReportedByUserId =
                    current.UserId,

                ActorOrganizationId =
                    current.ActorOrganizationId,

                AccessPath =
                    current.AccessPath.ToString(),

                AccessGrantId =
                    current.AccessGrantId,

                ObservedAtUtc =
                    now
            };

        _db.OrganizationReplicaCheckpoints.Add(
            checkpoint);

        replica.LifecycleState =
            replicaStatus switch
            {
                OrganizationReplicaStatuses.Healthy =>
                    OrganizationDataInstanceLifecycleStates.Ready,

                OrganizationReplicaStatuses.Lagging =>
                    OrganizationDataInstanceLifecycleStates.Syncing,

                _ =>
                    OrganizationDataInstanceLifecycleStates.Stale
            };

        replica.UpdatedAtUtc =
            now;

        replica.ConcurrencyToken =
            Guid.NewGuid();

        if (
            string.Equals(
                replicaStatus,
                OrganizationReplicaStatuses.Diverged,
                StringComparison.Ordinal) &&
            state.PendingTransitionId.HasValue)
        {
            var transition =
                await _db
                    .OrganizationAuthorityTransitions
                    .SingleOrDefaultAsync(
                        value =>
                            value.Id ==
                                state.PendingTransitionId.Value &&
                            value.OrganizationId ==
                                organizationId,
                        cancellationToken);

            if (
                transition is not null &&
                transition.ToInstanceId ==
                    replica.Id &&
                !string.Equals(
                    transition.State,
                    OrganizationAuthorityTransitionStates.Committed,
                    StringComparison.Ordinal) &&
                !string.Equals(
                    transition.State,
                    OrganizationAuthorityTransitionStates.Cancelled,
                    StringComparison.Ordinal))
            {
                state.Status =
                    OrganizationAuthorityStatuses
                        .ReconciliationRequired;

                state.UpdatedAtUtc =
                    now;

                state.ConcurrencyToken =
                    Guid.NewGuid();

                transition.State =
                    OrganizationAuthorityTransitionStates
                        .ReconciliationRequired;

                transition.ConcurrencyToken =
                    Guid.NewGuid();

                AddTransitionEvent(
                    transition,
                    current,
                    "ReplicaDivergenceDetected",
                    "Replica divergence requires explicit authority reconciliation.",
                    now);
            }
        }

        await SaveChangesAsync(
            cancellationToken);

        return ToCheckpointSummary(
            checkpoint);
    }

    public async Task<OrganizationAuthorityTransitionSummary>
        BeginTransitionAsync(
            Guid organizationId,
            BeginOrganizationAuthorityTransitionRequest
                request,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            request);

        var current =
            await RequireContextAsync(
                organizationId,
                ArtyPermissions.Authority.Transfer,
                cancellationToken);

        RequireIdempotencyKey(
            request.IdempotencyKey);

        var reason =
            Step181ProviderOperationsRules
                .RequireReason(
                    request.Reason);

        var existing =
            await _db
                .OrganizationAuthorityTransitions
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.OrganizationId ==
                            organizationId &&
                        value.BeginIdempotencyKey ==
                            request.IdempotencyKey,
                    cancellationToken);

        if (existing is not null)
        {
            if (
                existing.ToInstanceId !=
                    request.ToInstanceId ||
                existing.ExpectedAuthorityEpoch !=
                    request.ExpectedAuthorityEpoch ||
                !string.Equals(
                    existing.Reason,
                    reason,
                    StringComparison.Ordinal))
            {
                throw Conflict(
                    "authority.begin_idempotency_conflict",
                    "Authority transition idempotency key is already bound to a different request.");
            }

            return ToTransitionSummary(
                existing);
        }

        var state =
            await RequireAuthorityStateAsync(
                organizationId,
                cancellationToken);

        RequireStable(
            state);

        RequireStateConcurrency(
            state,
            request.ExpectedAuthorityEpoch,
            request.ExpectedAuthorityConcurrencyToken);

        if (
            request.ToInstanceId ==
                state.CurrentInstanceId)
        {
            throw Conflict(
                "authority.target_is_current",
                "Authority transition target is already authoritative.");
        }

        var source =
            await RequireInstanceAsync(
                organizationId,
                state.CurrentInstanceId,
                tracking: true,
                cancellationToken);

        var target =
            await RequireInstanceAsync(
                organizationId,
                request.ToInstanceId,
                tracking: true,
                cancellationToken);

        if (
            !string.Equals(
                target.Purpose,
                OrganizationDataInstancePurposes.Replica,
                StringComparison.Ordinal) ||
            !string.Equals(
                target.LifecycleState,
                OrganizationDataInstanceLifecycleStates.Ready,
                StringComparison.Ordinal) ||
            target.SourceInstanceId !=
                source.Id)
        {
            throw Conflict(
                "authority.target_not_ready",
                "Authority can transfer only to a ready replica of the current authoritative instance.");
        }

        if (
            !string.Equals(
                source.StorageBindingKey,
                target.StorageBindingKey,
                StringComparison.Ordinal))
        {
            await RequireValidatedStorageBindingAsync(
                organizationId,
                target.StorageBindingKey,
                cancellationToken);
        }

        var now =
            DateTime.UtcNow;

        var transition =
            new OrganizationAuthorityTransition
            {
                OrganizationId =
                    organizationId,

                BeginIdempotencyKey =
                    request.IdempotencyKey,

                FromInstanceId =
                    source.Id,

                ToInstanceId =
                    target.Id,

                ExpectedAuthorityEpoch =
                    state.AuthorityEpoch,

                TransitionEpoch =
                    checked(
                        state.AuthorityEpoch + 1),

                State =
                    OrganizationAuthorityTransitionStates.Requested,

                Reason =
                    reason,

                RequestedByUserId =
                    current.UserId,

                ActorOrganizationId =
                    current.ActorOrganizationId,

                TargetOrganizationId =
                    organizationId,

                AccessPath =
                    current.AccessPath.ToString(),

                Designation =
                    current.Designation?.ToString(),

                AccessGrantId =
                    current.AccessGrantId,

                RequestedAtUtc =
                    now
            };

        state.Status =
            OrganizationAuthorityStatuses.Transitioning;

        state.PendingTransitionId =
            transition.Id;

        state.UpdatedAtUtc =
            now;

        state.ConcurrencyToken =
            Guid.NewGuid();

        _db.OrganizationAuthorityTransitions.Add(
            transition);

        AddTransitionEvent(
            transition,
            current,
            "Requested",
            reason,
            now);

        await SaveChangesAsync(
            cancellationToken);

        return ToTransitionSummary(
            transition);
    }

    public async Task<OrganizationAuthorityTransitionSummary>
        ValidateTransitionAsync(
            Guid organizationId,
            Guid transitionId,
            OrganizationAuthorityTransitionCommandRequest
                request,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            request);

        var current =
            await RequireContextAsync(
                organizationId,
                ArtyPermissions.Authority.Transfer,
                cancellationToken);

        RequireIdempotencyKey(
            request.IdempotencyKey);

        var transition =
            await RequireTransitionAsync(
                organizationId,
                transitionId,
                cancellationToken);

        if (
            string.Equals(
                transition.State,
                OrganizationAuthorityTransitionStates.Validated,
                StringComparison.Ordinal) &&
            transition.ValidateIdempotencyKey ==
                request.IdempotencyKey)
        {
            return ToTransitionSummary(
                transition);
        }

        if (
            transition.ValidateIdempotencyKey.HasValue &&
            transition.ValidateIdempotencyKey !=
                request.IdempotencyKey)
        {
            throw Conflict(
                "authority.validate_idempotency_conflict",
                "Transition validation was already attempted with a different idempotency key.");
        }

        var state =
            await RequireAuthorityStateAsync(
                organizationId,
                cancellationToken);

        RequirePendingTransition(
            state,
            transition);

        RequireConcurrency(
            state,
            transition,
            request);

        if (
            !string.Equals(
                transition.State,
                OrganizationAuthorityTransitionStates.Requested,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "authority.transition_not_requested",
                "Only a requested authority transition can be validated.");
        }

        var checkpoint =
            await RequireHealthyTransitionCheckpointAsync(
                transition,
                cancellationToken);

        _ =
            checkpoint;

        var now =
            DateTime.UtcNow;

        transition.State =
            OrganizationAuthorityTransitionStates.Validated;

        transition.ValidateIdempotencyKey =
            request.IdempotencyKey;

        transition.ValidatedAtUtc =
            now;

        transition.ConcurrencyToken =
            Guid.NewGuid();

        state.UpdatedAtUtc =
            now;

        state.ConcurrencyToken =
            Guid.NewGuid();

        AddTransitionEvent(
            transition,
            current,
            "Validated",
            "Target replica passed the post-request authority checkpoint.",
            now);

        await SaveChangesAsync(
            cancellationToken);

        return ToTransitionSummary(
            transition);
    }

    public async Task<OrganizationAuthoritySummary>
        CommitTransitionAsync(
            Guid organizationId,
            Guid transitionId,
            OrganizationAuthorityTransitionCommandRequest
                request,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            request);

        var current =
            await RequireContextAsync(
                organizationId,
                ArtyPermissions.Authority.Transfer,
                cancellationToken);

        RequireIdempotencyKey(
            request.IdempotencyKey);

        var transition =
            await RequireTransitionAsync(
                organizationId,
                transitionId,
                cancellationToken);

        if (
            string.Equals(
                transition.State,
                OrganizationAuthorityTransitionStates.Committed,
                StringComparison.Ordinal) &&
            transition.CommitIdempotencyKey ==
                request.IdempotencyKey)
        {
            var committedState =
                await RequireAuthorityStateAsync(
                    organizationId,
                    cancellationToken);

            return await BuildAuthoritySummaryAsync(
                committedState,
                cancellationToken);
        }

        var state =
            await RequireAuthorityStateAsync(
                organizationId,
                cancellationToken);

        RequirePendingTransition(
            state,
            transition);

        RequireConcurrency(
            state,
            transition,
            request);

        if (
            !string.Equals(
                transition.State,
                OrganizationAuthorityTransitionStates.Validated,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "authority.transition_not_validated",
                "Authority transition must be validated before commit.");
        }

        var source =
            await RequireInstanceAsync(
                organizationId,
                transition.FromInstanceId,
                tracking: true,
                cancellationToken);

        var target =
            await RequireInstanceAsync(
                organizationId,
                transition.ToInstanceId,
                tracking: true,
                cancellationToken);

        if (
            state.CurrentInstanceId !=
                source.Id ||
            state.AuthorityEpoch !=
                transition.ExpectedAuthorityEpoch ||
            !string.Equals(
                target.LifecycleState,
                OrganizationDataInstanceLifecycleStates.Ready,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "authority.commit_state_conflict",
                "Authority state changed before transition commit.");
        }

        var now =
            DateTime.UtcNow;

        /*
         * Exactly one current instance is represented here:
         * OrganizationAuthorityState.CurrentInstanceId.
         * Instance Purpose is descriptive lifecycle state only,
         * never an independent authority selector.
         */
        source.Purpose =
            OrganizationDataInstancePurposes.Replica;

        source.SourceInstanceId =
            target.Id;

        source.LifecycleState =
            OrganizationDataInstanceLifecycleStates.Ready;

        source.UpdatedAtUtc =
            now;

        source.ConcurrencyToken =
            Guid.NewGuid();

        target.Purpose =
            OrganizationDataInstancePurposes.Working;

        target.SourceInstanceId =
            null;

        target.LifecycleState =
            OrganizationDataInstanceLifecycleStates.Ready;

        target.UpdatedAtUtc =
            now;

        target.ConcurrencyToken =
            Guid.NewGuid();

        state.CurrentInstanceId =
            target.Id;

        state.AuthorityEpoch =
            transition.TransitionEpoch;

        state.Status =
            OrganizationAuthorityStatuses.Stable;

        state.PendingTransitionId =
            null;

        state.UpdatedAtUtc =
            now;

        state.ConcurrencyToken =
            Guid.NewGuid();

        transition.State =
            OrganizationAuthorityTransitionStates.Committed;

        transition.CommitIdempotencyKey =
            request.IdempotencyKey;

        transition.CommittedAtUtc =
            now;

        transition.ConcurrencyToken =
            Guid.NewGuid();

        AddTransitionEvent(
            transition,
            current,
            "Committed",
            "Target replica became the sole canonical working data instance.",
            now);

        await SaveChangesAsync(
            cancellationToken);

        return await BuildAuthoritySummaryAsync(
            state,
            cancellationToken);
    }

    public async Task<OrganizationAuthoritySummary>
        CancelTransitionAsync(
            Guid organizationId,
            Guid transitionId,
            OrganizationAuthorityTransitionCommandRequest
                request,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            request);

        var current =
            await RequireContextAsync(
                organizationId,
                ArtyPermissions.Authority.Transfer,
                cancellationToken);

        RequireIdempotencyKey(
            request.IdempotencyKey);

        var transition =
            await RequireTransitionAsync(
                organizationId,
                transitionId,
                cancellationToken);

        if (
            string.Equals(
                transition.State,
                OrganizationAuthorityTransitionStates.Cancelled,
                StringComparison.Ordinal) &&
            transition.CancelIdempotencyKey ==
                request.IdempotencyKey)
        {
            var cancelledState =
                await RequireAuthorityStateAsync(
                    organizationId,
                    cancellationToken);

            return await BuildAuthoritySummaryAsync(
                cancelledState,
                cancellationToken);
        }

        var state =
            await RequireAuthorityStateAsync(
                organizationId,
                cancellationToken);

        RequirePendingTransition(
            state,
            transition);

        RequireConcurrency(
            state,
            transition,
            request);

        if (
            !string.Equals(
                transition.State,
                OrganizationAuthorityTransitionStates.Requested,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "authority.cancel_not_allowed",
                "Only an unvalidated requested transition can be cancelled directly.");
        }

        var now =
            DateTime.UtcNow;

        state.Status =
            OrganizationAuthorityStatuses.Stable;

        state.PendingTransitionId =
            null;

        state.UpdatedAtUtc =
            now;

        state.ConcurrencyToken =
            Guid.NewGuid();

        transition.State =
            OrganizationAuthorityTransitionStates.Cancelled;

        transition.CancelIdempotencyKey =
            request.IdempotencyKey;

        transition.CancelledAtUtc =
            now;

        transition.ConcurrencyToken =
            Guid.NewGuid();

        AddTransitionEvent(
            transition,
            current,
            "Cancelled",
            "Authority transition was cancelled before validation.",
            now);

        await SaveChangesAsync(
            cancellationToken);

        return await BuildAuthoritySummaryAsync(
            state,
            cancellationToken);
    }

    public async Task<OrganizationAuthoritySummary>
        ReconcileTransitionAsync(
            Guid organizationId,
            Guid transitionId,
            ReconcileOrganizationAuthorityTransitionRequest
                request,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            request);

        var current =
            await RequireContextAsync(
                organizationId,
                ArtyPermissions.Replica.Reconcile,
                cancellationToken);

        RequireIdempotencyKey(
            request.IdempotencyKey);

        var action =
            Step181ProviderOperationsRules
                .NormalizeReconciliationAction(
                    request.Action);

        var reason =
            Step181ProviderOperationsRules
                .RequireReason(
                    request.Reason);

        var transition =
            await RequireTransitionAsync(
                organizationId,
                transitionId,
                cancellationToken);

        if (
            transition.ReconcileIdempotencyKey ==
                request.IdempotencyKey)
        {
            if (
                !string.Equals(
                    transition.ReconciliationAction,
                    action,
                    StringComparison.Ordinal))
            {
                throw Conflict(
                    "authority.reconcile_idempotency_conflict",
                    "Reconciliation idempotency key is bound to a different reconciliation action.");
            }

            var replayState =
                await RequireAuthorityStateAsync(
                    organizationId,
                    cancellationToken);

            return await BuildAuthoritySummaryAsync(
                replayState,
                cancellationToken);
        }

        var state =
            await RequireAuthorityStateAsync(
                organizationId,
                cancellationToken);

        if (
            !string.Equals(
                state.Status,
                OrganizationAuthorityStatuses.ReconciliationRequired,
                StringComparison.Ordinal) ||
            state.PendingTransitionId !=
                transition.Id ||
            !string.Equals(
                transition.State,
                OrganizationAuthorityTransitionStates.ReconciliationRequired,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "authority.reconciliation_not_required",
                "The authority transition is not awaiting reconciliation.");
        }

        RequireConcurrency(
            state,
            transition,
            new OrganizationAuthorityTransitionCommandRequest(
                request.IdempotencyKey,
                request.ExpectedAuthorityConcurrencyToken,
                request.ExpectedTransitionConcurrencyToken));

        var target =
            await RequireInstanceAsync(
                organizationId,
                transition.ToInstanceId,
                tracking: true,
                cancellationToken);

        var now =
            DateTime.UtcNow;

        transition.ReconcileIdempotencyKey =
            request.IdempotencyKey;

        transition.ReconciliationAction =
            action;

        transition.ReconciledAtUtc =
            now;

        if (
            string.Equals(
                action,
                OrganizationAuthorityReconciliationActions.RestoreSource,
                StringComparison.Ordinal))
        {
            state.CurrentInstanceId =
                transition.FromInstanceId;

            state.Status =
                OrganizationAuthorityStatuses.Stable;

            state.PendingTransitionId =
                null;

            state.UpdatedAtUtc =
                now;

            state.ConcurrencyToken =
                Guid.NewGuid();

            target.Purpose =
                OrganizationDataInstancePurposes.Replica;

            target.LifecycleState =
                OrganizationDataInstanceLifecycleStates.Stale;

            target.SourceInstanceId =
                transition.FromInstanceId;

            target.UpdatedAtUtc =
                now;

            target.ConcurrencyToken =
                Guid.NewGuid();

            transition.State =
                OrganizationAuthorityTransitionStates.Cancelled;

            transition.CancelledAtUtc =
                now;

            transition.ConcurrencyToken =
                Guid.NewGuid();

            AddTransitionEvent(
                transition,
                current,
                "ReconciledRestoreSource",
                reason,
                now);
        }
        else
        {
            _ =
                await RequireHealthyTransitionCheckpointAsync(
                    transition,
                    cancellationToken);

            target.LifecycleState =
                OrganizationDataInstanceLifecycleStates.Ready;

            target.UpdatedAtUtc =
                now;

            target.ConcurrencyToken =
                Guid.NewGuid();

            state.Status =
                OrganizationAuthorityStatuses.Transitioning;

            state.UpdatedAtUtc =
                now;

            state.ConcurrencyToken =
                Guid.NewGuid();

            transition.State =
                OrganizationAuthorityTransitionStates.Validated;

            transition.ValidatedAtUtc =
                now;

            transition.ConcurrencyToken =
                Guid.NewGuid();

            AddTransitionEvent(
                transition,
                current,
                "ReconciledProceedToTarget",
                reason,
                now);
        }

        await SaveChangesAsync(
            cancellationToken);

        return await BuildAuthoritySummaryAsync(
            state,
            cancellationToken);
    }

    private async Task<OrganizationAuthorityState>
        RequireAuthorityStateAsync(
            Guid organizationId,
            CancellationToken cancellationToken)
    {
        var state =
            await _db.OrganizationAuthorityStates
                .SingleOrDefaultAsync(
                    value =>
                        value.OrganizationId ==
                            organizationId,
                    cancellationToken);

        if (state is not null)
        {
            return state;
        }

        /*
         * Compatibility bootstrap is allowed only when there
         * are zero new-model instances and exactly one valid
         * canonical legacy TenantDatabase.
         */
        _ =
            await _authorityResolver.ResolveAsync(
                organizationId,
                cancellationToken);

        return await _db.OrganizationAuthorityStates
            .SingleAsync(
                value =>
                    value.OrganizationId ==
                        organizationId,
                cancellationToken);
    }

    private async Task<OrganizationDataInstance>
        RequireInstanceAsync(
            Guid organizationId,
            Guid instanceId,
            bool tracking,
            CancellationToken cancellationToken)
    {
        IQueryable<OrganizationDataInstance>
            query =
                _db.OrganizationDataInstances;

        if (!tracking)
        {
            query =
                query.AsNoTracking();
        }

        return await query
            .SingleOrDefaultAsync(
                value =>
                    value.Id ==
                        instanceId &&
                    value.OrganizationId ==
                        organizationId,
                cancellationToken)
            ?? throw NotFound(
                "authority.instance_not_found",
                "Organization data instance was not found.");
    }

    private async Task<OrganizationAuthorityTransition>
        RequireTransitionAsync(
            Guid organizationId,
            Guid transitionId,
            CancellationToken cancellationToken)
    {
        return await _db
            .OrganizationAuthorityTransitions
            .SingleOrDefaultAsync(
                value =>
                    value.Id ==
                        transitionId &&
                    value.OrganizationId ==
                        organizationId,
                cancellationToken)
            ?? throw NotFound(
                "authority.transition_not_found",
                "Authority transition was not found.");
    }

    private async Task<OrganizationReplicaCheckpoint>
        RequireHealthyTransitionCheckpointAsync(
            OrganizationAuthorityTransition transition,
            CancellationToken cancellationToken)
    {
        var checkpoint =
            await _db
                .OrganizationReplicaCheckpoints
                .AsNoTracking()
                .Where(
                    value =>
                        value.OrganizationId ==
                            transition.OrganizationId &&
                        value.ReplicaInstanceId ==
                            transition.ToInstanceId &&
                        value.SourceAuthorityInstanceId ==
                            transition.FromInstanceId &&
                        value.AuthorityEpoch ==
                            transition.ExpectedAuthorityEpoch &&
                        value.ObservedAtUtc >=
                            transition.RequestedAtUtc)
                .OrderByDescending(
                    value =>
                        value.ObservedAtUtc)
                .FirstOrDefaultAsync(
                    cancellationToken);

        if (
            checkpoint is null ||
            !string.Equals(
                checkpoint.Status,
                OrganizationReplicaStatuses.Healthy,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "authority.healthy_checkpoint_required",
                "A current healthy post-request replica checkpoint is required.");
        }

        return checkpoint;
    }

    private async Task<ActiveSecurityContext>
        RequireContextAsync(
            Guid organizationId,
            string permission,
            CancellationToken cancellationToken)
    {
        var current =
            await _securityContext.GetCurrentAsync(
                cancellationToken);

        if (
            current is null ||
            current.TargetOrganizationId !=
                organizationId ||
            !current.HasPermission(
                permission))
        {
            throw Forbidden(
                "provider_operations.permission_denied",
                "Provider Operations permission is not available in the active target context.");
        }

        if (
            current.AccessPath ==
                AccessPath.ExternalGrant)
        {
            throw Forbidden(
                "provider_operations.external_grant_denied",
                "External grants cannot administer Organization data authority.");
        }

        if (
            current.AccessPath ==
                AccessPath.DirectMember)
        {
            if (
                current.ActorOrganizationId !=
                    organizationId ||
                current.AccessGrantId.HasValue)
            {
                throw Forbidden(
                    "provider_operations.direct_context_invalid",
                    "Direct Organization authority context is invalid.");
            }

            return current;
        }

        if (
            current.AccessPath !=
                AccessPath.ProviderDelegated ||
            !current.ActorOrganizationId.HasValue ||
            !current.AccessGrantId.HasValue)
        {
            throw Forbidden(
                "provider_operations.access_path_denied",
                "Provider Operations requires direct Organization membership or explicit Provider delegation.");
        }

        var userId =
            current.UserId.ToString();

        var grant =
            await _db.ThirdPartyAccessGrants
                .AsNoTracking()
                .Include(x => x.User)
                .Include(x => x.TargetOrganization)
                .Include(x => x.ActorOrganization)
                .Include(x => x.OrganizationRelationship)
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            current.AccessGrantId.Value &&
                        value.UserId ==
                            userId &&
                        value.TargetOrganizationId ==
                            organizationId &&
                        value.ActorOrganizationId ==
                            current.ActorOrganizationId &&
                        value.AccessPath ==
                            AccessPath.ProviderDelegated &&
                        !value.AssessmentId.HasValue,
                    cancellationToken);

        if (
            grant is null ||
            !grant.IsActive ||
            grant.RevokedAtUtc.HasValue ||
            grant.EffectiveFromUtc >
                DateTime.UtcNow ||
            (
                grant.ExpiresAtUtc.HasValue &&
                grant.ExpiresAtUtc.Value <=
                    DateTime.UtcNow
            ) ||
            !grant.User.IsActive ||
            !grant.TargetOrganization.IsActive ||
            grant.ActorOrganization is null ||
            !grant.ActorOrganization.IsActive ||
            grant.OrganizationRelationship is null)
        {
            throw Forbidden(
                "provider_operations.delegation_invalid",
                "Provider delegation is no longer valid.");
        }

        var relationship =
            grant.OrganizationRelationship;

        var now =
            DateTime.UtcNow;

        if (
            !relationship.IsActive ||
            relationship.RevokedAtUtc.HasValue ||
            relationship.EffectiveFromUtc > now ||
            (
                relationship.ExpiresAtUtc.HasValue &&
                relationship.ExpiresAtUtc.Value <=
                    now
            ) ||
            relationship.RelationshipType !=
                OrganizationRelationshipType.ProviderClient ||
            relationship.SourceOrganizationId !=
                current.ActorOrganizationId.Value ||
            relationship.TargetOrganizationId !=
                organizationId)
        {
            throw Forbidden(
                "provider_operations.relationship_invalid",
                "Provider/client relationship is no longer valid.");
        }

        var actorMembershipExists =
            await _db.OrganizationMemberships
                .AsNoTracking()
                .AnyAsync(
                    value =>
                        value.UserId ==
                            userId &&
                        value.OrganizationId ==
                            current.ActorOrganizationId.Value &&
                        value.User.IsActive &&
                        value.Organization.IsActive,
                    cancellationToken);

        if (!actorMembershipExists)
        {
            throw Forbidden(
                "provider_operations.actor_membership_invalid",
                "Provider actor membership is no longer valid.");
        }

        return current;
    }

    private async Task RequireValidatedStorageBindingAsync(
        Guid organizationId,
        string bindingKey,
        CancellationToken cancellationToken)
    {
        var binding =
            await _db.OrganizationStorageBindings
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.OrganizationId ==
                            organizationId &&
                        value.BindingKey ==
                            bindingKey,
                    cancellationToken);

        if (
            binding is null ||
            !string.Equals(
                binding.State,
                OrganizationStorageBindingStates.Validated,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "authority.storage_binding_not_validated",
                "Authority transition target references a storage binding that is not validated.");
        }
    }

    private static string NormalizeHostingForRegistration(
        ActiveSecurityContext current,
        RegisterOrganizationReplicaRequest request)
    {
        var hostingModel =
            Step181ProviderOperationsRules
                .NormalizeHostingModel(
                    request.HostingModel);

        if (
            string.Equals(
                hostingModel,
                OrganizationDataHostingModels.Hosted,
                StringComparison.Ordinal))
        {
            throw BadRequest(
                "replica.hosted_registration_reserved",
                "Arty-hosted instance provisioning is reserved for the deployment/provisioning workflow.");
        }

        if (
            string.Equals(
                hostingModel,
                OrganizationDataHostingModels.ProviderManaged,
                StringComparison.Ordinal))
        {
            if (
                current.AccessPath !=
                    AccessPath.ProviderDelegated ||
                !current.ActorOrganizationId.HasValue ||
                request.ProviderOrganizationId !=
                    current.ActorOrganizationId)
            {
                throw Forbidden(
                    "replica.provider_owner_invalid",
                    "Provider-managed replica ownership must match the active delegated Provider actor.");
            }
        }
        else
        {
            if (
                current.AccessPath !=
                    AccessPath.DirectMember ||
                request.ProviderOrganizationId.HasValue)
            {
                throw Forbidden(
                    "replica.organization_owner_invalid",
                    "Organization-managed replica registration requires direct Organization authority.");
            }
        }

        return hostingModel;
    }

    private static void RequireStable(
        OrganizationAuthorityState state)
    {
        if (
            !string.Equals(
                state.Status,
                OrganizationAuthorityStatuses.Stable,
                StringComparison.Ordinal) ||
            state.PendingTransitionId.HasValue)
        {
            throw Conflict(
                "authority.not_stable",
                "Organization authority must be stable for this operation.");
        }
    }

    private static void RequireStateConcurrency(
        OrganizationAuthorityState state,
        long expectedEpoch,
        Guid expectedToken)
    {
        if (
            expectedEpoch <= 0 ||
            expectedToken == Guid.Empty ||
            state.AuthorityEpoch !=
                expectedEpoch ||
            state.ConcurrencyToken !=
                expectedToken)
        {
            throw Conflict(
                "authority.concurrency_conflict",
                "Organization authority changed since it was read.");
        }
    }

    private static void RequirePendingTransition(
        OrganizationAuthorityState state,
        OrganizationAuthorityTransition transition)
    {
        if (
            state.PendingTransitionId !=
                transition.Id ||
            state.CurrentInstanceId !=
                transition.FromInstanceId ||
            state.AuthorityEpoch !=
                transition.ExpectedAuthorityEpoch)
        {
            throw Conflict(
                "authority.pending_transition_conflict",
                "Authority transition no longer matches the canonical Organization authority state.");
        }
    }

    private static void RequireConcurrency(
        OrganizationAuthorityState state,
        OrganizationAuthorityTransition transition,
        OrganizationAuthorityTransitionCommandRequest
            request)
    {
        if (
            request.ExpectedAuthorityConcurrencyToken ==
                Guid.Empty ||
            request.ExpectedTransitionConcurrencyToken ==
                Guid.Empty ||
            state.ConcurrencyToken !=
                request.ExpectedAuthorityConcurrencyToken ||
            transition.ConcurrencyToken !=
                request.ExpectedTransitionConcurrencyToken)
        {
            throw Conflict(
                "authority.concurrency_conflict",
                "Authority or transition state changed since it was read.");
        }
    }

    private void AddTransitionEvent(
        OrganizationAuthorityTransition transition,
        ActiveSecurityContext current,
        string eventType,
        string? reason,
        DateTime occurredAtUtc)
    {
        _db.OrganizationAuthorityTransitionEvents.Add(
            new OrganizationAuthorityTransitionEvent
            {
                TransitionId =
                    transition.Id,

                OrganizationId =
                    transition.OrganizationId,

                EventType =
                    eventType,

                AuthorityEpoch =
                    transition.TransitionEpoch,

                FromInstanceId =
                    transition.FromInstanceId,

                ToInstanceId =
                    transition.ToInstanceId,

                ActorUserId =
                    current.UserId,

                ActorOrganizationId =
                    current.ActorOrganizationId,

                TargetOrganizationId =
                    transition.OrganizationId,

                AccessPath =
                    current.AccessPath.ToString(),

                Designation =
                    current.Designation?.ToString(),

                AccessGrantId =
                    current.AccessGrantId,

                Reason =
                    reason,

                OccurredAtUtc =
                    occurredAtUtc
            });
    }

    private async Task<OrganizationAuthoritySummary>
        BuildAuthoritySummaryAsync(
            OrganizationAuthorityState state,
            CancellationToken cancellationToken)
    {
        var instances =
            await _db.OrganizationDataInstances
                .AsNoTracking()
                .Where(
                    value =>
                        value.OrganizationId ==
                            state.OrganizationId)
                .OrderBy(
                    value =>
                        value.CreatedAtUtc)
                .ToListAsync(
                    cancellationToken);

        var latestCheckpoint =
            await _db.OrganizationReplicaCheckpoints
                .AsNoTracking()
                .Where(
                    value =>
                        value.OrganizationId ==
                            state.OrganizationId)
                .OrderByDescending(
                    value =>
                        value.ObservedAtUtc)
                .FirstOrDefaultAsync(
                    cancellationToken);

        return new OrganizationAuthoritySummary(
            state.OrganizationId,
            state.CurrentInstanceId,
            state.AuthorityEpoch,
            state.Status,
            state.PendingTransitionId,
            state.EstablishedAtUtc,
            state.UpdatedAtUtc,
            state.ConcurrencyToken,
            instances
                .Select(
                    ToInstanceSummary)
                .ToList(),
            latestCheckpoint is null
                ? null
                : ToCheckpointSummary(
                    latestCheckpoint));
    }

    private static OrganizationDataInstanceSummary
        ToInstanceSummary(
            OrganizationDataInstance value)
    {
        return new OrganizationDataInstanceSummary(
            value.Id,
            value.OrganizationId,
            value.ProviderOrganizationId,
            value.HostingModel,
            value.Purpose,
            value.LifecycleState,
            value.StorageBindingKey,
            value.SourceInstanceId,
            value.CreatedAtUtc,
            value.UpdatedAtUtc,
            value.ConcurrencyToken);
    }

    private static OrganizationReplicaCheckpointSummary
        ToCheckpointSummary(
            OrganizationReplicaCheckpoint value)
    {
        return new OrganizationReplicaCheckpointSummary(
            value.Id,
            value.ReplicaInstanceId,
            value.SourceAuthorityInstanceId,
            value.AuthorityEpoch,
            value.SourceSequence,
            value.ReplicaSequence,
            value.Status,
            value.ObservedAtUtc);
    }

    private static OrganizationAuthorityTransitionSummary
        ToTransitionSummary(
            OrganizationAuthorityTransition value)
    {
        return new OrganizationAuthorityTransitionSummary(
            value.Id,
            value.OrganizationId,
            value.FromInstanceId,
            value.ToInstanceId,
            value.ExpectedAuthorityEpoch,
            value.TransitionEpoch,
            value.State,
            value.Reason,
            value.ReconciliationAction,
            value.RequestedAtUtc,
            value.ValidatedAtUtc,
            value.ReconciledAtUtc,
            value.CommittedAtUtc,
            value.CancelledAtUtc,
            value.ConcurrencyToken);
    }

    private async Task SaveChangesAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            await _db.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw Conflict(
                "authority.concurrency_conflict",
                "Concurrent authority state change was detected.");
        }
    }

    private static void RequireIdempotencyKey(
        Guid value)
    {
        if (value == Guid.Empty)
        {
            throw BadRequest(
                "idempotency_key.required",
                "A non-empty idempotency key is required.");
        }
    }

    private static ProviderOperationsException
        BadRequest(
            string code,
            string message) =>
        new(
            StatusCodes.Status400BadRequest,
            code,
            message);

    private static ProviderOperationsException
        Forbidden(
            string code,
            string message) =>
        new(
            StatusCodes.Status403Forbidden,
            code,
            message);

    private static ProviderOperationsException
        NotFound(
            string code,
            string message) =>
        new(
            StatusCodes.Status404NotFound,
            code,
            message);

    private static ProviderOperationsException
        Conflict(
            string code,
            string message) =>
        new(
            StatusCodes.Status409Conflict,
            code,
            message);
}