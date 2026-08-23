using Arty.Api.Authorization;
using Arty.Api.Services;

namespace Arty.Api.Endpoints;

public static class DashboardEndpoints
{
    public static void MapDashboardEndpoints(
        this WebApplication app)
    {
        var group =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/dashboard");

        group.MapGet(
            "",
            async (
                Guid organizationId,
                TenantDbContextResolver resolver,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                var service =
                    new Arty.Api.Data.Tenant.Dashboard.DashboardTenantService(
                        new Arty.Api.Data.Tenant.Dashboard.DashboardQueries());

                return Results.Ok(
                    await service.GetOrganizationAsync(
                        db,
                        cancellationToken));
            })
            .RequirePermission(
                "assessment.view");


        group.MapGet(
            "/assessments/{assessmentId:guid}",
            async (
                Guid organizationId,
                Guid assessmentId,
                TenantDbContextResolver resolver,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                var service =
                    new Arty.Api.Data.Tenant.Dashboard.DashboardTenantService(
                        new Arty.Api.Data.Tenant.Dashboard.DashboardQueries());

                var result =
                    await service.GetAssessmentAsync(
                        db,
                        assessmentId,
                        cancellationToken);

                return result is null
                    ? Results.NotFound()
                    : Results.Ok(result);
            })
            .RequirePermission(
                "assessment.view");
    }
}
