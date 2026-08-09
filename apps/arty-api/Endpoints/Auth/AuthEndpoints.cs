using System.Security.Claims;
using Arty.Api.Services.Identity;
using Arty.Api.Services.Security;
using Arty.Contracts.Identity;

namespace Arty.Api.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this WebApplication app)
    {
        app.MapPost(
            "/api/auth/register",
            async (
                RegisterRequest request,
                IIdentityService identityService) =>
            {
                var response =
                    await identityService.RegisterAsync(request);

                return Results.Ok(response);
            });

        app.MapPost(
            "/api/auth/login",
            async (
                LoginRequest request,
                IIdentityService identityService) =>
            {
                var response =
                    await identityService.LoginAsync(request);

                return response == null
                    ? Results.Unauthorized()
                    : Results.Ok(response);
            });

        app.MapPost(
            "/api/auth/context/organization",
            async (
                SelectOrganizationRequest request,
                ClaimsPrincipal user,
                ISecurityContextSelectionService selectionService,
                CancellationToken cancellationToken) =>
            {
                var userId =
                    user.FindFirst(ClaimTypes.NameIdentifier)?.Value
                    ?? user.FindFirst("sub")?.Value;

                if (string.IsNullOrWhiteSpace(userId))
                {
                    return Results.Unauthorized();
                }

                var response =
                    await selectionService.SelectOrganizationAsync(
                        userId,
                        request.OrganizationId,
                        cancellationToken);

                return response == null
                    ? Results.Forbid()
                    : Results.Ok(response);
            })
            .RequireAuthorization();
    }
}
