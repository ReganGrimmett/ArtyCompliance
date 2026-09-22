using Arty.Api.Authorization;
using Arty.Api.Services.Administration;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class ApplicationUserDirectoryEndpoints
{
    public static void MapApplicationUserDirectoryEndpoints(this WebApplication app)
    {
        var group = app.MapGroup(
            "/api/admin/targets/{targetKind}/{targetId:guid}/users")
            .RequireAuthorization();

        group.MapGet("", async (
            string targetKind, Guid targetId,
            [AsParameters] ApplicationUserDirectoryQuery query,
            ApplicationUserDirectoryService service,
            HttpContext httpContext, CancellationToken cancellationToken) =>
                await ExecuteAsync(httpContext, async () => Results.Ok(
                    await service.ListAsync(new(targetKind, targetId), query, cancellationToken))))
            .RequirePermission(ArtyPermissions.Users.View);

        group.MapGet("/selectors/{kind}", async (
            string targetKind, Guid targetId, string kind, string? search, int? take,
            ApplicationUserDirectoryService service,
            HttpContext httpContext, CancellationToken cancellationToken) =>
                await ExecuteAsync(httpContext, async () => Results.Ok(
                    await service.OptionsAsync(new(targetKind, targetId),
                        kind, search, take ?? 25, cancellationToken))))
            .RequirePermission(ArtyPermissions.Users.View);

        group.MapGet("/{userId}", async (
            string targetKind, Guid targetId, string userId,
            ApplicationUserDirectoryService service,
            HttpContext httpContext, CancellationToken cancellationToken) =>
                await ExecuteAsync(httpContext, async () => Results.Ok(
                    await service.DetailAsync(new(targetKind, targetId), userId, cancellationToken))))
            .RequirePermission(ArtyPermissions.Users.View);
    }

    private static async Task<IResult> ExecuteAsync(HttpContext context, Func<Task<IResult>> operation)
    {
        context.Response.Headers.CacheControl = "no-store";
        try { return await operation(); }
        catch (ApplicationUserDirectoryException exception)
        {
            return Results.Problem(statusCode: exception.StatusCode,
                title: exception.Code, detail: exception.Message);
        }
    }
}
