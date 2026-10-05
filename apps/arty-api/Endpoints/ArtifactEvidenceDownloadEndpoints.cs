using Arty.Api.Services.Storage;
using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Evidence;
using Arty.Api.Services;
using Arty.Application.Artifacts;
using Arty.Application.Security;
using Arty.Domain.Security;

namespace Arty.Api.Endpoints;

public static class ArtifactEvidenceDownloadEndpoints
{
    public static void MapArtifactEvidenceDownloadEndpoints(
        this WebApplication app)
    {
        var group =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts/{artifactId:guid}/versions/{versionId:guid}/evidence");

        group.MapPost(
            "/download-authorization",
            AuthorizeAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.Download);
    }

    private static async Task<IResult>
        AuthorizeAsync(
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

        /*
         * The route is not authoritative for tenant
         * selection. The active security context must
         * agree before the tenant database or storage
         * provider is addressed.
         */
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

        var externalVisibilityRequired =
            current.AccessPath ==
                AccessPath.ExternalGrant;

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactEvidenceDownloadTenantService(
                db,
                storage, bindings);

        try
        {
            var result =
                await service.AuthorizeAsync(
                    new
                        AuthorizeArtifactEvidenceDownloadCommand(
                            organizationId,
                            assessmentId,
                            artifactId,
                            versionId,
                            externalVisibilityRequired,
                            DateTime.UtcNow,
                            actor),
                    cancellationToken);

            return Results.Ok(result);
        }
        catch (
            ArtifactEvidenceDownloadDeniedException
                exception)
        {
            if (externalVisibilityRequired)
            {
                return Results.NotFound();
            }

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
            ArtifactEvidenceGovernanceValidationException
                exception)
        {
            if (externalVisibilityRequired)
            {
                return Results.NotFound();
            }

            return Results.BadRequest(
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
                    "Artifact download unavailable",
                detail:
                    "The configured artifact storage provider does not support secure download authorization.");
        }
        catch (
            ArtifactEvidenceDownloadAuthorizationException
                exception)
        {
            return Results.Problem(
                statusCode:
                    StatusCodes
                        .Status503ServiceUnavailable,
                title:
                    "Artifact download unavailable",
                detail:
                    exception.Message);
        }
    }
}