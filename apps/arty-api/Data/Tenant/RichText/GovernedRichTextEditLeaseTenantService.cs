using System.Text.Json;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Frameworks;
using Arty.Application.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.RichText;

public sealed class
    GovernedRichTextEditLeaseTenantService
{
    public static readonly TimeSpan
        LeaseLifetime =
            TimeSpan.FromMinutes(
                2);

    public static readonly TimeSpan
        RecommendedHeartbeatInterval =
            TimeSpan.FromSeconds(
                30);

    private const int MaximumClientInstanceLength =
        128;

    private readonly ICurrentSecurityContext
        _securityContext;

    public GovernedRichTextEditLeaseTenantService(
        ICurrentSecurityContext securityContext)
    {
        _securityContext =
            securityContext ??
            throw new ArgumentNullException(
                nameof(securityContext));
    }

    public async Task<
        GovernedRichTextEditLeaseResult?>
        GetAsync(
            TenantDbContext db,
            Guid organizationId,
            string resourceType,
            Guid resourceId,
            Guid? assessmentId,
            string clientInstanceId,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var canonicalResourceType =
            NormalizeResourceType(
                resourceType);

        var normalizedAssessmentId =
            NormalizeAssessmentScope(
                canonicalResourceType,
                assessmentId,
                current);

        var normalizedClientInstanceId =
            NormalizeClientInstanceId(
                clientInstanceId);

        await RequireResourceAccessAsync(
            db,
            organizationId,
            canonicalResourceType,
            resourceId,
            normalizedAssessmentId,
            current,
            cancellationToken);

        var lease =
            await db
                .GovernedRichTextEditLeases
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            organizationId &&
                        value.ResourceType ==
                            canonicalResourceType &&
                        value.ResourceId ==
                            resourceId,
                    cancellationToken);

        return lease is null
            ? null
            : ToResult(
                lease,
                current,
                normalizedClientInstanceId,
                DateTime.UtcNow);
    }

    public async Task<
        GovernedRichTextEditLeaseResult>
        AcquireAsync(
            TenantDbContext db,
            Guid organizationId,
            string resourceType,
            Guid resourceId,
            AcquireGovernedRichTextEditLeaseRequest
                request,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        ArgumentNullException.ThrowIfNull(
            request);

        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var canonicalResourceType =
            NormalizeResourceType(
                resourceType);

        var normalizedAssessmentId =
            NormalizeAssessmentScope(
                canonicalResourceType,
                request.AssessmentId,
                current);

        var clientInstanceId =
            NormalizeClientInstanceId(
                request.ClientInstanceId);

        await RequireResourceAccessAsync(
            db,
            organizationId,
            canonicalResourceType,
            resourceId,
            normalizedAssessmentId,
            current,
            cancellationToken);

        var now =
            DateTime.UtcNow;

        var existing =
            await db
                .GovernedRichTextEditLeases
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            organizationId &&
                        value.ResourceType ==
                            canonicalResourceType &&
                        value.ResourceId ==
                            resourceId,
                    cancellationToken);

        if (existing is not null)
        {
            return await AcquireExistingAsync(
                db,
                existing,
                normalizedAssessmentId,
                current,
                clientInstanceId,
                now,
                cancellationToken);
        }

        var created =
            new GovernedRichTextEditLease
            {
                TargetOrganizationId =
                    organizationId,

                AssessmentId =
                    normalizedAssessmentId,

                ResourceType =
                    canonicalResourceType,

                ResourceId =
                    resourceId
            };

        AssignOwnership(
            created,
            current,
            clientInstanceId,
            normalizedAssessmentId,
            now);

        db.GovernedRichTextEditLeases.Add(
            created);

        AddAudit(
            db,
            created,
            current,
            "EditLeaseAcquired",
            new
            {
                created.LeaseExpiresAtUtc
            },
            now);

        try
        {
            await db.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateException)
        {
            /*
             * A concurrent acquire can race the unique
             * organization/resource key. Re-read the winner
             * and evaluate ownership normally.
             */
            db.ChangeTracker.Clear();

            existing =
                await db
                    .GovernedRichTextEditLeases
                    .SingleOrDefaultAsync(
                        value =>
                            value.TargetOrganizationId ==
                                organizationId &&
                            value.ResourceType ==
                                canonicalResourceType &&
                            value.ResourceId ==
                                resourceId,
                        cancellationToken);

            if (existing is null)
            {
                throw Conflict(
                    "rich_text.edit_lease.persistence_conflict",
                    "The edit lease could not be acquired because lease state changed concurrently.");
            }

            return await AcquireExistingAsync(
                db,
                existing,
                normalizedAssessmentId,
                current,
                clientInstanceId,
                DateTime.UtcNow,
                cancellationToken);
        }

        return ToResult(
            created,
            current,
            clientInstanceId,
            now);
    }

    public async Task<
        GovernedRichTextEditLeaseResult>
        HeartbeatAsync(
            TenantDbContext db,
            Guid organizationId,
            string resourceType,
            Guid resourceId,
            GovernedRichTextEditLeaseHeartbeatRequest
                request,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        ArgumentNullException.ThrowIfNull(
            request);

        if (request.LeaseToken == Guid.Empty)
        {
            throw Validation(
                "rich_text.edit_lease.token_required",
                "Edit lease token is required.");
        }

        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var canonicalResourceType =
            NormalizeResourceType(
                resourceType);

        var normalizedAssessmentId =
            NormalizeAssessmentScope(
                canonicalResourceType,
                request.AssessmentId,
                current);

        var clientInstanceId =
            NormalizeClientInstanceId(
                request.ClientInstanceId);

        await RequireResourceAccessAsync(
            db,
            organizationId,
            canonicalResourceType,
            resourceId,
            normalizedAssessmentId,
            current,
            cancellationToken);

        var lease =
            await db
                .GovernedRichTextEditLeases
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            organizationId &&
                        value.ResourceType ==
                            canonicalResourceType &&
                        value.ResourceId ==
                            resourceId &&
                        value.LeaseToken ==
                            request.LeaseToken,
                    cancellationToken)
            ?? throw NotFound();

        RequireOwnership(
            lease,
            current,
            clientInstanceId);

        var now =
            DateTime.UtcNow;

        if (lease.ReleasedAtUtc.HasValue)
        {
            throw Conflict(
                "rich_text.edit_lease.released",
                "The edit lease has already been released.",
                ToResult(
                    lease,
                    current,
                    clientInstanceId,
                    now));
        }

        if (lease.LeaseExpiresAtUtc <= now)
        {
            lease.ReleasedAtUtc =
                now;

            lease.ReleaseReason =
                GovernedRichTextEditLeaseReleaseReasons
                    .Expired;

            lease.ConcurrencyToken =
                Guid.NewGuid();

            AddAudit(
                db,
                lease,
                current,
                "EditLeaseExpired",
                new
                {
                    lease.LastHeartbeatAtUtc,
                    lease.LeaseExpiresAtUtc
                },
                now);

            await SaveLeaseMutationAsync(
                db,
                cancellationToken);

            throw Conflict(
                "rich_text.edit_lease.expired",
                "The edit lease expired before the heartbeat was received.",
                ToResult(
                    lease,
                    current,
                    clientInstanceId,
                    now));
        }

        lease.LastHeartbeatAtUtc =
            now;

        lease.LeaseExpiresAtUtc =
            now +
            LeaseLifetime;

        lease.ConcurrencyToken =
            Guid.NewGuid();

        /*
         * Intentionally no audit event for heartbeat.
         * Heartbeat traffic is operational noise.
         */
        await SaveLeaseMutationAsync(
            db,
            cancellationToken);

        return ToResult(
            lease,
            current,
            clientInstanceId,
            now);
    }

    public async Task<
        GovernedRichTextEditLeaseResult>
        ReleaseAsync(
            TenantDbContext db,
            Guid organizationId,
            string resourceType,
            Guid resourceId,
            ReleaseGovernedRichTextEditLeaseRequest
                request,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        ArgumentNullException.ThrowIfNull(
            request);

        if (request.LeaseToken == Guid.Empty)
        {
            throw Validation(
                "rich_text.edit_lease.token_required",
                "Edit lease token is required.");
        }

        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var canonicalResourceType =
            NormalizeResourceType(
                resourceType);

        var normalizedAssessmentId =
            NormalizeAssessmentScope(
                canonicalResourceType,
                request.AssessmentId,
                current);

        var clientInstanceId =
            NormalizeClientInstanceId(
                request.ClientInstanceId);

        var releaseReason =
            NormalizeReleaseReason(
                request.Reason);

        await RequireResourceAccessAsync(
            db,
            organizationId,
            canonicalResourceType,
            resourceId,
            normalizedAssessmentId,
            current,
            cancellationToken);

        var lease =
            await db
                .GovernedRichTextEditLeases
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            organizationId &&
                        value.ResourceType ==
                            canonicalResourceType &&
                        value.ResourceId ==
                            resourceId &&
                        value.LeaseToken ==
                            request.LeaseToken,
                    cancellationToken)
            ?? throw NotFound();

        RequireOwnership(
            lease,
            current,
            clientInstanceId);

        var now =
            DateTime.UtcNow;

        if (lease.ReleasedAtUtc.HasValue)
        {
            return ToResult(
                lease,
                current,
                clientInstanceId,
                now);
        }

        if (lease.LeaseExpiresAtUtc <= now)
        {
            releaseReason =
                GovernedRichTextEditLeaseReleaseReasons
                    .Expired;
        }

        lease.ReleasedAtUtc =
            now;

        lease.ReleaseReason =
            releaseReason;

        lease.ConcurrencyToken =
            Guid.NewGuid();

        AddAudit(
            db,
            lease,
            current,
            releaseReason ==
                GovernedRichTextEditLeaseReleaseReasons
                    .Expired
                ? "EditLeaseExpired"
                : "EditLeaseReleased",
            new
            {
                ReleaseReason =
                    releaseReason
            },
            now);

        await SaveLeaseMutationAsync(
            db,
            cancellationToken);

        return ToResult(
            lease,
            current,
            clientInstanceId,
            now);
    }

    public async Task<
        GovernedRichTextEditLeaseResult>
        RequireOwnedActiveAsync(
            TenantDbContext db,
            Guid organizationId,
            string resourceType,
            Guid resourceId,
            Guid? assessmentId,
            Guid leaseToken,
            string? clientInstanceId,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        if (leaseToken == Guid.Empty)
        {
            throw Validation(
                "rich_text.edit_lease.token_required",
                "Edit lease token is required.");
        }

        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var canonicalResourceType =
            NormalizeResourceType(
                resourceType);

        var normalizedAssessmentId =
            NormalizeAssessmentScope(
                canonicalResourceType,
                assessmentId,
                current);

        var normalizedClientInstanceId =
            NormalizeClientInstanceId(
                clientInstanceId);

        await RequireResourceAccessAsync(
            db,
            organizationId,
            canonicalResourceType,
            resourceId,
            normalizedAssessmentId,
            current,
            cancellationToken);

        var lease =
            await db
                .GovernedRichTextEditLeases
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            organizationId &&
                        value.ResourceType ==
                            canonicalResourceType &&
                        value.ResourceId ==
                            resourceId &&
                        value.LeaseToken ==
                            leaseToken,
                    cancellationToken)
            ?? throw NotFound();

        RequireOwnership(
            lease,
            current,
            normalizedClientInstanceId);

        var now =
            DateTime.UtcNow;

        if (lease.ReleasedAtUtc.HasValue)
        {
            throw Conflict(
                "rich_text.edit_lease.released",
                "The governed rich-text edit lease has been released.",
                ToResult(
                    lease,
                    current,
                    normalizedClientInstanceId,
                    now));
        }

        if (lease.LeaseExpiresAtUtc <= now)
        {
            throw Conflict(
                "rich_text.edit_lease.expired",
                "The governed rich-text edit lease has expired.",
                ToResult(
                    lease,
                    current,
                    normalizedClientInstanceId,
                    now));
        }

        return ToResult(
            lease,
            current,
            normalizedClientInstanceId,
            now);
    }

    private async Task<
        GovernedRichTextEditLeaseResult>
        AcquireExistingAsync(
            TenantDbContext db,
            GovernedRichTextEditLease lease,
            Guid? assessmentId,
            ActiveSecurityContext current,
            string clientInstanceId,
            DateTime now,
            CancellationToken cancellationToken)
    {
        var active =
            IsActive(
                lease,
                now);

        if (active)
        {
            if (
                lease.HolderUserId ==
                    current.UserId &&
                string.Equals(
                    lease.ClientInstanceId,
                    clientInstanceId,
                    StringComparison.Ordinal)
            )
            {
                /*
                 * Idempotent reacquire by the same browser
                 * editing instance acts as a lease renewal.
                 */
                lease.LastHeartbeatAtUtc =
                    now;

                lease.LeaseExpiresAtUtc =
                    now +
                    LeaseLifetime;

                lease.ConcurrencyToken =
                    Guid.NewGuid();

                await SaveLeaseMutationAsync(
                    db,
                    cancellationToken);

                return ToResult(
                    lease,
                    current,
                    clientInstanceId,
                    now);
            }

            throw Conflict(
                "rich_text.edit_lease.held",
                "Another editing session currently owns this governed rich-text resource.",
                ToResult(
                    lease,
                    current,
                    clientInstanceId,
                    now));
        }

        var expired =
            !lease.ReleasedAtUtc.HasValue &&
            lease.LeaseExpiresAtUtc <=
                now;

        var previousLeaseToken =
            lease.LeaseToken;

        var previousHolderUserId =
            lease.HolderUserId;

        AssignOwnership(
            lease,
            current,
            clientInstanceId,
            assessmentId,
            now);

        AddAudit(
            db,
            lease,
            current,
            expired
                ? "EditLeaseExpiredAndReacquired"
                : "EditLeaseAcquired",
            new
            {
                PreviousLeaseToken =
                    previousLeaseToken,
                PreviousHolderUserId =
                    previousHolderUserId,
                WasExpired =
                    expired,
                lease.LeaseExpiresAtUtc
            },
            now);

        await SaveLeaseMutationAsync(
            db,
            cancellationToken);

        return ToResult(
            lease,
            current,
            clientInstanceId,
            now);
    }

    private async Task
        RequireResourceAccessAsync(
            TenantDbContext db,
            Guid organizationId,
            string resourceType,
            Guid resourceId,
            Guid? assessmentId,
            ActiveSecurityContext current,
            CancellationToken cancellationToken)
    {
        if (resourceId == Guid.Empty)
        {
            throw Validation(
                "rich_text.edit_lease.resource_required",
                "Governed rich-text resource identity is required.");
        }

        switch (resourceType)
        {
            case GovernedRichTextEditLeaseResourceTypes
                .ArtifactNarrative:
            {
                if (
                    !current.HasPermission(
                        ArtyPermissions.Artifact.Upload)
                )
                {
                    throw Forbidden(
                        "rich_text.edit_lease.permission_denied",
                        "The current security context cannot edit this Artifact narrative.");
                }

                var exists =
                    await db.Artifacts
                        .AsNoTracking()
                        .AnyAsync(
                            artifact =>
                                artifact.Id ==
                                    resourceId &&
                                artifact.OwnerOrganizationId ==
                                    organizationId &&
                                artifact.OwnershipKind ==
                                    "Organization" &&
                                !artifact.IsDeleted &&
                                !artifact.IsArchived,
                            cancellationToken);

                if (!exists)
                {
                    throw NotFound();
                }

                return;
            }

            case GovernedRichTextEditLeaseResourceTypes
                .AssessmentObjectiveNarrative:
            {
                var canEdit =
                    current.HasPermission(
                        ArtyPermissions
                            .AssessmentObjective
                            .EditImplementationStatement) ||
                    current.HasPermission(
                        ArtyPermissions
                            .AssessmentObjective
                            .EditSummaryNotes) ||
                    current.HasPermission(
                        ArtyPermissions
                            .AssessmentObjective
                            .EditC3PaoAssessmentNotes);

                if (!canEdit)
                {
                    throw Forbidden(
                        "rich_text.edit_lease.permission_denied",
                        "The current security context cannot edit this Assessment Objective narrative.");
                }

                var scope =
                    assessmentId ??
                    throw Validation(
                        "rich_text.edit_lease.assessment_required",
                        "Assessment identity is required for Objective narrative editing.");

                var exists =
                    await db
                        .AssessmentFrameworkNodes
                        .AsNoTracking()
                        .AnyAsync(
                            node =>
                                node.Id ==
                                    resourceId &&
                                node.AssessmentId ==
                                    scope &&
                                node.IsAssessable &&
                                node.CanonicalType ==
                                    FrameworkNodeTypes
                                        .Objective,
                            cancellationToken);

                if (!exists)
                {
                    throw NotFound();
                }

                return;
            }

            default:
                throw Validation(
                    "rich_text.edit_lease.resource_type_invalid",
                    "Governed rich-text resource type is invalid.");
        }
    }

    private async Task<ActiveSecurityContext>
        RequireContextAsync(
            Guid organizationId,
            CancellationToken cancellationToken)
    {
        var current =
            await _securityContext
                .GetCurrentAsync(
                    cancellationToken)
            ?? throw Forbidden(
                "rich_text.edit_lease.context_required",
                "An active security context is required.");

        if (
            current.TargetOrganizationId !=
                organizationId)
        {
            throw Forbidden(
                "rich_text.edit_lease.target_organization_mismatch",
                "The requested Organization does not match the active target Organization.");
        }

        return current;
    }

    private static Guid?
        NormalizeAssessmentScope(
            string resourceType,
            Guid? requestedAssessmentId,
            ActiveSecurityContext current)
    {
        if (
            requestedAssessmentId.HasValue &&
            requestedAssessmentId.Value ==
                Guid.Empty)
        {
            throw Validation(
                "rich_text.edit_lease.assessment_invalid",
                "Assessment identity cannot be empty.");
        }

        if (
            resourceType ==
                GovernedRichTextEditLeaseResourceTypes
                    .ArtifactNarrative)
        {
            if (requestedAssessmentId.HasValue)
            {
                throw Validation(
                    "rich_text.edit_lease.assessment_not_allowed",
                    "Organization Artifact narrative editing is not Assessment-scoped.");
            }

            if (current.AssessmentId.HasValue)
            {
                throw Forbidden(
                    "rich_text.edit_lease.assessment_scope_not_allowed",
                    "Assessment-scoped access cannot acquire an Organization Artifact narrative edit lease.");
            }

            return null;
        }

        var assessmentId =
            requestedAssessmentId ??
            throw Validation(
                "rich_text.edit_lease.assessment_required",
                "Assessment identity is required for Objective narrative editing.");

        if (
            current.AssessmentId.HasValue &&
            current.AssessmentId.Value !=
                assessmentId)
        {
            throw Forbidden(
                "rich_text.edit_lease.assessment_scope_mismatch",
                "The active security context is scoped to a different Assessment.");
        }

        return assessmentId;
    }

    private static string NormalizeResourceType(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw Validation(
                "rich_text.edit_lease.resource_type_required",
                "Governed rich-text resource type is required.");
        }

        var canonical =
            GovernedRichTextEditLeaseResourceTypes
                .All
                .SingleOrDefault(
                    candidate =>
                        string.Equals(
                            candidate,
                            value.Trim(),
                            StringComparison.OrdinalIgnoreCase));

        return canonical ??
            throw Validation(
                "rich_text.edit_lease.resource_type_invalid",
                "Governed rich-text resource type is invalid.");
    }

    private static string
        NormalizeClientInstanceId(
            string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw Validation(
                "rich_text.edit_lease.client_instance_required",
                "Editing client instance identity is required.");
        }

        var normalized =
            value.Trim();

        if (
            normalized.Length >
                MaximumClientInstanceLength ||
            normalized.Any(
                char.IsControl)
        )
        {
            throw Validation(
                "rich_text.edit_lease.client_instance_invalid",
                $"Editing client instance identity must be at most {MaximumClientInstanceLength} printable characters.");
        }

        return normalized;
    }

    private static string
        NormalizeReleaseReason(
            string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return
                GovernedRichTextEditLeaseReleaseReasons
                    .ClientRelease;
        }

        var canonical =
            GovernedRichTextEditLeaseReleaseReasons
                .All
                .SingleOrDefault(
                    candidate =>
                        string.Equals(
                            candidate,
                            value.Trim(),
                            StringComparison.OrdinalIgnoreCase));

        return canonical ??
            throw Validation(
                "rich_text.edit_lease.release_reason_invalid",
                "Edit lease release reason is invalid.");
    }

    private static void AssignOwnership(
        GovernedRichTextEditLease lease,
        ActiveSecurityContext current,
        string clientInstanceId,
        Guid? assessmentId,
        DateTime now)
    {
        lease.AssessmentId =
            assessmentId;

        lease.LeaseToken =
            Guid.NewGuid();

        lease.HolderUserId =
            current.UserId;

        lease.ActorOrganizationId =
            current.ActorOrganizationId;

        lease.AccessPath =
            current.AccessPath.ToString();

        lease.Designation =
            current.Designation?.ToString();

        lease.AccessGrantId =
            current.AccessGrantId;

        lease.ClientInstanceId =
            clientInstanceId;

        lease.AcquiredAtUtc =
            now;

        lease.LastHeartbeatAtUtc =
            now;

        lease.LeaseExpiresAtUtc =
            now +
            LeaseLifetime;

        lease.ReleasedAtUtc =
            null;

        lease.ReleaseReason =
            null;

        lease.ConcurrencyToken =
            Guid.NewGuid();
    }

    private static void RequireOwnership(
        GovernedRichTextEditLease lease,
        ActiveSecurityContext current,
        string clientInstanceId)
    {
        if (
            lease.HolderUserId !=
                current.UserId ||
            !string.Equals(
                lease.ClientInstanceId,
                clientInstanceId,
                StringComparison.Ordinal)
        )
        {
            /*
             * A lease token is a capability-like secret. Do not
             * reveal holder/session detail to the wrong caller.
             */
            throw NotFound();
        }
    }

    private static bool IsActive(
        GovernedRichTextEditLease lease,
        DateTime now) =>
        !lease.ReleasedAtUtc.HasValue &&
        lease.LeaseExpiresAtUtc >
            now;

    private static
        GovernedRichTextEditLeaseResult
        ToResult(
            GovernedRichTextEditLease lease,
            ActiveSecurityContext current,
            string clientInstanceId,
            DateTime now)
    {
        var active =
            IsActive(
                lease,
                now);

        var owned =
            active &&
            lease.HolderUserId ==
                current.UserId &&
            string.Equals(
                lease.ClientInstanceId,
                clientInstanceId,
                StringComparison.Ordinal);

        return new(
            lease.Id,
            lease.ResourceType,
            lease.ResourceId,
            lease.AssessmentId,
            owned
                ? lease.LeaseToken
                : null,
            lease.HolderUserId,
            lease.ActorOrganizationId,
            lease.AccessPath,
            lease.Designation,
            lease.AcquiredAtUtc,
            lease.LastHeartbeatAtUtc,
            lease.LeaseExpiresAtUtc,
            lease.ReleasedAtUtc,
            lease.ReleaseReason,
            active,
            owned);
    }

    private static void AddAudit(
        TenantDbContext db,
        GovernedRichTextEditLease lease,
        ActiveSecurityContext current,
        string eventType,
        object details,
        DateTime occurredAtUtc)
    {
        db.GovernedRichTextEditLeaseAuditEvents.Add(
            new
                GovernedRichTextEditLeaseAuditEvent
                {
                    TargetOrganizationId =
                        lease.TargetOrganizationId,

                    AssessmentId =
                        lease.AssessmentId,

                    ResourceType =
                        lease.ResourceType,

                    ResourceId =
                        lease.ResourceId,

                    EventType =
                        eventType,

                    LeaseToken =
                        lease.LeaseToken,

                    UserId =
                        current.UserId,

                    ActorOrganizationId =
                        current.ActorOrganizationId,

                    AccessPath =
                        current.AccessPath
                            .ToString(),

                    Designation =
                        current.Designation?
                            .ToString(),

                    AccessGrantId =
                        current.AccessGrantId,

                    ClientInstanceId =
                        lease.ClientInstanceId,

                    DetailsJson =
                        JsonSerializer.Serialize(
                            details),

                    OccurredAtUtc =
                        occurredAtUtc
                });
    }

    private static async Task
        SaveLeaseMutationAsync(
            TenantDbContext db,
            CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(
                cancellationToken);
        }
        catch (
            DbUpdateConcurrencyException
                exception)
        {
            throw Conflict(
                "rich_text.edit_lease.concurrency_conflict",
                "The edit lease changed concurrently.",
                innerException:
                    exception);
        }
        catch (
            DbUpdateException exception)
        {
            throw Conflict(
                "rich_text.edit_lease.persistence_conflict",
                "The edit lease violated a persistence constraint.",
                innerException:
                    exception);
        }
    }

    private static
        GovernedRichTextEditLeaseTenantException
        Validation(
            string code,
            string message) =>
        new(
            StatusCodes.Status400BadRequest,
            code,
            message);

    private static
        GovernedRichTextEditLeaseTenantException
        Forbidden(
            string code,
            string message) =>
        new(
            StatusCodes.Status403Forbidden,
            code,
            message);

    private static
        GovernedRichTextEditLeaseTenantException
        NotFound() =>
        new(
            StatusCodes.Status404NotFound,
            "rich_text.edit_lease.not_found",
            "The governed rich-text edit lease was not found.");

    private static
        GovernedRichTextEditLeaseTenantException
        Conflict(
            string code,
            string message,
            GovernedRichTextEditLeaseResult?
                lease = null,
            Exception? innerException = null) =>
        new(
            StatusCodes.Status409Conflict,
            code,
            message,
            lease,
            innerException);
}
