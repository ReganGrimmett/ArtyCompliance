using Arty.Contracts.Identity;
using Arty.Api.Services.Identity;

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
    }
}