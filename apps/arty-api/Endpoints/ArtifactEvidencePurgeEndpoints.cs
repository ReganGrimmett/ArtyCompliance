using Arty.Api.Services.Storage;
using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Evidence;
using Arty.Api.Services;
using Arty.Application.Artifacts;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class ArtifactEvidencePurgeEndpoints
{
    public static void MapArtifactEvidencePurgeEndpoints(
        this WebApplication app)
    {
        var group =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts/{artifactId:guid}/versions/{versionId:guid}/evidence");

        group.MapPost(
                "/purge",
                PurgeAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.RetentionManage);
    }

    private static async Task<IResult> PurgeAsync(
        Guid organizationId,
        Guid assessmentId,
        Guid artifactId,
        Guid versionId,
        TenantDbContextResolver resolver,
        ICurrentSecurityContext securityContext,
        IArtifactObjectStorage storage,
        IArtifactObjectStorageBindingSessionFactory bindings,
        CancellationToken cancellationToken)
    {
        var current =
            await securityContext.GetCurrentAsync(
                cancellationToken);

        if (current is null)
        {
            return Results.Unauthorized();
        }

        if (
            current.TargetOrganizationId !=
                organizationId
        )
        {
            return Results.NotFound();
        }

        if (
            !DefinitionSchemaActorContextFactory
                .TryCreate(
                    current,
                    organizationId,
                    out var actor)
        )
        {
            return Results.NotFound();
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactEvidencePurgeTenantService(
                db,
                storage, bindings);

        try
        {
            return Results.Ok(
                await service.PurgeAsync(
                    new PurgeArtifactEvidenceCommand(
                        organizationId,
                        assessmentId,
                        artifactId,
                        versionId,
                        DateTime.UtcNow,
                        actor),
                    cancellationToken));
        }
        catch (
            ArtifactEvidencePurgeDeniedException
                exception)
        {
            return Results.Conflict(
                new
                {
                    error =
                        exception.Message,

                    code =
                        exception.Code
                });
        }
        catch (
            ArtifactObjectStorageUnavailableException)
        {
            return Results.Problem(
                statusCode:
                    StatusCodes
                        .Status503ServiceUnavailable,
                title:
                    "Artifact storage unavailable",
                detail:
                    "Artifact object storage is not configured or is unavailable.");
        }
        catch (NotSupportedException)
        {
            return Results.Problem(
                statusCode:
                    StatusCodes
                        .Status503ServiceUnavailable,
                title:
                    "Artifact purge unavailable",
                detail:
                    "The configured artifact storage provider does not support secure object deletion.");
        }
        catch (
            ArtifactEvidencePurgeExecutionException
                exception)
        {
            return Results.Problem(
                statusCode:
                    StatusCodes
                        .Status503ServiceUnavailable,
                title:
                    "Artifact purge incomplete",
                detail:
                    exception.Message);
        }
    }
}
