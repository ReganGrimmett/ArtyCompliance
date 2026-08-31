using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Services;
using Arty.Application.Artifacts;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class ArtifactUploadEndpoints
{
    public static void MapArtifactUploadEndpoints(
        this WebApplication app)
    {
        var group =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts/{artifactId:guid}/uploads");

        group.MapPost(
            "",
            StartAsync)
            .RequirePermission(
                "artifact.upload");

        group.MapGet(
            "/{uploadSessionId:guid}",
            GetAsync)
            .RequirePermission(
                "artifact.view");

        group.MapPost(
            "/{uploadSessionId:guid}/parts/{partNumber:int}/authorize",
            AuthorizePartAsync)
            .RequirePermission(
                "artifact.upload");

        group.MapPost(
            "/{uploadSessionId:guid}/parts/{partNumber:int}/complete",
            CompletePartAsync)
            .RequirePermission(
                "artifact.upload");

        group.MapPost(
            "/{uploadSessionId:guid}/complete",
            CompleteAsync)
            .RequirePermission(
                "artifact.upload");

        group.MapPost(
            "/{uploadSessionId:guid}/abort",
            AbortAsync)
            .RequirePermission(
                "artifact.upload");
    }

    private static async Task<IResult>
        StartAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid artifactId,
            StartArtifactUploadRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            IArtifactObjectStorage storage,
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
            new ArtifactUploadTenantService(
                db,
                storage);

        return await ExecuteAsync(
            () =>
                service.StartAsync(
                    new StartArtifactUploadCommand(
                        organizationId,
                        assessmentId,
                        artifactId,
                        request.OperationId,
                        request.BatchId,
                        request.FileName,
                        request.ContentType,
                        request.FileSizeBytes,
                        request.ExpectedSha256,
                        actor.Actor),
                    cancellationToken));
    }

    private static async Task<IResult>
        GetAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid artifactId,
            Guid uploadSessionId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactUploadTenantService(
                db,
                new DisabledArtifactObjectStorage());

        return await ExecuteAsync(
            () =>
                service.GetAsync(
                    organizationId,
                    assessmentId,
                    artifactId,
                    uploadSessionId,
                    cancellationToken));
    }

    private static async Task<IResult>
        AuthorizePartAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid artifactId,
            Guid uploadSessionId,
            int partNumber,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            IArtifactObjectStorage storage,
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
            new ArtifactUploadTenantService(
                db,
                storage);

        return await ExecuteAsync(
            () =>
                service.AuthorizePartAsync(
                    new AuthorizeArtifactUploadPartCommand(
                        organizationId,
                        assessmentId,
                        artifactId,
                        uploadSessionId,
                        partNumber,
                        actor.Actor),
                    cancellationToken));
    }

    private static async Task<IResult>
        CompletePartAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid artifactId,
            Guid uploadSessionId,
            int partNumber,
            CompleteArtifactUploadPartRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            IArtifactObjectStorage storage,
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
            new ArtifactUploadTenantService(
                db,
                storage);

        return await ExecuteAsync(
            () =>
                service.RecordPartAsync(
                    new RecordArtifactUploadPartCommand(
                        organizationId,
                        assessmentId,
                        artifactId,
                        uploadSessionId,
                        partNumber,
                        request.Bytes,
                        request.Sha256,
                        request.ProviderETag,
                        actor.Actor),
                    cancellationToken));
    }

    private static async Task<IResult>
        CompleteAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid artifactId,
            Guid uploadSessionId,
            ArtifactUploadConcurrencyRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            IArtifactObjectStorage storage,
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
            new ArtifactUploadTenantService(
                db,
                storage);

        return await ExecuteAsync(
            () =>
                service.CompleteAsync(
                    new CompleteArtifactUploadCommand(
                        organizationId,
                        assessmentId,
                        artifactId,
                        uploadSessionId,
                        request.ExpectedConcurrencyToken,
                        actor.Actor),
                    cancellationToken));
    }

    private static async Task<IResult>
        AbortAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid artifactId,
            Guid uploadSessionId,
            ArtifactUploadConcurrencyRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            IArtifactObjectStorage storage,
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
            new ArtifactUploadTenantService(
                db,
                storage);

        return await ExecuteAsync(
            () =>
                service.AbortAsync(
                    new AbortArtifactUploadCommand(
                        organizationId,
                        assessmentId,
                        artifactId,
                        uploadSessionId,
                        request.ExpectedConcurrencyToken,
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
            ArtifactUploadConcurrencyException exception)
        {
            return Results.Conflict(
                new
                {
                    error =
                        exception.Message
                });
        }
        catch (
            ArtifactUploadValidationException exception)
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
            ArtifactObjectStorageUnavailableException exception)
        {
            return Results.Problem(
                statusCode:
                    StatusCodes.Status503ServiceUnavailable,
                title:
                    "Artifact storage unavailable",
                detail:
                    exception.Message);
        }
    }

    private sealed record ActorResolution(
        DefinitionActorContext? Actor,
        IResult? Failure);
}

public sealed record StartArtifactUploadRequest(
    Guid OperationId,
    Guid? BatchId,
    string FileName,
    string ContentType,
    long FileSizeBytes,
    string ExpectedSha256);

public sealed record CompleteArtifactUploadPartRequest(
    long Bytes,
    string Sha256,
    string ProviderETag);

public sealed record ArtifactUploadConcurrencyRequest(
    Guid ExpectedConcurrencyToken);