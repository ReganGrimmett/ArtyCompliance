using Arty.Api.Authorization;
using Arty.Application.Security;
using Arty.Api.Services.UserPreferences;

namespace Arty.Api.Endpoints;

public static class UserPreferenceEndpoints
{
    public static void MapUserPreferenceEndpoints(
        this WebApplication app)
    {
        var group =
            app.MapGroup(
                "/api/user/preferences");

        group.MapGet(
            "",
            async (
                ICurrentSecurityContext securityContext,
                UserPreferenceService service,
                CancellationToken cancellationToken) =>
            {
                var result =
                    await service.GetAsync(
                        (await securityContext.GetCurrentAsync(cancellationToken))!.UserId,
                        cancellationToken);

                return Results.Ok(result);
            })
            .RequirePermission(
                "user.profile.view");


        group.MapPut(
            "",
            async (
                UserPreferenceUpdateRequest request,
                ICurrentSecurityContext securityContext,
                UserPreferenceService service,
                CancellationToken cancellationToken) =>
            {
                var result =
                    await service.UpdateAsync(
                        (await securityContext.GetCurrentAsync(cancellationToken))!.UserId,
                        request,
                        cancellationToken);

                return Results.Ok(result);
            })
            .RequirePermission(
                "user.profile.manage");
    }
}
