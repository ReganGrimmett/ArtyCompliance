using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;

namespace Arty.Api.Services.Authentication;

public interface IExternalIdentityResolver
{
    Task<User?> ResolveUserAsync(
        IdentityProviderType providerType,
        string issuer,
        string subject,
        CancellationToken cancellationToken = default);
}
