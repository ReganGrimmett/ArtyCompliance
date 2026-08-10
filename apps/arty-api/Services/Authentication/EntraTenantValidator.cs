using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Authentication;

public sealed class EntraTenantValidator
    : IEntraTenantValidator
{
    private readonly ArtyDbContext _dbContext;

    public EntraTenantValidator(
        ArtyDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<bool> IsAllowedAsync(
        string tenantId,
        string issuer,
        CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(tenantId, out var parsedTenantId) ||
            string.IsNullOrWhiteSpace(issuer))
        {
            return false;
        }

        var normalizedTenantId =
            parsedTenantId.ToString("D");

        var expectedIssuer =
            $"https://login.microsoftonline.com/{normalizedTenantId}/v2.0";

        if (!string.Equals(
                issuer,
                expectedIssuer,
                StringComparison.Ordinal))
        {
            return false;
        }

        return await _dbContext.OrganizationIdentityProviders
            .AsNoTracking()
            .AnyAsync(
                x =>
                    x.ProviderType ==
                        IdentityProviderType.MicrosoftEntra &&
                    x.ExternalTenantId ==
                        normalizedTenantId &&
                    x.Issuer ==
                        expectedIssuer &&
                    x.IsEnabled &&
                    x.Organization.IsActive,
                cancellationToken);
    }
}
