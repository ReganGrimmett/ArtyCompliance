using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Contracts.Organizations;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Authentication;

public sealed class EntraOrganizationResolver
    : IEntraOrganizationResolver
{
    private readonly ArtyDbContext _dbContext;

    public EntraOrganizationResolver(
        ArtyDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<OrganizationResponse>> GetOrganizationsAsync(
        string userId,
        string tenantId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId) ||
            !Guid.TryParse(tenantId, out var parsedTenantId))
        {
            return Array.Empty<OrganizationResponse>();
        }

        var normalizedTenantId =
            parsedTenantId.ToString("D");

        return await _dbContext.OrganizationMemberships
            .AsNoTracking()
            .Where(x =>
                x.UserId == userId &&
                x.User.IsActive &&
                x.Organization.IsActive &&
                x.Organization.IdentityProviders.Any(provider =>
                    provider.ProviderType ==
                        IdentityProviderType.MicrosoftEntra &&
                    provider.ExternalTenantId ==
                        normalizedTenantId &&
                    provider.IsEnabled))
            .OrderBy(x => x.Organization.Name)
            .Select(x => new OrganizationResponse
            {
                Id = x.OrganizationId,
                Name = x.Organization.Name,
                Slug = x.Organization.Slug,
                Role = x.Role.Name
            })
            .ToListAsync(cancellationToken);
    }
}
