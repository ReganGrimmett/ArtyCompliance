using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Services.Authentication;
using Arty.Contracts.Identity;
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

    public async Task<SecurityContextResponse?> SelectOrganizationAsync(
        string userId,
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        var membership = await _dbContext.OrganizationMemberships
            .AsNoTracking()
            .Include(x => x.User)
            .Include(x => x.Organization)
            .Include(x => x.Role)
                .ThenInclude(x => x.RolePermissions)
                    .ThenInclude(x => x.Permission)
            .SingleOrDefaultAsync(
                x =>
                    x.UserId == userId &&
                    x.OrganizationId == organizationId,
                cancellationToken);

        return CreateResponse(membership);
    }

    public async Task<SecurityContextResponse?> SelectEntraOrganizationAsync(
        string userId,
        string tenantId,
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(tenantId, out var parsedTenantId))
        {
            return null;
        }

        var normalizedTenantId =
            parsedTenantId.ToString("D");

        var membership = await _dbContext.OrganizationMemberships
            .AsNoTracking()
            .Include(x => x.User)
            .Include(x => x.Organization)
            .Include(x => x.Role)
                .ThenInclude(x => x.RolePermissions)
                    .ThenInclude(x => x.Permission)
            .SingleOrDefaultAsync(
                x =>
                    x.UserId == userId &&
                    x.OrganizationId == organizationId &&
                    x.Organization.IdentityProviders.Any(provider =>
                        provider.ProviderType ==
                            IdentityProviderType.MicrosoftEntra &&
                        provider.ExternalTenantId ==
                            normalizedTenantId &&
                        provider.IsEnabled),
                cancellationToken);

        return CreateResponse(membership);
    }

    private SecurityContextResponse? CreateResponse(
        OrganizationMembership? membership)
    {
        if (membership is null ||
            !membership.User.IsActive ||
            !membership.Organization.IsActive)
        {
            return null;
        }

        var permissions = membership.Role.RolePermissions
            .Select(x => x.Permission.Name)
            .Distinct()
            .OrderBy(x => x)
            .ToList();

        var token =
            _jwtTokenService.GenerateToken(
                membership.User,
                membership.OrganizationId);

        return new SecurityContextResponse
        {
            OrganizationId = membership.OrganizationId,
            OrganizationName = membership.Organization.Name,
            Role = membership.Role.Name,
            Token = token,
            Permissions = permissions
        };
    }
}
