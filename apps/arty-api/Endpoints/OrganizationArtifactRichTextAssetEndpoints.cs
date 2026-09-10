using Arty.Api.Authorization;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Services;
using Arty.Application.Artifacts;
using Arty.Application.Security;
using Arty.Domain.Security;

namespace Arty.Api.Endpoints;

public static class
    OrganizationArtifactRichTextAssetEndpoints
{
    public static void
        MapOrganizationArtifactRichTextAssetEndpoints(
            this WebApplication app)
    {
        var group =
            app.MapGroup(
                    "/api/organizations/{organizationId:guid}/artifacts/library/{artifactId:guid}/rich-text-assets")
                .EnforceTargetOrganizationBoundary();

        group.MapGet(
                "",
                ListReleasedAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.View);

        group.MapPost(
                "",
                StartAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.Upload);

        group.MapGet(
                "/{assetId:guid}",
                GetAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.View);

        group.MapPost(
                "/{assetId:guid}/parts/{partNumber:int}/authorize",
                AuthorizePartAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.Upload);

        group.MapPost(
                "/{assetId:guid}/parts/{partNumber:int}/complete",
                CompletePartAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.Upload);

        group.MapPost(
                "/{assetId:guid}/complete",
                CompleteAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.Upload);

        group.MapPost(
                "/{assetId:guid}/scan/retry",
                RetryScanAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.Upload);

        group.MapPost(
                "/{assetId:guid}/scan/refresh",
                RefreshScanAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.Upload);

        group.MapPost(
                "/{assetId:guid}/view-authorization",
                AuthorizeViewAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.View);

        group.MapPost(
                "/{assetId:guid}/preview-authorization",
                AuthorizePreviewAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.View);

        group.MapPost(
                "/{assetId:guid}/abort",
                AbortAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.Upload);
    }

    private static async Task<IResult>
        ListReleasedAsync(
            Guid organizationId,
            Guid artifactId,
            string? search,
            int? page,
            int? pageSize,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            IArtifactObjectStorage storage,
            IArtifactMalwareScanner scanner,
            IHttpClientFactory httpClientFactory,
            OrganizationArtifactRichTextAssetLimits limits,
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

        return await ExecuteAsync(
            () =>
                Service(
                    db,
                    storage,
                    scanner,
                    httpClientFactory,
                    limits)
                .ListReleasedAsync(
                    new
                        ListOrganizationArtifactRichTextAssetsCommand(
                            organizationId,
                            artifactId,
                            search,
                            page,
                            pageSize,
                            actor.Actor!),
                    cancellationToken));
    }
    private static async Task<IResult>
        StartAsync(
            Guid organizationId,
            Guid artifactId,
            StartOrganizationArtifactRichTextAssetRequest
                request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            IArtifactObjectStorage storage,
            IArtifactMalwareScanner scanner,
            IHttpClientFactory httpClientFactory,
            OrganizationArtifactRichTextAssetLimits limits,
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

        return await ExecuteAsync(
            () =>
                Service(
                    db,
                    storage,
                    scanner,
                    httpClientFactory,
                    limits)
                .StartAsync(
                    new
                        StartOrganizationArtifactRichTextAssetCommand(
                            organizationId,
                            artifactId,
                            request.OperationId,
                            request.FileName,
                            request.ContentType,
                            request.FileSizeBytes,
                            request.ExpectedSha256,
                            actor.Actor!),
                    cancellationToken));
    }

    private static async Task<IResult>
        GetAsync(
            Guid organizationId,
            Guid artifactId,
            Guid assetId,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            IArtifactObjectStorage storage,
            IArtifactMalwareScanner scanner,
            IHttpClientFactory httpClientFactory,
            OrganizationArtifactRichTextAssetLimits limits,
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

        return await ExecuteAsync(
            () =>
                Service(
                    db,
                    storage,
                    scanner,
                    httpClientFactory,
                    limits)
                .GetAsync(
                    organizationId,
                    artifactId,
                    assetId,
                    cancellationToken));
    }

    private static async Task<IResult>
        AuthorizePartAsync(
            Guid organizationId,
            Guid artifactId,
            Guid assetId,
            int partNumber,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            IArtifactObjectStorage storage,
            IArtifactMalwareScanner scanner,
            IHttpClientFactory httpClientFactory,
            OrganizationArtifactRichTextAssetLimits limits,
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

        return await ExecuteAsync(
            () =>
                Service(
                    db,
                    storage,
                    scanner,
                    httpClientFactory,
                    limits)
                .AuthorizePartAsync(
                    new
                        AuthorizeOrganizationArtifactRichTextAssetPartCommand(
                            organizationId,
                            artifactId,
                            assetId,
                            partNumber,
                            actor.Actor!),
                    cancellationToken));
    }

    private static async Task<IResult>
        CompletePartAsync(
            Guid organizationId,
            Guid artifactId,
            Guid assetId,
            int partNumber,
            CompleteOrganizationArtifactRichTextAssetPartRequest
                request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            IArtifactObjectStorage storage,
            IArtifactMalwareScanner scanner,
            IHttpClientFactory httpClientFactory,
            OrganizationArtifactRichTextAssetLimits limits,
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

        return await ExecuteAsync(
            () =>
                Service(
                    db,
                    storage,
                    scanner,
                    httpClientFactory,
                    limits)
                .RecordPartAsync(
                    new
                        RecordOrganizationArtifactRichTextAssetPartCommand(
                            organizationId,
                            artifactId,
                            assetId,
                            partNumber,
                            request.Bytes,
                            request.Sha256,
                            request.ProviderETag,
                            actor.Actor!),
                    cancellationToken));
    }

    private static async Task<IResult>
        CompleteAsync(
            Guid organizationId,
            Guid artifactId,
            Guid assetId,
            OrganizationArtifactRichTextAssetConcurrencyRequest
                request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            IArtifactObjectStorage storage,
            IArtifactMalwareScanner scanner,
            IHttpClientFactory httpClientFactory,
            OrganizationArtifactRichTextAssetLimits limits,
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

        return await ExecuteAsync(
            () =>
                Service(
                    db,
                    storage,
                    scanner,
                    httpClientFactory,
                    limits)
                .CompleteAsync(
                    new
                        CompleteOrganizationArtifactRichTextAssetCommand(
                            organizationId,
                            artifactId,
                            assetId,
                            request.ExpectedConcurrencyToken,
                            actor.Actor!),
                    cancellationToken));
    }

    private static async Task<IResult>
        RetryScanAsync(
            Guid organizationId,
            Guid artifactId,
            Guid assetId,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            IArtifactObjectStorage storage,
            IArtifactMalwareScanner scanner,
            IHttpClientFactory httpClientFactory,
            OrganizationArtifactRichTextAssetLimits limits,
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

        return await ExecuteAsync(
            () =>
                Service(
                    db,
                    storage,
                    scanner,
                    httpClientFactory,
                    limits)
                .RetryScanAsync(
                    new
                        RetryOrganizationArtifactRichTextAssetScanCommand(
                            organizationId,
                            artifactId,
                            assetId,
                            actor.Actor!),
                    cancellationToken));
    }

    private static async Task<IResult>
        RefreshScanAsync(
            Guid organizationId,
            Guid artifactId,
            Guid assetId,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            IArtifactObjectStorage storage,
            IArtifactMalwareScanner scanner,
            IHttpClientFactory httpClientFactory,
            OrganizationArtifactRichTextAssetLimits limits,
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

        return await ExecuteAsync(
            () =>
                Service(
                    db,
                    storage,
                    scanner,
                    httpClientFactory,
                    limits)
                .RefreshScanAsync(
                    new
                        RefreshOrganizationArtifactRichTextAssetScanCommand(
                            organizationId,
                            artifactId,
                            assetId,
                            actor.Actor!),
                    cancellationToken));
    }

    private static async Task<IResult>
        AuthorizeViewAsync(
            Guid organizationId,
            Guid artifactId,
            Guid assetId,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            IArtifactObjectStorage storage,
            IArtifactMalwareScanner scanner,
            IHttpClientFactory httpClientFactory,
            OrganizationArtifactRichTextAssetLimits limits,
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

        return await ExecuteAsync(
            () =>
                Service(
                    db,
                    storage,
                    scanner,
                    httpClientFactory,
                    limits)
                .AuthorizeViewAsync(
                    new
                        AuthorizeOrganizationArtifactRichTextAssetViewCommand(
                            organizationId,
                            artifactId,
                            assetId,
                            actor.Actor!),
                    cancellationToken));
    }

    private static async Task<IResult>
        AuthorizePreviewAsync(
            Guid organizationId,
            Guid artifactId,
            Guid assetId,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            IArtifactObjectStorage storage,
            IHttpClientFactory httpClientFactory,
            OrganizationArtifactRichTextAssetPreviewLimits
                previewLimits,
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
            new OrganizationArtifactRichTextAssetPreviewTenantService(
                db,
                storage,
                httpClientFactory,
                previewLimits);

        return await ExecuteAsync(
            () =>
                service.AuthorizeAsync(
                    new
                        AuthorizeOrganizationArtifactRichTextAssetPreviewCommand(
                            organizationId,
                            artifactId,
                            assetId,
                            actor.Actor!),
                    cancellationToken));
    }
    private static async Task<IResult>
        AbortAsync(
            Guid organizationId,
            Guid artifactId,
            Guid assetId,
            OrganizationArtifactRichTextAssetConcurrencyRequest
                request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            IArtifactObjectStorage storage,
            IArtifactMalwareScanner scanner,
            IHttpClientFactory httpClientFactory,
            OrganizationArtifactRichTextAssetLimits limits,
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

        return await ExecuteAsync(
            () =>
                Service(
                    db,
                    storage,
                    scanner,
                    httpClientFactory,
                    limits)
                .AbortAsync(
                    new
                        AbortOrganizationArtifactRichTextAssetCommand(
                            organizationId,
                            artifactId,
                            assetId,
                            request.ExpectedConcurrencyToken,
                            actor.Actor!),
                    cancellationToken));
    }

    private static
        OrganizationArtifactRichTextAssetTenantService
        Service(
            TenantDbContext db,
            IArtifactObjectStorage storage,
            IArtifactMalwareScanner scanner,
            IHttpClientFactory httpClientFactory,
            OrganizationArtifactRichTextAssetLimits limits)
    {
        return new(
            db,
            storage,
            scanner,
            httpClientFactory,
            limits);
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
            return new(
                null,
                Results.Unauthorized());
        }

        if (
            current.TargetOrganizationId !=
                organizationId)
        {
            return new(
                null,
                Results.NotFound());
        }

        /*
         * Organization library rich-text media has the same
         * security boundary as Organization Artifact ingestion:
         * direct target membership or explicit Provider delegation.
         * Assessment external-grant scope is not valid here.
         */
        if (
            current.AccessPath ==
                AccessPath.ExternalGrant ||
            current.AssessmentId.HasValue)
        {
            return new(
                null,
                Results.Forbid());
        }

        if (
            !DefinitionSchemaActorContextFactory
                .TryCreate(
                    current,
                    organizationId,
                    out var actor))
        {
            return new(
                null,
                Results.NotFound());
        }

        return new(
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
            OrganizationArtifactRichTextAssetConcurrencyException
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
            OrganizationArtifactRichTextAssetValidationException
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
        catch (NotSupportedException)
        {
            return Results.Problem(
                statusCode:
                    StatusCodes
                        .Status503ServiceUnavailable,
                title:
                    "Rich-text image storage unavailable",
                detail:
                    "The authoritative Organization storage provider does not support a required rich-text image operation.");
        }
    }

    private sealed record ActorResolution(
        DefinitionActorContext? Actor,
        IResult? Failure);
}

public sealed record
    StartOrganizationArtifactRichTextAssetRequest(
        Guid OperationId,
        string FileName,
        string ContentType,
        long FileSizeBytes,
        string ExpectedSha256);

public sealed record
    CompleteOrganizationArtifactRichTextAssetPartRequest(
        long Bytes,
        string Sha256,
        string ProviderETag);

public sealed record
    OrganizationArtifactRichTextAssetConcurrencyRequest(
        Guid ExpectedConcurrencyToken);
