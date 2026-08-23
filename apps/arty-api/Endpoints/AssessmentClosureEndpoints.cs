using Arty.Api.Data.Tenant.Services;

namespace Arty.Api.Endpoints;

public static class AssessmentClosureEndpoints
{
    public static void MapAssessmentClosureEndpoints(
        this IEndpointRouteBuilder app)
    {
        var group =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/closure");


        group.MapGet(
            "",
            async (
                Guid organizationId,
                Guid assessmentId,
                AssessmentClosureSnapshotService service,
                CancellationToken cancellationToken) =>
            {
                var snapshot =
                    await service.GetAsync(
                        organizationId,
                        assessmentId,
                        cancellationToken);

                return snapshot is null
                    ? Results.NotFound()
                    : Results.Ok(snapshot);
            })
            .RequireAuthorization(
                "assessment.view");


        group.MapGet(
            "/history",
            async (
                Guid organizationId,
                Guid assessmentId,
                AssessmentClosureSnapshotService service,
                CancellationToken cancellationToken) =>
            {
                return Results.Ok(
                    await service.GetHistoryAsync(
                        organizationId,
                        assessmentId,
                        cancellationToken));
            })
            .RequireAuthorization(
                "assessment.view");
    }
}


