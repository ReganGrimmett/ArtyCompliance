using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Assessments;
using Arty.Api.Services;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class AssessmentWorkspaceEndpoints
{
    public static void MapAssessmentWorkspaceEndpoints(
        this WebApplication app)
    {
        app.MapGet(
                "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/workspace",
                GetWorkspaceAsync)
            .RequirePermission(
                ArtyPermissions.Assessment.View);
    }

    private static async Task<IResult> GetWorkspaceAsync(
        Guid organizationId,
        Guid assessmentId,
        TenantDbContextResolver resolver,
        ICurrentSecurityContext securityContext,
        CancellationToken cancellationToken)
    {
        var current =
            await securityContext.GetCurrentAsync(
                cancellationToken);

        if (current is null)
        {
            return Results.Unauthorized();
        }

        if (current.TargetOrganizationId !=
            organizationId)
        {
            return Results.Forbid();
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new AssessmentWorkspaceTenantService(
                db);

        var result =
            await service.GetAsync(
                assessmentId,
                cancellationToken);

        return result is null
            ? Results.NotFound()
            : Results.Ok(result);
    }
}
