using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services;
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
        CancellationToken cancellationToken)
    {
        try
        {
            await using var db =
                await resolver.CreateAsync(
                    organizationId,
                    cancellationToken);

            var service =
                new ArtimationEvidenceMaterializationTenantService(
                    db,
                    storage);

            var result =
                await service.GetByJobAsync(
                    organizationId,
                    jobId,
                    cancellationToken);

            return Results.Ok(result);
        }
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