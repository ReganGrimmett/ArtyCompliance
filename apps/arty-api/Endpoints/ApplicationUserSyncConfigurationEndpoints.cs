using Arty.Api.Authorization;
using Arty.Api.Services.Administration;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class ApplicationUserSyncConfigurationEndpoints
{
    public static void MapApplicationUserSyncConfigurationEndpoints(
        this WebApplication app)
    {
        var group =
            app.MapGroup(
                "/api/admin/targets/{targetKind}/{targetId:guid}/users/synchronization");

        group.MapGet(
                "/options",
                async (
                    string targetKind,
                    Guid targetId,
                    ApplicationUserSyncConfigurationService service,
                    HttpContext http,
                    CancellationToken cancellationToken) =>
                {
                    http.Response.Headers.CacheControl =
                        "no-store";

                    try
                    {
                        return Results.Ok(
                            await service.GetAsync(
                                new(
                                    targetKind,
                                    targetId),
                                cancellationToken));
                    }
                    catch (
                        ApplicationUserDirectoryException exception)
                    {
                        return Results.Problem(
                            statusCode:
                                exception.StatusCode,
                            title:
                                exception.Code,
                            detail:
                                exception.Message);
                    }
                })
            .RequireAuthorization()
            .RequirePermission(
                ArtyPermissions.Users.View)
            .RequirePermission(
                ArtyPermissions.Users.Manage);
    }
}
