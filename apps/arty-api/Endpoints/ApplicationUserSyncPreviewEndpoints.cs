using Arty.Api.Authorization;
using Arty.Api.Services.Administration;
using Arty.Api.Services.ComplianceOperations.Microsoft;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class ApplicationUserSyncPreviewEndpoints
{
    public static void MapApplicationUserSyncPreviewEndpoints(this WebApplication app)
    {
        app.MapPost(
            "/api/admin/targets/{targetKind}/{targetId:guid}/users/synchronization/preview",
            async (string targetKind, Guid targetId, ApplicationUserSyncPreviewRequest request,
                ApplicationUserSyncPreviewService service, HttpContext context,
                CancellationToken cancellationToken) =>
            {
                context.Response.Headers.CacheControl = "no-store";
                try
                {
                    return Results.Ok(await service.PreviewAsync(
                        new(targetKind, targetId), request, cancellationToken));
                }
                catch (ApplicationUserDirectoryException exception)
                {
                    return Results.Problem(statusCode: exception.StatusCode,
                        title: exception.Code, detail: exception.Message);
                }
                catch (ComplianceMicrosoftRuntimeException exception)
                {
                    // These are sanitized errors from the governed runtime.
                    // Never return provider response bodies or bearer material.
                    return Results.Problem(statusCode: exception.StatusCode,
                        title: exception.Code, detail: exception.Message);
                }
            })
            .RequireAuthorization()
            .RequirePermission(ArtyPermissions.Users.View)
            .RequirePermission(ArtyPermissions.Users.Manage);
    }
}
