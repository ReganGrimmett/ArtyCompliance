using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Readiness;
using Arty.Api.Services;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class ReadinessEndpoints
{
    public static void MapReadinessEndpoints(
        this WebApplication app)
    {
        var group =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/readiness");

        group.MapGet(
            "",
            async (
                Guid organizationId,
                Guid assessmentId,
                TenantDbContextResolver resolver,
                ReadinessTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        var result =
                            await service.GetLatestAsync(
                                tenantDb,
                                organizationId,
                                assessmentId,
                                cancellationToken);

                        return result is null
                            ? Results.NoContent()
                            : Results.Ok(result);
                    });
            })
            .RequirePermission(
                ArtyPermissions.Readiness.View);

        group.MapGet(
            "/trend",
            async (
                Guid organizationId,
                Guid assessmentId,
                int take,
                TenantDbContextResolver resolver,
                ReadinessTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        return Results.Ok(
                            await service.GetTrendAsync(
                                tenantDb,
                                organizationId,
                                assessmentId,
                                take <= 0
                                    ? 30
                                    : take,
                                cancellationToken));
                    });
            })
            .RequirePermission(
                ArtyPermissions.Readiness.View);

        group.MapPost(
            "/recalculate",
            async (
                Guid organizationId,
                Guid assessmentId,
                TenantDbContextResolver resolver,
                ReadinessTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        return Results.Ok(
                            await service.CalculateAsync(
                                tenantDb,
                                organizationId,
                                assessmentId,
                                cancellationToken));
                    });
            })
            .RequirePermission(
                ArtyPermissions.Readiness.Recalculate);
    }

    private static async Task<IResult>
        ExecuteAsync(
            Func<Task<IResult>> operation)
    {
        try
        {
            return await operation();
        }
        catch (ReadinessTenantException exception)
        {
            return Results.Problem(
                detail:
                    exception.Message,
                statusCode:
                    exception.StatusCode);
        }
    }
}