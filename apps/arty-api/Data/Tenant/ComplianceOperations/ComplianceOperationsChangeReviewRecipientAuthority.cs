using Arty.Api.Data;
using Arty.Application.ComplianceOperations;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using P =
    Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

/*
 * STEP240EEB_LIVE_RECIPIENT_AUTHORITY
 *
 * Compliance Operations notification routing is configuration,
 * not authorization.
 *
 * Configured principals remain durable Change Review provenance,
 * while this authority resolves only users that still possess
 * live effective authority at materialization time.
 */
public class ComplianceOperationsRecipientAuthority
{
    private readonly ArtyDbContext
        _controlDb;

    private readonly string
        _requiredPermission;

    /*
     * Optional canonical domain permission that must survive the
     * same AccessPermissionPolicy ceiling as the Compliance
     * Operations permission.
     *
     * Example:
     * Finding notification routing requires both:
     * - Compliance Operations workspace + subject visibility; and
     * - ArtyPermissions.Finding.View.
     */
    private readonly string?
        _requiredCompanionPermission;

    /*
     * Some shared routing surfaces require only the canonical
     * subject-view permission plus a companion domain permission,
     * rather than a fixed Compliance Operations action.
     *
     * This remains fail-closed and still evaluates the same
     * AccessPermissionPolicy and ComplianceOperationsPermissionCatalog.
     */
    private readonly bool
        _subjectViewOnly;

    /*
     * STEP240FEB_SHARED_LIVE_RECIPIENT_AUTHORITY
     *
     * The authority calculation is shared by Change Reviews and
     * Scheduled Reviews. The caller supplies the canonical action
     * permission; target membership, provider delegation, role
     * expansion, external-grant ceilings, and subject authority
     * continue to be evaluated from live control-plane state.
     */
    public ComplianceOperationsRecipientAuthority(
        ArtyDbContext controlDb,
        string requiredPermission,
        string? requiredCompanionPermission = null,
        bool subjectViewOnly = false)
    {
        _controlDb =
            controlDb ??
            throw new ArgumentNullException(
                nameof(controlDb));

        _requiredPermission =
            !string.IsNullOrWhiteSpace(
                requiredPermission)
                ? requiredPermission
                : throw new ArgumentException(
                    "A canonical Compliance Operations permission is required.",
                    nameof(requiredPermission));

        if (
            requiredCompanionPermission is not null &&
            string.IsNullOrWhiteSpace(
                requiredCompanionPermission))
        {
            throw new ArgumentException(
                "A companion permission cannot be empty or whitespace.",
                nameof(requiredCompanionPermission));
        }

        _requiredCompanionPermission =
            requiredCompanionPermission?
                .Trim();

        _subjectViewOnly =
            subjectViewOnly;
    }

    public async Task<IReadOnlyList<Guid>>
        ResolveEligibleUsersAsync(
            IReadOnlyList<
                ComplianceSettingsPrincipalReference> principals,
            Guid targetOrganizationId,
            string subject,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            principals);

        if (targetOrganizationId == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(
                nameof(targetOrganizationId));
        }

        if (string.IsNullOrWhiteSpace(subject))
        {
            return [];
        }

        var result =
            new HashSet<Guid>();

        foreach (var principal in principals)
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            if (
                string.Equals(
                    principal.Kind,
                    ComplianceSettingsPrincipalKinds.User,
                    StringComparison.Ordinal))
            {
                if (
                    await IsEligibleExplicitUserAsync(
                        principal,
                        targetOrganizationId,
                        subject,
                        cancellationToken))
                {
                    result.Add(
                        principal.Id);
                }

                continue;
            }

            if (
                string.Equals(
                    principal.Kind,
                    ComplianceSettingsPrincipalKinds.Role,
                    StringComparison.Ordinal))
            {
                if (
                    principal.OrganizationId ==
                        Guid.Empty ||
                    principal.Id ==
                        Guid.Empty)
                {
                    continue;
                }

                /*
                 * Role principals are routing selectors only.
                 * Every expanded human is independently checked
                 * against live direct/delegated target authority.
                 */
                var memberUserIds =
                    await _controlDb
                        .OrganizationMemberships
                        .AsNoTracking()
                        .Where(
                            value =>
                                value.OrganizationId ==
                                    principal.OrganizationId &&
                                value.RoleId ==
                                    principal.Id &&
                                value.User.IsActive &&
                                value.Organization.IsActive)
                        .Select(
                            value =>
                                value.UserId)
                        .ToArrayAsync(
                            cancellationToken);

                foreach (
                    var memberUserId
                    in memberUserIds)
                {
                    if (
                        !Guid.TryParse(
                            memberUserId,
                            out var parsedUserId))
                    {
                        continue;
                    }

                    if (
                        await IsEligibleUserAsync(
                            parsedUserId,
                            principal.OrganizationId,
                            targetOrganizationId,
                            subject,
                            cancellationToken))
                    {
                        result.Add(
                            parsedUserId);
                    }
                }

                continue;
            }

            /*
             * Unsupported configured principal shapes fail closed.
             * A malformed routing configuration must never broaden
             * notification visibility.
             */
            throw new InvalidOperationException(
                $"Unsupported Compliance Operations recipient principal kind '{principal.Kind}'.");
        }

        return result
            .OrderBy(
                value =>
                    value)
            .ToArray();
    }

    public async Task<bool>
        IsEligibleExplicitUserAsync(
            ComplianceSettingsPrincipalReference? principal,
            Guid targetOrganizationId,
            string subject,
            CancellationToken cancellationToken = default)
    {
        if (
            principal is null ||
            !string.Equals(
                principal.Kind,
                ComplianceSettingsPrincipalKinds.User,
                StringComparison.Ordinal) ||
            principal.Id ==
                Guid.Empty ||
            principal.OrganizationId ==
                Guid.Empty ||
            targetOrganizationId ==
                Guid.Empty ||
            string.IsNullOrWhiteSpace(subject))
        {
            return false;
        }

        return await IsEligibleUserAsync(
            principal.Id,
            principal.OrganizationId,
            targetOrganizationId,
            subject,
            cancellationToken);
    }

    private async Task<bool>
        IsEligibleUserAsync(
            Guid userId,
            Guid principalOrganizationId,
            Guid targetOrganizationId,
            string subject,
            CancellationToken cancellationToken)
    {
        if (
            userId == Guid.Empty ||
            principalOrganizationId ==
                Guid.Empty ||
            targetOrganizationId ==
                Guid.Empty)
        {
            return false;
        }

        if (
            principalOrganizationId ==
            targetOrganizationId)
        {
            return await
                HasLiveDirectAuthorityAsync(
                    userId,
                    targetOrganizationId,
                    subject,
                    cancellationToken);
        }

        return await
            HasLiveProviderDelegatedAuthorityAsync(
                userId,
                principalOrganizationId,
                targetOrganizationId,
                subject,
                cancellationToken);
    }

    private async Task<bool>
        HasLiveDirectAuthorityAsync(
            Guid userId,
            Guid targetOrganizationId,
            string subject,
            CancellationToken cancellationToken)
    {
        var canonicalUserId =
            userId.ToString("D");

        var membership =
            await _controlDb
                .OrganizationMemberships
                .AsNoTracking()
                .Include(
                    value =>
                        value.User)
                .Include(
                    value =>
                        value.Organization)
                .Include(
                    value =>
                        value.Role)
                    .ThenInclude(
                        value =>
                            value.RolePermissions)
                        .ThenInclude(
                            value =>
                                value.Permission)
                .SingleOrDefaultAsync(
                    value =>
                        value.UserId ==
                            canonicalUserId &&
                        value.OrganizationId ==
                            targetOrganizationId,
                    cancellationToken);

        if (
            membership is null ||
            membership.User is null ||
            !membership.User.IsActive ||
            membership.Organization is null ||
            !membership.Organization.IsActive ||
            membership.Role is null)
        {
            return false;
        }

        return HasSubjectAuthority(
            AccessPath.DirectMember,
            designation:
                null,
            membership.Role
                .RolePermissions
                .Select(
                    value =>
                        value.Permission.Name),
            subject);
    }

    private async Task<bool>
        HasLiveProviderDelegatedAuthorityAsync(
            Guid userId,
            Guid actorOrganizationId,
            Guid targetOrganizationId,
            string subject,
            CancellationToken cancellationToken)
    {
        var canonicalUserId =
            userId.ToString("D");

        /*
         * Canonical delegated authority requires the user to remain
         * an active member of the provider/actor organization.
         */
        var activeActorMembership =
            await _controlDb
                .OrganizationMemberships
                .AsNoTracking()
                .AnyAsync(
                    value =>
                        value.UserId ==
                            canonicalUserId &&
                        value.OrganizationId ==
                            actorOrganizationId &&
                        value.User.IsActive &&
                        value.Organization.IsActive,
                    cancellationToken);

        if (!activeActorMembership)
        {
            return false;
        }

        var now =
            DateTime.UtcNow;

        /*
         * A recipient may have multiple historical grants. Evaluate
         * every current organization-scoped ProviderDelegated grant
         * and accept the user only when at least one remains fully
         * live and authorized for this Change Review subject.
         */
        var grants =
            await _controlDb
                .ThirdPartyAccessGrants
                .AsNoTracking()
                .Include(
                    value =>
                        value.User)
                .Include(
                    value =>
                        value.TargetOrganization)
                .Include(
                    value =>
                        value.ActorOrganization)
                .Include(
                    value =>
                        value.OrganizationRelationship)
                .Include(
                    value =>
                        value.Role)
                    .ThenInclude(
                        value =>
                            value.RolePermissions)
                        .ThenInclude(
                            value =>
                                value.Permission)
                .Where(
                    value =>
                        value.UserId ==
                            canonicalUserId &&
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.ActorOrganizationId ==
                            actorOrganizationId &&
                        value.AccessPath ==
                            AccessPath.ProviderDelegated &&
                        !value.AssessmentId.HasValue)
                .ToArrayAsync(
                    cancellationToken);

        foreach (var grant in grants)
        {
            var relationship =
                grant.OrganizationRelationship;

            if (
                !grant.IsActive ||
                grant.RevokedAtUtc.HasValue ||
                grant.EffectiveFromUtc >
                    now ||
                (
                    grant.ExpiresAtUtc.HasValue &&
                    grant.ExpiresAtUtc.Value <=
                        now
                ) ||
                grant.User is null ||
                !grant.User.IsActive ||
                grant.TargetOrganization is null ||
                !grant.TargetOrganization.IsActive ||
                grant.ActorOrganization is null ||
                !grant.ActorOrganization.IsActive ||
                grant.Role is null ||
                relationship is null)
            {
                continue;
            }

            if (
                !relationship.IsActive ||
                relationship.RevokedAtUtc.HasValue ||
                relationship.EffectiveFromUtc >
                    now ||
                (
                    relationship.ExpiresAtUtc
                        .HasValue &&
                    relationship.ExpiresAtUtc
                        .Value <= now
                ) ||
                relationship.RelationshipType !=
                    OrganizationRelationshipType
                        .ProviderClient ||
                relationship.SourceOrganizationId !=
                    actorOrganizationId ||
                relationship.TargetOrganizationId !=
                    targetOrganizationId)
            {
                continue;
            }

            if (
                HasSubjectAuthority(
                    AccessPath.ProviderDelegated,
                    grant.Designation,
                    grant.Role
                        .RolePermissions
                        .Select(
                            value =>
                                value.Permission.Name),
                    subject))
            {
                return true;
            }
        }

        return false;
    }
    private bool HasSubjectAuthority(
        AccessPath accessPath,
        AccessDesignation? designation,
        IEnumerable<string> rolePermissions,
        string subject) =>
        HasSubjectAuthorityForPermission(
            accessPath,
            designation,
            rolePermissions,
            _requiredPermission,
            subject,
            _requiredCompanionPermission,
            _subjectViewOnly);

    internal static bool HasSubjectAuthorityForPermission(
        AccessPath accessPath,
        AccessDesignation? designation,
        IEnumerable<string> rolePermissions,
        string requiredPermission,
        string subject,
        string? requiredCompanionPermission = null,
        bool subjectViewOnly = false)
    {
        var effectivePermissions =
            AccessPermissionPolicy.Apply(
                accessPath,
                designation,
                rolePermissions);

        var hasComplianceOperationsAuthority =
            subjectViewOnly
                ? HasSubjectViewAuthority(
                    effectivePermissions,
                    subject)
                : ComplianceOperationsPermissionCatalog
                    .CanAccessSubject(
                        effectivePermissions,
                        requiredPermission,
                        subject);

        if (!hasComplianceOperationsAuthority)
        {
            return false;
        }

        /*
         * Companion permissions are evaluated only after the same
         * access-path/designation ceiling has been applied. This keeps
         * configured responsibility from becoming an authorization
         * bypass for ProviderDelegated or ExternalGrant access.
         */
        return
            requiredCompanionPermission is null ||
            effectivePermissions.Contains(
                requiredCompanionPermission,
                StringComparer.Ordinal);
    }

    private static bool HasSubjectViewAuthority(
        IEnumerable<string> effectivePermissions,
        string subject)
    {
        var subjectView =
            ComplianceOperationsPermissionCatalog
                .SubjectView(
                    subject);

        return
            subjectView is not null &&
            ComplianceOperationsPermissionCatalog
                .IsGranted(
                    effectivePermissions,
                    subjectView);
    }
}

/*
 * Compatibility façade for the established Change Review call sites.
 * Existing behavior remains ChangeReviews.View.
 */
public sealed class
    ComplianceChangeReviewRecipientAuthority
    : ComplianceOperationsRecipientAuthority
{
    public ComplianceChangeReviewRecipientAuthority(
        ArtyDbContext controlDb)
        : base(
            controlDb,
            P.ChangeReviews.View)
    {
    }

    internal static bool
        HasSubjectViewAuthority(
            AccessPath accessPath,
            AccessDesignation? designation,
            IEnumerable<string> rolePermissions,
            string subject) =>
        HasSubjectAuthorityForPermission(
            accessPath,
            designation,
            rolePermissions,
            P.ChangeReviews.View,
            subject);
}

/*
 * STEP240GHB_FINDING_LIVE_RECIPIENT_AUTHORITY
 *
 * AssessmentFinding.AssignedPrincipal* is durable responsibility
 * provenance only. Notification recipients are always resolved through
 * the same live direct/provider-delegated authority engine used by the
 * rest of Compliance Operations.
 *
 * Finding.View is required in addition to the subject-specific
 * Compliance Operations view permission enforced by CanAccessSubject.
 */
public sealed class
    ComplianceOperationsFindingRecipientAuthority
    : ComplianceOperationsRecipientAuthority
{
    public ComplianceOperationsFindingRecipientAuthority(
        ArtyDbContext controlDb)
        : base(
            controlDb,
            P.Workspace.View,
            ArtyPermissions.Finding.View,
            subjectViewOnly:
                true)
    {
    }

    internal static bool
        HasSubjectViewAuthority(
            AccessPath accessPath,
            AccessDesignation? designation,
            IEnumerable<string> rolePermissions,
            string subject) =>
        HasSubjectAuthorityForPermission(
            accessPath,
            designation,
            rolePermissions,
            P.Workspace.View,
            subject,
            ArtyPermissions.Finding.View,
            subjectViewOnly:
                true);
}