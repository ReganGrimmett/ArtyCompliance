using Arty.Api.Authorization;
using Arty.Api.Services.Administration;
using Arty.Api.Services.ComplianceOperations.Microsoft;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class ApplicationUserSyncSourceEndpoints
{
    public static void MapApplicationUserSyncSourceEndpoints(this WebApplication app)
    {
        var group = app.MapGroup(
            "/api/admin/targets/{targetKind}/{targetId:guid}/users/synchronization/sources");

        group.MapGet("", (string targetKind, Guid targetId, int? page, int? pageSize,
            ApplicationUserSyncSourceService service, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(http, async () => Results.Ok(await service.ListAsync(
                new(targetKind, targetId), page ?? 1, pageSize ?? 25, ct))))
            .RequireAuthorization()
            .RequirePermission(ArtyPermissions.Users.View)
            .RequirePermission(ArtyPermissions.Users.Manage);

        group.MapGet("/{sourceId:guid}", (string targetKind, Guid targetId, Guid sourceId,
            ApplicationUserSyncSourceService service, HttpContext http, CancellationToken ct) =>
            ExecuteAsync(http, async () => Results.Ok(await service.GetAsync(
                new(targetKind, targetId), sourceId, ct))))
            .RequireAuthorization()
            .RequirePermission(ArtyPermissions.Users.View)
            .RequirePermission(ArtyPermissions.Users.Manage);

        group.MapGet("/{sourceId:guid}/versions", (string targetKind, Guid targetId, Guid sourceId,
            int? beforeVersion, int? take, ApplicationUserSyncSourceService service,
            HttpContext http, CancellationToken ct) =>
            ExecuteAsync(http, async () => Results.Ok(await service.HistoryAsync(
                new(targetKind, targetId), sourceId, beforeVersion, take ?? 25, ct))))
            .RequireAuthorization()
            .RequirePermission(ArtyPermissions.Users.View)
            .RequirePermission(ArtyPermissions.Users.Manage);

        group.MapPut("/{sourceId:guid}", (string targetKind, Guid targetId, Guid sourceId,
            ApproveApplicationUserSyncSourceRequest request, ApplicationUserSyncSourceService service,
            HttpContext http, CancellationToken ct) =>
            ExecuteAsync(http, async () => Results.Ok(await service.ApproveAsync(
                new(targetKind, targetId), sourceId, request, ct))))
            .RequireAuthorization()
            .RequirePermission(ArtyPermissions.Users.View)
            .RequirePermission(ArtyPermissions.Users.Manage);

        group.MapPost("/{sourceId:guid}/disable", (string targetKind, Guid targetId, Guid sourceId,
            DisableApplicationUserSyncSourceRequest request, ApplicationUserSyncSourceService service,
            HttpContext http, CancellationToken ct) =>
            ExecuteAsync(http, async () => Results.Ok(await service.DisableAsync(
                new(targetKind, targetId), sourceId, request, ct))))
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
