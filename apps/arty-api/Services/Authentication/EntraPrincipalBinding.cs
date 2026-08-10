using System.Security.Claims;
using Arty.Api.Data.Identity.Entities;

namespace Arty.Api.Services.Authentication;

public static class EntraPrincipalBinding
{
    public static bool TryBindCanonicalUser(
        ClaimsPrincipal principal,
        User user)
    {
        if (string.IsNullOrWhiteSpace(user.Id))
        {
            return false;
        }

        var authenticatedIdentity =
            principal.Identities
                .FirstOrDefault(x => x.IsAuthenticated);

        if (authenticatedIdentity is null)
        {
            return false;
        }

        foreach (var identity in principal.Identities)
        {
            foreach (var claim in identity
                .FindAll(ClaimTypes.NameIdentifier)
                .ToList())
            {
                identity.RemoveClaim(claim);
            }
        }

        authenticatedIdentity.AddClaim(
            new Claim(
                ClaimTypes.NameIdentifier,
                user.Id));

        return true;
    }
}
