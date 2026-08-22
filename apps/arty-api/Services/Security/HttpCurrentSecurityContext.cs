using System.Security.Claims;
using Arty.Api.Data;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Security;

public sealed class HttpCurrentSecurityContext : ICurrentSecurityContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ArtyDbContext _dbContext;

    public HttpCurrentSecurityContext(
        IHttpContextAccessor httpContextAccessor,
        ArtyDbContext dbContext)
    {
        _httpContextAccessor = httpContextAccessor;
        _dbContext = dbContext;
    }

    public async Task<ActiveSecurityContext?> GetCurrentAsync(
        CancellationToken cancellationToken = default)
    {
        var principal =
            _httpContextAccessor.HttpContext?.User;

        if (principal?.Identity?.IsAuthenticated != true)
        {
            return null;
        }

        var userIdValue =
            principal.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? principal.FindFirst("sub")?.Value;

        var targetOrganizationIdValue =
            principal.FindFirst("targetOrganizationId")?.Value;

        if (string.IsNullOrWhiteSpace(userIdValue) ||
            !Guid.TryParse(userIdValue, out var userId) ||
            !Guid.TryParse(
                targetOrganizationIdValue,
                out var targetOrganizationId))
        {
            return null;
        }

        var accessPathValue =
            principal.FindFirst("accessPath")?.Value;

        if (string.IsNullOrWhiteSpace(accessPathValue) ||
            !Enum.TryParse<AccessPath>(
                accessPathValue,
                ignoreCase: true,
                out var accessPath))
        {
            return null;
        }

        if (accessPath == AccessPath.DirectMember)
        {
            return await GetDirectMemberContextAsync(
                userIdValue,
                userId,
                targetOrganizationId,
                cancellationToken);
        }

        var accessGrantIdValue =
            principal.FindFirst("accessGrantId")?.Value;

        if (!Guid.TryParse(
                accessGrantIdValue,
                out var accessGrantId))
        {
            return null;
        }

        return await GetDelegatedContextAsync(
            userIdValue,
            userId,
            targetOrganizationId,
            accessPath,
            accessGrantId,
            cancellationToken);
    }

    private async Task<ActiveSecurityContext?>
        GetDirectMemberContextAsync(
            string userIdValue,
            Guid userId,
            Guid organizationId,
            CancellationToken cancellationToken)
    {
        var membership =
            await _dbContext.OrganizationMemberships
                .AsNoTracking()
                .Include(x => x.User)
                .Include(x => x.Organization)
                .Include(x => x.Role)
                    .ThenInclude(x => x.RolePermissions)
                        .ThenInclude(x => x.Permission)
                .SingleOrDefaultAsync(
                    x =>
                        x.UserId == userIdValue &&
                        x.OrganizationId == organizationId,
                    cancellationToken);

        if (membership is null ||
            !membership.User.IsActive ||
            !membership.Organization.IsActive)
        {
            return null;
        }

        var permissions =
            AccessPermissionPolicy.Apply(
                AccessPath.DirectMember,
                designation: null,
                membership.Role.RolePermissions
                    .Select(x => x.Permission.Name));

        return new ActiveSecurityContext(
            UserId: userId,
            TargetOrganizationId: organizationId,
            ActorOrganizationId: organizationId,
            AssessmentId: null,
            AccessPath: AccessPath.DirectMember,
            Designation: null,
            AccessGrantId: null,
            Permissions: permissions);
    }

    private async Task<ActiveSecurityContext?>
        GetDelegatedContextAsync(
            string userIdValue,
            Guid userId,
            Guid targetOrganizationId,
            AccessPath accessPath,
            Guid accessGrantId,
            CancellationToken cancellationToken)
    {
        var grant =
            await _dbContext.ThirdPartyAccessGrants
                .AsNoTracking()
                .Include(x => x.User)
                .Include(x => x.TargetOrganization)
                .Include(x => x.ActorOrganization)
                .Include(x => x.OrganizationRelationship)
                .Include(x => x.Role)
                    .ThenInclude(x => x.RolePermissions)
                        .ThenInclude(x => x.Permission)
                .SingleOrDefaultAsync(
                    x =>
                        x.Id == accessGrantId &&
                        x.UserId == userIdValue &&
                        x.TargetOrganizationId ==
                            targetOrganizationId &&
                        x.AccessPath == accessPath,
                    cancellationToken);

        if (grant is null)
        {
            return null;
        }

        var now = DateTime.UtcNow;

        if (!grant.IsActive ||
            grant.RevokedAtUtc.HasValue ||
            grant.EffectiveFromUtc > now ||
            (grant.ExpiresAtUtc.HasValue &&
             grant.ExpiresAtUtc.Value <= now) ||
            !grant.User.IsActive ||
            !grant.TargetOrganization.IsActive)
        {
            return null;
        }

        if (grant.ActorOrganization is not null &&
            !grant.ActorOrganization.IsActive)
        {
            return null;
        }

        if (accessPath == AccessPath.ProviderDelegated)
        {
            if (!grant.ActorOrganizationId.HasValue ||
                !grant.OrganizationRelationshipId.HasValue ||
                grant.OrganizationRelationship is null)
            {
                return null;
            }

            var relationship =
                grant.OrganizationRelationship;

            if (!relationship.IsActive ||
                relationship.RevokedAtUtc.HasValue ||
                relationship.EffectiveFromUtc > now ||
                (relationship.ExpiresAtUtc.HasValue &&
                 relationship.ExpiresAtUtc.Value <= now) ||
                relationship.RelationshipType !=
                    OrganizationRelationshipType.ProviderClient ||
                relationship.SourceOrganizationId !=
                    grant.ActorOrganizationId.Value ||
                relationship.TargetOrganizationId !=
                    grant.TargetOrganizationId)
            {
                return null;
            }

            var actorMembershipExists =
                await _dbContext.OrganizationMemberships
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.UserId == userIdValue &&
                            x.OrganizationId ==
                                grant.ActorOrganizationId.Value &&
                            x.User.IsActive &&
                            x.Organization.IsActive,
                        cancellationToken);

            if (!actorMembershipExists)
            {
                return null;
            }
        }
        else if (accessPath == AccessPath.ExternalGrant)
        {
            if (
                !AccessPermissionPolicy
                    .IsValidExternalGrantShape(
                        grant.Designation,
                        grant.ActorOrganizationId,
                        grant.OrganizationRelationshipId))
            {
                return null;
            }
        }
        else
        {
            return null;
        }

        var permissions =
            AccessPermissionPolicy.Apply(
                grant.AccessPath,
                grant.Designation,
                grant.Role.RolePermissions
                    .Select(x => x.Permission.Name));

        return new ActiveSecurityContext(
            UserId: userId,
            TargetOrganizationId:
                grant.TargetOrganizationId,
            ActorOrganizationId:
                grant.ActorOrganizationId,
            AssessmentId: grant.AssessmentId,
            AccessPath:
                grant.AccessPath,
            Designation:
                grant.Designation,
            AccessGrantId:
                grant.Id,
            Permissions:
                permissions);
    }
}
