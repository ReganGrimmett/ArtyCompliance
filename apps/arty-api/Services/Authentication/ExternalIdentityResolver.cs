using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Authentication;

public sealed class ExternalIdentityResolver
    : IExternalIdentityResolver
{
    private readonly ArtyDbContext _dbContext;

    public ExternalIdentityResolver(
        ArtyDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<User?> ResolveUserAsync(
        IdentityProviderType providerType,
        string issuer,
        string subject,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(issuer) ||
            string.IsNullOrWhiteSpace(subject))
        {
            return null;
        }

        var externalIdentity = await _dbContext.UserExternalIdentities
            .AsNoTracking()
            .Include(x => x.User)
            .SingleOrDefaultAsync(
                x =>
                    x.ProviderType == providerType &&
                    x.Issuer == issuer &&
                    x.Subject == subject,
                cancellationToken);

        if (externalIdentity is null ||
            !externalIdentity.User.IsActive)
        {
            return null;
        }

        return externalIdentity.User;
    }
}
