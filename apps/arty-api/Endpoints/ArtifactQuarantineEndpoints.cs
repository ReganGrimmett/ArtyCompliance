using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Services;
using Arty.Application.Artifacts;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class ArtifactQuarantineEndpoints
{
    public static void MapArtifactQuarantineEndpoints(
        this WebApplication app)
    {
        var group =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts/{artifactId:guid}/versions/{versionId:guid}/quarantine");

        group.MapGet(
            "",
            GetAsync)
            .RequirePermission(
                "artifact.view");

        group.MapPost(
            "/scan",
            StartScanAsync)
            .RequirePermission(
                "artifact.review");

        group.MapPost(
            "/refresh",
            RefreshAsync)
            .RequirePermission(
                "artifact.review");
    }

    private static async Task<IResult>
        GetAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid artifactId,
            Guid versionId,
            TenantDbContextResolver resolver,
            IArtifactMalwareScanner scanner,
            CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactQuarantineTenantService(
                db,
                scanner);

        return await ExecuteAsync(
            () =>
                service.GetAsync(
                    organizationId,
                    assessmentId,
                    artifactId,
                    versionId,
                    cancellationToken));
    }

    private static async Task<IResult>
        StartScanAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid artifactId,
            Guid versionId,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            IArtifactMalwareScanner scanner,
            CancellationToken cancellationToken)
    {
        var actor =
            await ResolveActorAsync(
                organizationId,
                securityContext,
                cancellationToken);

        if (actor.Actor is null)
        {
            return actor.Failure!;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactQuarantineTenantService(
                db,
                scanner);

        return await ExecuteAsync(
            () =>
                service.StartAsync(
                    new StartArtifactMalwareScanCommand(
                        organizationId,
                        assessmentId,
                        artifactId,
                        versionId,
                        actor.Actor),
                    cancellationToken));
    }

    private static async Task<IResult>
        RefreshAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid artifactId,
            Guid versionId,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            IArtifactMalwareScanner scanner,
            CancellationToken cancellationToken)
    {
        var actor =
            await ResolveActorAsync(
                organizationId,
                securityContext,
                cancellationToken);

        if (actor.Actor is null)
        {
            return actor.Failure!;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactQuarantineTenantService(
                db,
                scanner);

        return await ExecuteAsync(
            () =>
                service.RefreshAsync(
                    new RefreshArtifactMalwareScanCommand(
                        organizationId,
                        assessmentId,
                        artifactId,
                        versionId,
                        actor.Actor),
                    cancellationToken));
    }

    private static async Task<ActorResolution>
        ResolveActorAsync(
            Guid organizationId,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var current =
            await securityContext.GetCurrentAsync(
                cancellationToken);

        if (current is null)
        {
            return new ActorResolution(
                null,
                Results.Unauthorized());
        }

        if (!DefinitionSchemaActorContextFactory.TryCreate(
                current,
                organizationId,
                out var actor))
        {
            return new ActorResolution(
                null,
                Results.NotFound());
        }

        return new ActorResolution(
            actor,
            null);
    }

    private static async Task<IResult>
        ExecuteAsync<T>(
            Func<Task<T>> operation)
    {
        try
        {
            return Results.Ok(
                await operation());
        }
        catch (
            ArtifactQuarantineValidationException exception)
        {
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
            ArtifactMalwareScannerUnavailableException exception)
        {
            return Results.Problem(
                statusCode:
                    StatusCodes.Status503ServiceUnavailable,
                title:
                    "Malware scanner unavailable",
                detail:
                    exception.Message);
        }
    }

    private sealed record ActorResolution(
        DefinitionActorContext? Actor,
        IResult? Failure);
}