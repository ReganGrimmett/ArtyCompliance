using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Administration;

/// <summary>
/// Read projections over canonical application principals. This service never
/// provisions identities, grants roles, reads inventory, or calls an identity provider.
/// </summary>
public sealed class ApplicationUserDirectoryService(
    ArtyDbContext db,
    ICurrentSecurityContext securityContext)
{
    private const int MaximumAssignments = 200;

    public async Task<ApplicationUserDirectoryResult> ListAsync(
        ApplicationUserDirectoryTarget target,
        ApplicationUserDirectoryQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var authority = await RequireAsync(target, cancellationToken);
        var normalized = Normalize(query);
        var now = DateTime.UtcNow;
        var activeGrants = ActiveGrants(target.Id, now);
        var users = RelatedUsers(target.Id);

        if (normalized.Search is not null)
        {
            var search = normalized.Search.ToUpperInvariant();
            users = users.Where(user =>
                user.DisplayName.ToUpper().Contains(search) ||
                (user.Email != null && user.Email.ToUpper().Contains(search)));
        }

        if (normalized.RoleId.HasValue)
        {
            var roleId = normalized.RoleId.Value;
            users = users.Where(user =>
                db.OrganizationMemberships.Any(member =>
                    member.OrganizationId == target.Id &&
                    member.UserId == user.Id && member.RoleId == roleId) ||
                db.ThirdPartyAccessGrants.Any(grant =>
                    grant.TargetOrganizationId == target.Id &&
                    grant.UserId == user.Id && grant.RoleId == roleId));
        }

        var projected = users.Select(user => new
        {
            user.Id,
            user.DisplayName,
            user.Email,
            HasDirectMembership = db.OrganizationMemberships.Any(member =>
                member.OrganizationId == target.Id && member.UserId == user.Id),
            HasActiveAccess = user.IsActive &&
                (db.OrganizationMemberships.Any(member =>
                    member.OrganizationId == target.Id && member.UserId == user.Id) ||
                 activeGrants.Any(grant => grant.UserId == user.Id)),
            PrimaryRoleName = db.OrganizationMemberships
                .Where(member => member.OrganizationId == target.Id && member.UserId == user.Id)
                .Select(member => member.Role.Name).FirstOrDefault() ??
                activeGrants.Where(grant => grant.UserId == user.Id)
                    .OrderBy(grant => grant.Role.Name).ThenBy(grant => grant.Id)
                    .Select(grant => grant.Role.Name).FirstOrDefault(),
            ActiveAssignmentCount = user.IsActive
                ? db.OrganizationMemberships.Count(member =>
                    member.OrganizationId == target.Id && member.UserId == user.Id) +
                  activeGrants.Count(grant => grant.UserId == user.Id)
                : 0
        });

        if (normalized.Status == "Active")
            projected = projected.Where(user => user.HasActiveAccess);
        else if (normalized.Status == "Inactive")
            projected = projected.Where(user => !user.HasActiveAccess);

        var count = await projected.CountAsync(cancellationToken);
        var ordered = normalized.Sort == "email"
            ? normalized.Descending
                ? projected.OrderByDescending(user => user.Email).ThenBy(user => user.Id)
                : projected.OrderBy(user => user.Email).ThenBy(user => user.Id)
            : normalized.Descending
                ? projected.OrderByDescending(user => user.DisplayName).ThenBy(user => user.Id)
                : projected.OrderBy(user => user.DisplayName).ThenBy(user => user.Id);

        var rows = await ordered
            .Skip((normalized.Page - 1) * normalized.PageSize)
            .Take(normalized.PageSize)
            .ToArrayAsync(cancellationToken);

        await RequireAsync(target, cancellationToken);
        return new(target.Kind, target.Id, authority.TargetName, now,
            normalized.Page, normalized.PageSize, count,
            rows.Select(user => new ApplicationUserDirectoryItem(
                user.Id, Display(user.DisplayName), user.Email, user.HasActiveAccess,
                user.PrimaryRoleName, user.ActiveAssignmentCount, user.HasDirectMembership))
                .ToArray());
    }

    public async Task<ApplicationUserDirectoryDetail> DetailAsync(
        ApplicationUserDirectoryTarget target,
        string userId,
        CancellationToken cancellationToken = default)
    {
        var authority = await RequireAsync(target, cancellationToken);
        ValidateUserId(userId);
        var now = DateTime.UtcNow;
        var user = await RelatedUsers(target.Id)
            .SingleOrDefaultAsync(value => value.Id == userId, cancellationToken)
            ?? throw Error(404, "users.directory.not_found",
                "The application user was not found in this target.");

        var membership = await db.OrganizationMemberships.AsNoTracking()
            .Include(value => value.Role).ThenInclude(value => value.RolePermissions)
                .ThenInclude(value => value.Permission)
            .SingleOrDefaultAsync(value =>
                value.OrganizationId == target.Id && value.UserId == userId,
                cancellationToken);

        var grantsQuery = db.ThirdPartyAccessGrants.AsNoTracking()
            .Where(value => value.TargetOrganizationId == target.Id && value.UserId == userId);
        var grantCount = await grantsQuery.CountAsync(cancellationToken);
        var activeIds = ActiveGrants(target.Id, now)
            .Where(value => value.UserId == userId).Select(value => value.Id);
        var hasActiveGrant = await activeIds.AnyAsync(cancellationToken);

        // Active access first, then history. The response is explicitly bounded.
        var grants = await grantsQuery
            .Include(value => value.Role).ThenInclude(value => value.RolePermissions)
                .ThenInclude(value => value.Permission)
            .Include(value => value.ActorOrganization)
            .OrderByDescending(value => activeIds.Contains(value.Id))
            .ThenByDescending(value => value.CreatedAtUtc).ThenBy(value => value.Id)
            .Take(MaximumAssignments - (membership is null ? 0 : 1))
            .ToArrayAsync(cancellationToken);
        var returnedIds = grants.Select(value => value.Id).ToArray();
        var activeReturnedIds = (await activeIds.Where(id => returnedIds.Contains(id))
            .ToArrayAsync(cancellationToken)).ToHashSet();

        var assignments = new List<ApplicationUserAccessAssignment>();
        if (membership is not null)
        {
            assignments.Add(new(membership.Id, AccessPath.DirectMember.ToString(),
                Display(membership.Role.Name), membership.RoleId, authority.TargetName,
                null, null, user.IsActive, membership.CreatedAtUtc, null, null, null,
                RolePermissions(AccessPath.DirectMember, null, membership.Role, user.IsActive)));
        }

        assignments.AddRange(grants.Select(grant =>
        {
            var active = activeReturnedIds.Contains(grant.Id);
            return new ApplicationUserAccessAssignment(
                grant.Id, grant.AccessPath.ToString(), Display(grant.Role.Name),
                grant.RoleId, grant.ActorOrganization?.Name, grant.AssessmentId,
                grant.Designation?.ToString(), active, grant.CreatedAtUtc,
                grant.EffectiveFromUtc, grant.ExpiresAtUtc, grant.RevokedAtUtc,
                RolePermissions(grant.AccessPath, grant.Designation, grant.Role, active));
        }));

        // Do not disclose other organizations attached to the same global User.
        // Authentication links are shown only through the target's own authority
        // or an active provider-delegated access path for this particular user.
        var permittedActorIds = ActiveGrants(target.Id, now)
            .Where(grant => grant.UserId == userId &&
                grant.AccessPath == AccessPath.ProviderDelegated &&
                grant.ActorOrganizationId.HasValue)
            .Select(grant => grant.ActorOrganizationId!.Value);
        var authentication = await (
            from identity in db.UserExternalIdentities.AsNoTracking()
            join provider in db.OrganizationIdentityProviders.AsNoTracking()
                on new { identity.ProviderType, identity.Issuer, identity.ExternalTenantId }
                equals new { provider.ProviderType, provider.Issuer, provider.ExternalTenantId }
            where identity.UserId == userId &&
                (provider.OrganizationId == target.Id ||
                 permittedActorIds.Contains(provider.OrganizationId))
            orderby provider.Organization.Name, identity.ProviderType, identity.Id
            select new
            {
                identity.ProviderType,
                OrganizationName = provider.Organization.Name,
                Enabled = provider.IsEnabled && provider.Organization.IsActive,
                identity.CreatedAtUtc
            }).Take(50).ToArrayAsync(cancellationToken);

        await RequireAsync(target, cancellationToken);
        var total = grantCount + (membership is null ? 0 : 1);
        return new(target.Kind, target.Id, authority.TargetName, now, user.Id,
            Display(user.DisplayName), user.Email, user.IsActive,
            user.IsActive && (membership is not null || hasActiveGrant),
            user.CreatedAtUtc, total, total > assignments.Count,
            assignments.ToArray(),
            authentication.Select(link => new ApplicationUserAuthenticationLink(
                ProviderDisplay(link.ProviderType), link.OrganizationName,
                link.Enabled, link.CreatedAtUtc)).ToArray());
    }

    public async Task<ApplicationPrincipalOptions> OptionsAsync(
        ApplicationUserDirectoryTarget target,
        string kind,
        string? search,
        int take = 25,
        CancellationToken cancellationToken = default)
    {
        await RequireAsync(target, cancellationToken);
        if (kind is not ("User" or "Role"))
            throw Error(400, "users.directory.selector_kind_invalid",
                "The selector must request application users or assigned Arty roles.");
        if (take is < 1 or > 50)
            throw Error(400, "users.directory.selector_limit_invalid",
                "The selector limit must be between 1 and 50.");
        var normalizedSearch = Search(search)?.ToUpperInvariant();
        ApplicationPrincipalOption[] items;

        if (kind == "User")
        {
            // Administrative principal selection is narrower than history:
            // active direct members only. Consumer-specific delegation or external
            // grants must be authorized by that consumer, not inferred here.
            var members = db.OrganizationMemberships.AsNoTracking()
                .Where(member => member.OrganizationId == target.Id &&
                    member.User.IsActive && member.Organization.IsActive);
            if (normalizedSearch is not null)
                members = members.Where(member =>
                    member.User.DisplayName.ToUpper().Contains(normalizedSearch) ||
                    (member.User.Email != null &&
                     member.User.Email.ToUpper().Contains(normalizedSearch)));
            items = await members.OrderBy(member => member.User.DisplayName)
                .ThenBy(member => member.UserId).Take(take)
                .Select(member => new ApplicationPrincipalOption(
                    "User", member.UserId, member.User.DisplayName, member.User.Email))
                .ToArrayAsync(cancellationToken);
        }
        else
        {
            // This is an assigned-role filter, not a role-grant authorization API.
            var roleIds = db.OrganizationMemberships.AsNoTracking()
                .Where(member => member.OrganizationId == target.Id).Select(member => member.RoleId)
                .Union(db.ThirdPartyAccessGrants.AsNoTracking()
                    .Where(grant => grant.TargetOrganizationId == target.Id).Select(grant => grant.RoleId));
            var roles = db.ArtyRoles.AsNoTracking().Where(role => roleIds.Contains(role.Id));
            if (normalizedSearch is not null)
                roles = roles.Where(role => role.Name.ToUpper().Contains(normalizedSearch));
            items = await roles.OrderBy(role => role.Name).ThenBy(role => role.Id).Take(take)
                .Select(role => new ApplicationPrincipalOption(
                    "Role", role.Id.ToString(), role.Name, role.Description))
                .ToArrayAsync(cancellationToken);
        }

        await RequireAsync(target, cancellationToken);
        return new(target.Kind, target.Id, kind, items);
    }

    private IQueryable<User> RelatedUsers(Guid targetId) =>
        db.Users.AsNoTracking().Where(user =>
            db.OrganizationMemberships.Any(member =>
                member.OrganizationId == targetId && member.UserId == user.Id) ||
            db.ThirdPartyAccessGrants.Any(grant =>
                grant.TargetOrganizationId == targetId && grant.UserId == user.Id));

    private IQueryable<ThirdPartyAccessGrant> ActiveGrants(Guid targetId, DateTime now) =>
        db.ThirdPartyAccessGrants.AsNoTracking().Where(grant =>
            grant.TargetOrganizationId == targetId && grant.IsActive &&
            grant.RevokedAtUtc == null && grant.EffectiveFromUtc <= now &&
            (grant.ExpiresAtUtc == null || grant.ExpiresAtUtc > now) &&
            grant.User.IsActive && grant.TargetOrganization.IsActive &&
            (
                (grant.AccessPath == AccessPath.ExternalGrant &&
                 grant.Designation != null && grant.ActorOrganizationId == null &&
                 grant.OrganizationRelationshipId == null) ||
                (grant.AccessPath == AccessPath.ProviderDelegated &&
                 grant.ActorOrganizationId != null && grant.ActorOrganization != null &&
                 grant.ActorOrganization.IsActive && grant.OrganizationRelationship != null &&
                 grant.OrganizationRelationship.IsActive &&
                 grant.OrganizationRelationship.RevokedAtUtc == null &&
                 grant.OrganizationRelationship.EffectiveFromUtc <= now &&
                 (grant.OrganizationRelationship.ExpiresAtUtc == null ||
                  grant.OrganizationRelationship.ExpiresAtUtc > now) &&
                 grant.OrganizationRelationship.RelationshipType ==
                    OrganizationRelationshipType.ProviderClient &&
                 grant.OrganizationRelationship.SourceOrganizationId == grant.ActorOrganizationId &&
                 grant.OrganizationRelationship.TargetOrganizationId == targetId &&
                 db.OrganizationMemberships.Any(member =>
                    member.UserId == grant.UserId &&
                    member.OrganizationId == grant.ActorOrganizationId &&
                    member.User.IsActive && member.Organization.IsActive))
            ));

    /// <summary>Reuses the directory's current target, membership, grant and
    /// assessment-scope checks. Managing an identity preview never grants roles.</summary>
    public async Task<ActiveSecurityContext> RequireManagementAsync(
        ApplicationUserDirectoryTarget target,
        CancellationToken cancellationToken = default)
    {
        var authority = await RequireAsync(target, cancellationToken);
        var current = authority.Current;
        if (!current.HasPermission(ArtyPermissions.Users.Manage))
            throw Error(403, "users.directory.manage_denied",
                "Application user management permission is required.");
        if (current.AccessPath == AccessPath.ProviderDelegated)
        {
            var actorCanManage = await db.OrganizationMemberships.AsNoTracking()
                .AnyAsync(member => member.UserId == current.UserId.ToString() &&
                    member.OrganizationId == current.ActorOrganizationId &&
                    member.User.IsActive && member.Organization.IsActive &&
                    member.Role.RolePermissions.Any(permission =>
                        permission.Permission.Name == ArtyPermissions.Users.Manage),
                    cancellationToken);
            if (!actorCanManage)
                throw Error(403, "users.directory.actor_manage_denied",
                    "The provider membership does not permit application user management.");
        }
        return current;
    }

    private async Task<DirectoryAuthority> RequireAsync(
        ApplicationUserDirectoryTarget target, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (target.Id == Guid.Empty || target.Kind is not ("Organization" or "ProviderSelf"))
            throw Error(400, "users.directory.target_invalid", "An explicit valid target is required.");

        var current = await securityContext.GetCurrentAsync(cancellationToken);
        if (current is null || current.TargetOrganizationId != target.Id ||
            current.AssessmentId.HasValue ||
            current.AccessPath is not (AccessPath.DirectMember or AccessPath.ProviderDelegated) ||
            !current.HasPermission(ArtyPermissions.Users.View))
            throw Error(403, "users.directory.access_denied",
                "Application user access is not available for the active target.");

        if (current.AccessPath == AccessPath.DirectMember &&
            current.ActorOrganizationId != target.Id)
            throw Error(403, "users.directory.actor_mismatch", "The direct membership target is invalid.");

        if (target.Kind == "ProviderSelf" &&
            (current.AccessPath != AccessPath.DirectMember ||
             current.ActorOrganizationId != target.Id ||
             !current.HasPermission(ArtyPermissions.ProviderOperations.View)))
            throw Error(403, "users.directory.provider_self_denied",
                "Provider self administration requires the provider's own authorized membership.");

        if (current.AccessPath == AccessPath.ProviderDelegated)
        {
            if (target.Kind != "Organization" || !current.ActorOrganizationId.HasValue ||
                current.ActorOrganizationId == target.Id || !current.AccessGrantId.HasValue)
                throw Error(403, "users.directory.delegation_invalid", "The delegated target is invalid.");

            // A grant must not add an administrative permission the actor lacks.
            var actorHasView = await db.OrganizationMemberships.AsNoTracking()
                .AnyAsync(member => member.UserId == current.UserId.ToString() &&
                    member.OrganizationId == current.ActorOrganizationId &&
                    member.User.IsActive && member.Organization.IsActive &&
                    member.Role.RolePermissions.Any(permission =>
                        permission.Permission.Name == ArtyPermissions.Users.View),
                    cancellationToken);
            if (!actorHasView)
                throw Error(403, "users.directory.actor_permission_denied",
                    "The provider membership does not permit application user administration.");
        }

        var targetName = await db.Organizations.AsNoTracking()
            .Where(organization => organization.Id == target.Id && organization.IsActive)
            .Select(organization => organization.Name)
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw Error(403, "users.directory.target_unavailable", "The target is unavailable.");
        return new(targetName, current);
    }

    private static IReadOnlyList<ApplicationUserPermissionGrant> RolePermissions(
        AccessPath path, AccessDesignation? designation, ArtyRole role, bool active)
    {
        if (!active) return Array.Empty<ApplicationUserPermissionGrant>();
        var allowed = AccessPermissionPolicy.Apply(path, designation,
            role.RolePermissions.Select(value => value.Permission.Name));
        return role.RolePermissions.Select(value => value.Permission)
            .Where(permission => allowed.Contains(permission.Name))
            .GroupBy(permission => permission.Name, StringComparer.Ordinal)
            .Select(group => group.First())
            .OrderBy(permission => permission.Name, StringComparer.Ordinal)
            .Select(permission => new ApplicationUserPermissionGrant(permission.Name,
                string.IsNullOrWhiteSpace(permission.Description)
                    ? permission.Name.Replace('.', ' ').Replace('-', ' ')
                    : permission.Description))
            .ToArray();
    }

    private static NormalizedQuery Normalize(ApplicationUserDirectoryQuery query)
    {
        var page = query.Page ?? 1;
        var size = query.PageSize ?? 25;
        var status = query.Status ?? "All";
        var sort = query.Sort ?? "name";
        var direction = query.Direction ?? "asc";
        if (page is < 1 or > 100000 || size is < 1 or > 100 ||
            status is not ("All" or "Active" or "Inactive") ||
            sort is not ("name" or "email") || direction is not ("asc" or "desc") ||
            query.RoleId == Guid.Empty)
            throw Error(400, "users.directory.query_invalid", "The directory query is invalid.");
        return new(Search(query.Search), status, sort, direction == "desc",
            query.RoleId, page, size);
    }

    private static string? Search(string? search)
    {
        if (search?.Length > 200 || (search?.Any(char.IsControl) ?? false))
            throw Error(400, "users.directory.search_invalid",
                "Search must contain at most 200 characters and no control characters.");
        return string.IsNullOrWhiteSpace(search) ? null : search.Trim();
    }

    private static void ValidateUserId(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId) || userId.Length > 450 || userId.Any(char.IsControl))
            throw Error(400, "users.directory.user_id_invalid", "The application user identifier is invalid.");
    }

    private static string Display(string value) =>
        string.IsNullOrWhiteSpace(value) ? "Unnamed" : value;

    private static string ProviderDisplay(IdentityProviderType provider) =>
        provider == IdentityProviderType.MicrosoftEntra ? "Microsoft Entra ID" : provider.ToString();

    private static ApplicationUserDirectoryException Error(int status, string code, string message) =>
        new(status, code, message);

    private sealed record DirectoryAuthority(string TargetName, ActiveSecurityContext Current);
    private sealed record NormalizedQuery(
        string? Search, string Status, string Sort, bool Descending, Guid? RoleId, int Page, int PageSize);
}
