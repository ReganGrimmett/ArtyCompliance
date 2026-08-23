using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Assessments;
using Arty.Api.Services;
using Arty.Application.Security;
using Arty.Api.Data.Tenant.Entities;

namespace Arty.Api.Endpoints;

public static class AssessmentLifecycleEndpoints
{
    public static void MapAssessmentLifecycleEndpoints(
        this WebApplication app)
    {
        app.MapPost(
            "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/lifecycle/{status}",
            async (
                Guid organizationId,
                Guid assessmentId,
                string status,
                TenantDbContextResolver resolver,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                var service =
                    new AssessmentLifecycleTenantService(db);

                await service.TransitionAsync(
                    assessmentId,
                    status,
                    null,
                    "API lifecycle transition",
                    cancellationToken);

                return Results.Ok(
                    new
                    {
                        AssessmentId =
                            assessmentId,

                        Status =
                            status
                    });
            })
            .RequirePermission(
                ArtyPermissions.Assessment.Manage);
    }
}
