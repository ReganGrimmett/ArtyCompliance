using Arty.Application.Security;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Services.Authentication;
using Arty.Contracts.Identity;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Security;

public sealed class SecurityContextSelectionService
    : ISecurityContextSelectionService
{
    private readonly ArtyDbContext _dbContext;
    private readonly IJwtTokenService _jwtTokenService;

    public SecurityContextSelectionService(
        ArtyDbContext dbContext,
        IJwtTokenService jwtTokenService)
    {
        _dbContext = dbContext;
        _jwtTokenService = jwtTokenService;
    }

    public async Task<SecurityContextResponse?>
        SelectOrganizationAsync(
            string userId,
            Guid organizationId,
            CancellationToken cancellationToken = default)
    {
        var membership =
            await GetMembershipAsync(
                userId,
                organizationId,
                tenantId: null,
                cancellationToken);

        return CreateDirectResponse(
            membership);
    }

    public async Task<SecurityContextResponse?>
        SelectEntraOrganizationAsync(
            string userId,
            string tenantId,
            Guid organizationId,
            CancellationToken cancellationToken = default)
    {
        if (!TryNormalizeTenantId(
                tenantId,
                out var normalizedTenantId))
        {
            return null;
        }

        var membership =
            await GetMembershipAsync(
                userId,
                organizationId,
                normalizedTenantId,
                cancellationToken);

        return CreateDirectResponse(
            membership);
    }

    public async Task<SecurityContextResponse?>
        SelectWorkspaceAsync(
            string userId,
            SelectWorkspaceContextRequest request,
            CancellationToken cancellationToken = default)
    {
        return await SelectWorkspaceInternalAsync(
            userId,
            tenantId: null,
            request,
            cancellationToken);
    }

    public async Task<SecurityContextResponse?>
        SelectEntraWorkspaceAsync(
            string userId,
            string tenantId,
            SelectWorkspaceContextRequest request,
            CancellationToken cancellationToken = default)
    {
        if (!TryNormalizeTenantId(
                tenantId,
                out var normalizedTenantId))
        {
            return null;
        }

        return await SelectWorkspaceInternalAsync(
            userId,
            normalizedTenantId,
            request,
            cancellationToken);
    }

    private async Task<SecurityContextResponse?>
        SelectWorkspaceInternalAsync(
            string userId,
            string? tenantId,
            SelectWorkspaceContextRequest request,
            CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<AccessPath>(
                request.AccessPath,
                ignoreCase: true,
                out var accessPath))
        {
            return null;
        }

        if (accessPath == AccessPath.DirectMember)
        {
            var membership =
                await GetMembershipAsync(
                    userId,
                    request.TargetOrganizationId,
                    tenantId,
                    cancellationToken);

            return CreateDirectResponse(
                membership);
        }

        if (accessPath != AccessPath.ProviderDelegated &&
            accessPath != AccessPath.ExternalGrant)
        {
            return null;
        }

        if (!request.AccessGrantId.HasValue)
        {
            return null;
        }

        var grant =
            await GetValidGrantAsync(
                userId,
                request.TargetOrganizationId,
                accessPath,
                request.AccessGrantId.Value,
                tenantId,
                cancellationToken);

        return CreateDelegatedResponse(
            grant);
    }

    private async Task<OrganizationMembership?>
        GetMembershipAsync(
            string userId,
            Guid organizationId,
            string? tenantId,
            CancellationToken cancellationToken)
    {
        var query =
            _dbContext.OrganizationMemberships
                .AsNoTracking()
                .Include(x => x.User)
                .Include(x => x.Organization)
                    .ThenInclude(x => x.IdentityProviders)
                .Include(x => x.Role)
                    .ThenInclude(x => x.RolePermissions)
                        .ThenInclude(x => x.Permission)
                .Where(x =>
                    x.UserId == userId &&
                    x.OrganizationId ==
                        organizationId);

        if (tenantId is not null)
        {
            query =
                query.Where(x =>
                    x.Organization.IdentityProviders.Any(provider =>
                        provider.ProviderType ==
                            IdentityProviderType.MicrosoftEntra &&
                        provider.ExternalTenantId ==
                            tenantId &&
                        provider.IsEnabled));
        }

        return await query.SingleOrDefaultAsync(
            cancellationToken);
    }

    private async Task<ThirdPartyAccessGrant?>
        GetValidGrantAsync(
            string userId,
            Guid targetOrganizationId,
            AccessPath accessPath,
            Guid accessGrantId,
            string? tenantId,
            CancellationToken cancellationToken)
    {
        var grant =
            await _dbContext.ThirdPartyAccessGrants
                .AsNoTracking()
                .Include(x => x.User)
                .Include(x => x.TargetOrganization)
                .Include(x => x.ActorOrganization)
                    .ThenInclude(x => x!.IdentityProviders)
                .Include(x => x.OrganizationRelationship)
                .Include(x => x.Role)
                    .ThenInclude(x => x.RolePermissions)
                        .ThenInclude(x => x.Permission)
                .SingleOrDefaultAsync(
                    x =>
                        x.Id == accessGrantId &&
                        x.UserId == userId &&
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

        if (accessPath == AccessPath.ExternalGrant)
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

            return grant;
        }

        if (!grant.ActorOrganizationId.HasValue ||
            grant.ActorOrganization is null ||
            !grant.ActorOrganization.IsActive ||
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
                        x.UserId == userId &&
                        x.OrganizationId ==
                            grant.ActorOrganizationId.Value &&
                        x.User.IsActive &&
                        x.Organization.IsActive,
                    cancellationToken);

        if (!actorMembershipExists)
        {
            return null;
        }

        if (tenantId is not null)
        {
            var actorTenantMatches =
                grant.ActorOrganization.IdentityProviders
                    .Any(provider =>
                        provider.ProviderType ==
                            IdentityProviderType.MicrosoftEntra &&
                        provider.ExternalTenantId ==
                            tenantId &&
                        provider.IsEnabled);

            if (!actorTenantMatches)
            {
                return null;
            }
        }

        return grant;
    }

    private SecurityContextResponse? CreateDirectResponse(
        OrganizationMembership? membership)
    {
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
                        .Select(x => x.Permission.Name))
                .OrderBy(x => x)
                .ToList();

        var token =
            _jwtTokenService.GenerateToken(
                membership.User,
                membership.OrganizationId);

        return new SecurityContextResponse
        {
            OrganizationId =
                membership.OrganizationId,

            OrganizationName =
                membership.Organization.Name,

            TargetOrganizationId =
                membership.OrganizationId,

            TargetOrganizationName =
                membership.Organization.Name,

            ActorOrganizationId =
                membership.OrganizationId,

            ActorOrganizationName =
                membership.Organization.Name,

            Role =
                membership.Role.Name,

            AccessPath =
                AccessPath.DirectMember.ToString(),

            Designation =
                null,

            AccessGrantId =
                null,

            Token =
                token,

            Permissions =
                permissions
        };
    }

    private SecurityContextResponse? CreateDelegatedResponse(
        ThirdPartyAccessGrant? grant)
    {
        if (grant is null)
        {
            return null;
        }

        var permissions =
            AccessPermissionPolicy.Apply(
                    grant.AccessPath,
                    grant.Designation,
                    grant.Role.RolePermissions
                        .Select(x => x.Permission.Name))
                .OrderBy(x => x)
                .ToList();

        var token =
            _jwtTokenService.GenerateToken(
                grant.User,
                new JwtSecurityContext(
                    TargetOrganizationId:
                        grant.TargetOrganizationId,

                    ActorOrganizationId:
                        grant.ActorOrganizationId,

                    AccessPath:
                        grant.AccessPath,

                    Designation:
                        grant.Designation,

                    AccessGrantId:
                        grant.Id));

        return new SecurityContextResponse
        {
            OrganizationId =
                grant.TargetOrganizationId,

            OrganizationName =
                grant.TargetOrganization.Name,

            TargetOrganizationId =
                grant.TargetOrganizationId,

            TargetOrganizationName =
                grant.TargetOrganization.Name,

            ActorOrganizationId =
                grant.ActorOrganizationId,

            ActorOrganizationName =
                grant.ActorOrganization?.Name,

            Role =
                grant.Role.Name,

            AccessPath =
                grant.AccessPath.ToString(),

            Designation =
                grant.Designation?.ToString(),

            AccessGrantId =
                grant.Id,

            Token =
                token,

            Permissions =
                permissions
        };
    }

    private static bool TryNormalizeTenantId(
        string tenantId,
        out string normalizedTenantId)
    {
        normalizedTenantId =
            string.Empty;

        if (!Guid.TryParse(
                tenantId,
                out var parsedTenantId))
        {
            return false;
        }

        normalizedTenantId =
            parsedTenantId.ToString("D");

        return true;
    }
}