using Arty.Api.Authorization;
using Arty.Api.Services.Administration;
using Arty.Api.Services.Authentication;
using Arty.Api.Services.ComplianceOperations.Microsoft;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class ApplicationUserSynchronizationEndpoints
{
    public static void MapApplicationUserSynchronizationEndpoints(this WebApplication app)
    {
        var group = app.MapGroup(
            "/api/admin/targets/{targetKind}/{targetId:guid}/users/synchronization/sources/{sourceId:guid}");

        group.MapPost("/sync", (string targetKind, Guid targetId, Guid sourceId,
            SynchronizeApplicationUsersRequest request, ApplicationUserSynchronizationService service,
            HttpContext http, CancellationToken ct) => ExecuteAsync(http, async () =>
                Results.Ok(await service.SynchronizeAsync(new(targetKind, targetId), sourceId, request, ct))))
            .RequireAuthorization()
            .RequirePermission(ArtyPermissions.Users.View)
            .RequirePermission(ArtyPermissions.Users.Manage);

        group.MapGet("/runs", (string targetKind, Guid targetId, Guid sourceId, int? take,
            ApplicationUserSynchronizationService service, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(http, async () => Results.Ok(await service.RunsAsync(
                new(targetKind, targetId), sourceId, take ?? 25, ct))))
            .RequireAuthorization()
            .RequirePermission(ArtyPermissions.Users.View)
            .RequirePermission(ArtyPermissions.Users.Manage);

        group.MapGet("/health", (string targetKind, Guid targetId, Guid sourceId,
            ApplicationUserSynchronizationService service, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(http, async () => Results.Ok(await service.HealthAsync(
                new(targetKind, targetId), sourceId, ct))))
            .RequireAuthorization()
            .RequirePermission(ArtyPermissions.Users.View)
            .RequirePermission(ArtyPermissions.Users.Manage);
    }

    private static async Task<IResult> ExecuteAsync(HttpContext http, Func<Task<IResult>> action)
    {
        http.Response.Headers.CacheControl = "no-store";
        try { return await action(); }
        catch (ApplicationUserDirectoryException exception)
        {
            return Results.Problem(statusCode: exception.StatusCode, title: exception.Code, detail: exception.Message);
        }
        catch (ComplianceMicrosoftRuntimeException exception)
        {
            return Results.Problem(statusCode: exception.StatusCode, title: exception.Code, detail: exception.Message);
        }
    }
}
