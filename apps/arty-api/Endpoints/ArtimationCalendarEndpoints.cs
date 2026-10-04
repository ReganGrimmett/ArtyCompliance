using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Authorization;
using Arty.Api.Services;
using Arty.Api.Services.Artimation;
using Arty.Application.Security;
using Arty.Application.Artimation;
using Arty.Api.Data.Tenant.OperatingCalendar;

namespace Arty.Api.Endpoints;

public static class ArtimationCalendarEndpoints
{
    public static void MapArtimationCalendarEndpoints(this WebApplication app)
    {
        MapWorkspace(app);
        app
        .MapGroup("/api/organizations/{organizationId:guid}/calendar").EnforceTargetOrganizationBoundary()
        .MapGet("/artimation", async (Guid organizationId, DateTimeOffset fromUtc, DateTimeOffset toUtc,
            string? kind, int? take, string? continuation, HttpContext http, TenantDbContextResolver resolver,
            ICurrentSecurityContext contexts, ArtimationRunScheduleService service, CancellationToken token) =>
        {
            http.Response.Headers.CacheControl = "no-store";
            try
            {
                var current = await contexts.GetCurrentAsync(token);
                if (current is null || current.TargetOrganizationId != organizationId) return Results.Forbid();
                await using var db = await resolver.CreateAsync(organizationId, token);
                return Results.Ok(await service.CalendarAsync(db, organizationId, current, fromUtc.UtcDateTime,
                    toUtc.UtcDateTime, kind ?? "Planned", take ?? 25, continuation, token));
            }
            catch (UnauthorizedAccessException) { return Results.Problem(statusCode: 403, title: "artimation.calendar.forbidden"); }
            catch (ArtimationRunScheduleException e) { return Results.Problem(statusCode: e.StatusCode, title: e.Code); }
            catch (ArtimationRunAdmissionException e) { return Results.Problem(statusCode: e.StatusCode, title: e.Code); }
            catch (ArtimationNotFoundException) { return Results.Problem(statusCode: 404, title: "artimation.calendar.not_found"); }
        }).RequirePermission(ArtyPermissions.Calendar.View).RequirePermission(ArtyPermissions.Artimation.Automation.View);
    }
    private static void MapWorkspace(WebApplication app) => app
        .MapGroup("/api/organizations/{organizationId:guid}/calendar").EnforceTargetOrganizationBoundary()
        .MapGet("/workspace", async (Guid organizationId, DateTimeOffset fromUtc, DateTimeOffset toUtc, int? skip, int? take,
            HttpContext http, TenantDbContextResolver resolver, CalendarTenantService service, CancellationToken token) =>
        {
            http.Response.Headers.CacheControl = "no-store";
            try
            {
                await using var db = await resolver.CreateAsync(organizationId, token);
                return Results.Ok(await service.ListWorkspaceAsync(db, organizationId, fromUtc.UtcDateTime,
                    toUtc.UtcDateTime, skip ?? 0, take ?? 25, token));
            }
            catch (CalendarTenantException e) { return Results.Problem(statusCode: e.StatusCode, title: "calendar.workspace.denied_or_invalid"); }
        }).RequirePermission(ArtyPermissions.Calendar.View);
}
