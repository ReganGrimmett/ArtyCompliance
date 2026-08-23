using Arty.Api.Data.Tenant.Workspace;

namespace Arty.Api.Endpoints;

public static class AssessmentWorkspaceReadEndpoints
{
    public static void MapAssessmentWorkspaceReadEndpoints(
        this IEndpointRouteBuilder app)
    {
        app.MapGet(
            "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/workspace",
            async (
                Guid organizationId,
                Guid assessmentId,
                AssessmentWorkspaceReadService service,
                CancellationToken cancellationToken) =>
            {
                var result =
                    await service.GetAsync(
                        organizationId,
                        assessmentId,
                        cancellationToken);

                return result is null
                    ? Results.NotFound()
                    : Results.Ok(result);
            })
            .RequireAuthorization(
                "assessment.view");
    }
}
