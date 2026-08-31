using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Services;
using Arty.Application.Security;
using Arty.Domain.Security;

using Arty.Application.Artifacts;
namespace Arty.Api.Endpoints;

public static class OrganizationArtifactIngestionEndpoints
{
    public static void
        MapOrganizationArtifactIngestionEndpoints(
            this WebApplication app)
    {
        var uploads =
            app.MapGroup(
                    "/api/organizations/{organizationId:guid}/artifacts/library/{artifactId:guid}/uploads")
                .EnforceTargetOrganizationBoundary();

        uploads.MapPost(
                "",
                StartUploadAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.Upload);

        uploads.MapGet(
                "/{uploadSessionId:guid}",
                GetUploadAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.View);

        uploads.MapPost(
                "/{uploadSessionId:guid}/parts/{partNumber:int}/authorize",
                AuthorizePartAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.Upload);

        uploads.MapPost(
                "/{uploadSessionId:guid}/parts/{partNumber:int}/complete",
                CompletePartAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.Upload);

        uploads.MapPost(
                "/{uploadSessionId:guid}/complete",
                CompleteUploadAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.Upload);

        uploads.MapPost(
                "/{uploadSessionId:guid}/abort",
                AbortUploadAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.Upload);

        var quarantine =
            app.MapGroup(
                    "/api/organizations/{organizationId:guid}/artifacts/library/{artifactId:guid}/versions/{versionId:guid}/quarantine")
                .EnforceTargetOrganizationBoundary();

        quarantine.MapGet(
                "",
                GetQuarantineAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.View);

        quarantine.MapPost(
                "/scan",
                StartScanAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.Review);

        quarantine.MapPost(
                "/refresh",
                RefreshScanAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.Review);
    }

    private static async Task<IResult>
        StartUploadAsync(
            Guid organizationId,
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

        if (actor.Failure is not null)
        {
            return actor.Failure;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactUploadTenantService(
                db,
                storage);

        return await ExecuteUploadAsync(
            () =>
                service.StartAsync(
                    new StartArtifactUploadCommand(
                        organizationId,
                        null,
                        artifactId,
                        request.OperationId,
                        request.BatchId,
                        request.FileName,
                        request.ContentType,
                        request.FileSizeBytes,
                        request.ExpectedSha256,
                        actor.Actor!),
                    cancellationToken));
    }

    private static async Task<IResult>
        GetUploadAsync(
            Guid organizationId,
            Guid artifactId,
            Guid uploadSessionId,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var actor =
            await ResolveActorAsync(
                organizationId,
                securityContext,
                cancellationToken);

        if (actor.Failure is not null)
        {
            return actor.Failure;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactUploadTenantService(
                db,
                new DisabledArtifactObjectStorage());

        return await ExecuteUploadAsync(
            () =>
                service.GetAsync(
                    organizationId,
                    null,
                    artifactId,
                    uploadSessionId,
                    cancellationToken));
    }

    private static async Task<IResult>
        AuthorizePartAsync(
            Guid organizationId,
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

        if (actor.Failure is not null)
        {
            return actor.Failure;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactUploadTenantService(
                db,
                storage);

        return await ExecuteUploadAsync(
            () =>
                service.AuthorizePartAsync(
                    new AuthorizeArtifactUploadPartCommand(
                        organizationId,
                        null,
                        artifactId,
                        uploadSessionId,
                        partNumber,
                        actor.Actor!),
                    cancellationToken));
    }

    private static async Task<IResult>
        CompletePartAsync(
            Guid organizationId,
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

        if (actor.Failure is not null)
        {
            return actor.Failure;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactUploadTenantService(
                db,
                storage);

        return await ExecuteUploadAsync(
            () =>
                service.RecordPartAsync(
                    new RecordArtifactUploadPartCommand(
                        organizationId,
                        null,
                        artifactId,
                        uploadSessionId,
                        partNumber,
                        request.Bytes,
                        request.Sha256,
                        request.ProviderETag,
                        actor.Actor!),
                    cancellationToken));
    }

    private static async Task<IResult>
        CompleteUploadAsync(
            Guid organizationId,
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

        if (actor.Failure is not null)
        {
            return actor.Failure;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactUploadTenantService(
                db,
                storage);

        return await ExecuteUploadAsync(
            () =>
                service.CompleteAsync(
                    new CompleteArtifactUploadCommand(
                        organizationId,
                        null,
                        artifactId,
                        uploadSessionId,
                        request.ExpectedConcurrencyToken,
                        actor.Actor!),
                    cancellationToken));
    }

    private static async Task<IResult>
        AbortUploadAsync(
            Guid organizationId,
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

        if (actor.Failure is not null)
        {
            return actor.Failure;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactUploadTenantService(
                db,
                storage);

        return await ExecuteUploadAsync(
            () =>
                service.AbortAsync(
                    new AbortArtifactUploadCommand(
                        organizationId,
                        null,
                        artifactId,
                        uploadSessionId,
                        request.ExpectedConcurrencyToken,
                        actor.Actor!),
                    cancellationToken));
    }

    private static async Task<IResult>
        GetQuarantineAsync(
            Guid organizationId,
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

        if (actor.Failure is not null)
        {
            return actor.Failure;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactQuarantineTenantService(
                db,
                scanner);

        return await ExecuteQuarantineAsync(
            () =>
                service.GetAsync(
                    organizationId,
                    null,
                    artifactId,
                    versionId,
                    cancellationToken));
    }

    private static async Task<IResult>
        StartScanAsync(
            Guid organizationId,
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

        if (actor.Failure is not null)
        {
            return actor.Failure;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactQuarantineTenantService(
                db,
                scanner);

        return await ExecuteQuarantineAsync(
            () =>
                service.StartAsync(
                    new StartArtifactMalwareScanCommand(
                        organizationId,
                        null,
                        artifactId,
                        versionId,
                        actor.Actor!),
                    cancellationToken));
    }

    private static async Task<IResult>
        RefreshScanAsync(
            Guid organizationId,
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

        if (actor.Failure is not null)
        {
            return actor.Failure;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactQuarantineTenantService(
                db,
                scanner);

        return await ExecuteQuarantineAsync(
            () =>
                service.RefreshAsync(
                    new RefreshArtifactMalwareScanCommand(
                        organizationId,
                        null,
                        artifactId,
                        versionId,
                        actor.Actor!),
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

        if (
            current.TargetOrganizationId !=
                organizationId)
        {
            return new ActorResolution(
                null,
                Results.NotFound());
        }

        /*
         * Organization Library ingestion is never available
         * through an Assessment-scoped external grant.
         *
         * A Provider user may operate through a valid
         * ProviderDelegated target context, but the resulting
         * evidence remains Organization-owned.
         */
        if (
            current.AccessPath ==
                AccessPath.ExternalGrant ||
            current.AssessmentId.HasValue)
        {
            return new ActorResolution(
                null,
                Results.Forbid());
        }

        if (
            !DefinitionSchemaActorContextFactory.TryCreate(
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
        ExecuteUploadAsync<T>(
            Func<Task<T>> operation)
    {
        try
        {
            return Results.Ok(
                await operation());
        }
        catch (
            ArtifactUploadConcurrencyException
                exception)
        {
            return Results.Conflict(
                new
                {
                    error =
                        exception.Message
                });
        }
        catch (
            ArtifactUploadValidationException
                exception)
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
            ArtifactObjectStorageUnavailableException
                exception)
        {
            return Results.Problem(
                statusCode:
                    StatusCodes
                        .Status503ServiceUnavailable,
                title:
                    "Artifact storage unavailable",
                detail:
                    exception.Message);
        }
    }

    private static async Task<IResult>
        ExecuteQuarantineAsync<T>(
            Func<Task<T>> operation)
    {
        try
        {
            return Results.Ok(
                await operation());
        }
        catch (
            ArtifactQuarantineValidationException
                exception)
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
            ArtifactMalwareScannerUnavailableException
                exception)
        {
            return Results.Problem(
                statusCode:
                    StatusCodes
                        .Status503ServiceUnavailable,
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