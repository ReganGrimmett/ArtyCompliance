using System.Security.Claims;
using Arty.Api.Data.Identity.Entities;

namespace Arty.Api.Services.Authentication;

public interface IEntraPrincipalResolver
{
    Task<User?> ResolveUserAsync(
        ClaimsPrincipal principal,
        string issuer,
        CancellationToken cancellationToken = default);
}
