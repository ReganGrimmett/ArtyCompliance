using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Assessments;
using Arty.Api.Services;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class AssessmentQaEndpoints
{
    public static void MapAssessmentQaEndpoints(
        this WebApplication app)
    {
        app.MapGet(
            "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/qa",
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
                    new AssessmentQaTenantService(db);

                var result =
                    await service.GetAsync(
                        assessmentId,
                        cancellationToken);

                return result is null
                    ? Results.NotFound()
                    : Results.Ok(result);
            })
            .RequirePermission(
                ArtyPermissions.Assessment.View);
    }
}


