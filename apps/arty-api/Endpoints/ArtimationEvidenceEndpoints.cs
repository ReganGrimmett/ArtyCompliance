using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services;
using Arty.Api.Services.Artimation;
using Arty.Application.Artifacts;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class ArtimationEvidenceEndpoints
{
    public static void MapArtimationEvidenceEndpoints(
        this WebApplication app)
    {
        // STEP241C1_CANONICAL_TARGET_BOUNDARY
        var group =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/artimation/evidence")
            .EnforceTargetOrganizationBoundary();

        group.MapGet(
            "/jobs/{jobId:guid}",
            GetByJobAsync)
            .RequirePermission(
                ArtyPermissions.Artimation.Evidence.View);
    }

    private static async Task<IResult> GetByJobAsync(
        Guid organizationId,
        Guid jobId,
        TenantDbContextResolver resolver,
        IArtifactObjectStorage storage,
        ICurrentSecurityContext security,
        CancellationToken cancellationToken)
    {
        try
        {
            var current = await security.GetCurrentAsync(cancellationToken);
            ArtimationWorkspaceAuthority.Require(current, organizationId, ArtyPermissions.Artimation.Evidence.View);
            await using var db =
                await resolver.CreateAsync(
                    organizationId,
                    cancellationToken);

            var service =
                new ArtimationEvidenceMaterializationTenantService(
                    db,
                    storage);

            var result =
                await service.GetOptionalByJobAsync(
                    organizationId,
                    jobId, cancellationToken, current!.AssessmentId);

            return result is null ? Results.Text("null", contentType: "application/json", statusCode: 200) : Results.Ok(result);
        }
        catch (UnauthorizedAccessException) { return Results.Problem(statusCode: 403, title: "artimation.evidence.forbidden"); }
        catch (
            ArtimationEvidenceTenantException
            exception)
        {
            return Results.Problem(
                statusCode:
                    exception.StatusCode,
                title:
                    "Artimation evidence operation failed",
                detail:
                    exception.Message,
                extensions:
                    new Dictionary<
                        string,
                        object?>
                    {
                        ["code"] =
                            exception.Code
                    });
        }
    }
}