using System.Security.Claims;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;

namespace Arty.Api.Services.Authentication;

public sealed class EntraPrincipalResolver
    : IEntraPrincipalResolver
{
    private readonly IExternalIdentityResolver _externalIdentityResolver;

    public EntraPrincipalResolver(
        IExternalIdentityResolver externalIdentityResolver)
    {
        _externalIdentityResolver = externalIdentityResolver;
    }

    public async Task<User?> ResolveUserAsync(
        ClaimsPrincipal principal,
        string issuer,
        CancellationToken cancellationToken = default)
    {
        if (principal.Identity?.IsAuthenticated != true ||
            string.IsNullOrWhiteSpace(issuer))
        {
            return null;
        }

        var subject =
            principal.FindFirst("sub")?.Value;

        if (string.IsNullOrWhiteSpace(subject))
        {
            return null;
        }

        return await _externalIdentityResolver.ResolveUserAsync(
            IdentityProviderType.MicrosoftEntra,
            issuer,
            subject,
            cancellationToken);
    }
}
