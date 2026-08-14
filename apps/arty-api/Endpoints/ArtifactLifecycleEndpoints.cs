using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Services;
using Arty.Application.Artifacts;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Endpoints;

public static class ArtifactLifecycleEndpoints
{
    public static void MapArtifactLifecycleEndpoints(
        this WebApplication app)
    {
        var group =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts/{artifactId:guid}");

        group.MapGet(
            "/lifecycle",
            GetLifecycleAsync)
            .RequirePermission(
                "artifact.view");

        group.MapGet(
            "/history",
            GetHistoryAsync)
            .RequirePermission(
                "artifact.view");

        group.MapGet(
            "/bindings",
            GetBindingsAsync)
            .RequirePermission(
                "artifact.view");

        group.MapPost(
            "/review",
            ReviewAsync)
            .RequirePermission(
                "artifact.review");

        group.MapPost(
            "/request-changes",
            RequestChangesAsync)
            .RequirePermission(
                "artifact.review");

        group.MapPost(
            "/reject",
            RejectAsync)
            .RequirePermission(
                "artifact.review");

        group.MapPost(
            "/approve",
            ApproveAsync)
            .RequirePermission(
                "artifact.approve");

        group.MapPost(
            "/versions/replace",
            ReplaceVersionAsync)
            .RequirePermission(
                "artifact.upload");

        group.MapPost(
            "/versions/{versionId:guid}/freshness",
            SetFreshnessAsync)
            .RequirePermission(
                "artifact.upload");

        group.MapPost(
            "/versions/{versionId:guid}/finalize",
            FinalizeVersionAsync)
            .RequirePermission(
                "artifact.approve");

        group.MapPost(
            "/versions/{versionId:guid}/bind",
            BindVersionAsync)
            .RequirePermission(
                "artifact.approve");

        group.MapPost(
            "/archive",
            ArchiveAsync)
            .RequirePermission(
                "artifact.upload");

        group.MapPost(
            "/restore",
            RestoreAsync)
            .RequirePermission(
                "artifact.upload");
    }

    private static async Task<IResult>
        GetLifecycleAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid artifactId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var artifact =
            await db.Artifacts
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            artifactId &&
                        x.AssessmentId ==
                            assessmentId,
                    cancellationToken);

        if (artifact is null)
        {
            return Results.NotFound();
        }

        var currentVersion =
            artifact.CurrentVersionId.HasValue
                ? await db.ArtifactVersions
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        x =>
                            x.Id ==
                                artifact.CurrentVersionId.Value,
                        cancellationToken)
                : null;

        var finalizedVersion =
            artifact.CurrentFinalizedVersionId.HasValue
                ? await db.ArtifactVersions
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        x =>
                            x.Id ==
                                artifact.CurrentFinalizedVersionId.Value,
                        cancellationToken)
                : null;

        return Results.Ok(
            new
            {
                artifact.Id,
                artifact.AssessmentId,
                artifact.Name,
                artifact.Status,
                artifact.IsDeleted,
                artifact.DeletedAtUtc,
                artifact.ArchivedFromStatus,
                artifact.ArchiveReason,
                artifact.RestoredAtUtc,
                artifact.CurrentVersionId,
                artifact.CurrentFinalizedVersionId,
                artifact.ConcurrencyToken,

                CurrentVersion =
                    ProjectVersion(
                        currentVersion),

                CurrentFinalizedVersion =
                    ProjectVersion(
                        finalizedVersion)
            });
    }

    private static async Task<IResult>
        GetHistoryAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid artifactId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var items =
            await db.ArtifactLifecycleEvents
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessmentId &&
                        x.ArtifactId ==
                            artifactId)
                .OrderByDescending(
                    x => x.OccurredAtUtc)
                .ToListAsync(
                    cancellationToken);

        return Results.Ok(
            items);
    }

    private static async Task<IResult>
        GetBindingsAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid artifactId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var items =
            await db.AssessmentArtifactVersionBindings
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessmentId &&
                        x.ArtifactId ==
                            artifactId)
                .OrderByDescending(
                    x => x.BoundAtUtc)
                .ToListAsync(
                    cancellationToken);

        return Results.Ok(
            items);
    }

    private static Task<IResult> ReviewAsync(
        Guid organizationId,
        Guid assessmentId,
        Guid artifactId,
        ArtifactLifecycleTransitionRequest request,
        TenantDbContextResolver resolver,
        ICurrentSecurityContext securityContext,
        CancellationToken cancellationToken)
    {
        return TransitionAsync(
            organizationId,
            assessmentId,
            artifactId,
            request,
            ArtifactLifecycleStates.InReview,
            resolver,
            securityContext,
            cancellationToken);
    }

    private static Task<IResult> RequestChangesAsync(
        Guid organizationId,
        Guid assessmentId,
        Guid artifactId,
        ArtifactLifecycleTransitionRequest request,
        TenantDbContextResolver resolver,
        ICurrentSecurityContext securityContext,
        CancellationToken cancellationToken)
    {
        return TransitionAsync(
            organizationId,
            assessmentId,
            artifactId,
            request,
            ArtifactLifecycleStates.ChangesRequested,
            resolver,
            securityContext,
            cancellationToken);
    }

    private static Task<IResult> RejectAsync(
        Guid organizationId,
        Guid assessmentId,
        Guid artifactId,
        ArtifactLifecycleTransitionRequest request,
        TenantDbContextResolver resolver,
        ICurrentSecurityContext securityContext,
        CancellationToken cancellationToken)
    {
        return TransitionAsync(
            organizationId,
            assessmentId,
            artifactId,
            request,
            ArtifactLifecycleStates.Rejected,
            resolver,
            securityContext,
            cancellationToken);
    }

    private static Task<IResult> ApproveAsync(
        Guid organizationId,
        Guid assessmentId,
        Guid artifactId,
        ArtifactLifecycleTransitionRequest request,
        TenantDbContextResolver resolver,
        ICurrentSecurityContext securityContext,
        CancellationToken cancellationToken)
    {
        return TransitionAsync(
            organizationId,
            assessmentId,
            artifactId,
            request,
            ArtifactLifecycleStates.Approved,
            resolver,
            securityContext,
            cancellationToken);
    }

    private static async Task<IResult>
        TransitionAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid artifactId,
            ArtifactLifecycleTransitionRequest request,
            string targetState,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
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
            new ArtifactLifecycleTenantService(
                db);

        return await ExecuteAsync(
            () =>
                service.TransitionAsync(
                    new ArtifactLifecycleTransitionCommand(
                        assessmentId,
                        artifactId,
                        request.ExpectedConcurrencyToken,
                        targetState,
                        request.Reason,
                        actor.Actor),
                    cancellationToken));
    }

    private static async Task<IResult>
        ReplaceVersionAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid artifactId,
            ReplaceArtifactVersionRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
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
            new ArtifactLifecycleTenantService(
                db);

        return await ExecuteAsync(
            () =>
                service.ReplaceVersionAsync(
                    new ReplaceArtifactVersionCommand(
                        assessmentId,
                        artifactId,
                        request.ExpectedConcurrencyToken,
                        request.ExpectedCurrentVersionId,
                        request.FileName,
                        request.StorageObjectKey,
                        request.ContentType,
                        request.FileSizeBytes,
                        request.Sha256Hash,
                        request.Notes,
                        request.CreatedBy,
                        request.EvidenceObservedAtUtc,
                        request.FreshUntilUtc,
                        request.ExpiresAtUtc,
                        request.ReplacementReason,
                        actor.Actor),
                    cancellationToken));
    }

    private static async Task<IResult>
        SetFreshnessAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid artifactId,
            Guid versionId,
            ArtifactVersionFreshnessRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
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
            new ArtifactLifecycleTenantService(
                db);

        return await ExecuteAsync(
            () =>
                service.SetFreshnessAsync(
                    new ArtifactVersionFreshnessCommand(
                        assessmentId,
                        artifactId,
                        versionId,
                        request.EvidenceObservedAtUtc,
                        request.FreshUntilUtc,
                        request.ExpiresAtUtc,
                        actor.Actor),
                    cancellationToken));
    }

    private static async Task<IResult>
        FinalizeVersionAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid artifactId,
            Guid versionId,
            ArtifactConcurrencyRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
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
            new ArtifactLifecycleTenantService(
                db);

        return await ExecuteAsync(
            () =>
                service.FinalizeVersionAsync(
                    new FinalizeArtifactVersionCommand(
                        assessmentId,
                        artifactId,
                        versionId,
                        request.ExpectedConcurrencyToken,
                        actor.Actor),
                    cancellationToken));
    }

    private static async Task<IResult>
        BindVersionAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid artifactId,
            Guid versionId,
            BindArtifactVersionRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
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
            new ArtifactLifecycleTenantService(
                db);

        return await ExecuteAsync(
            async () =>
                new
                {
                    BindingId =
                        await service.BindVersionAsync(
                            new BindArtifactVersionCommand(
                                assessmentId,
                                artifactId,
                                versionId,
                                request.AssessmentArtifactRequirementId,
                                request.BindingType,
                                actor.Actor),
                            cancellationToken)
                });
    }

    private static async Task<IResult>
        ArchiveAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid artifactId,
            ArchiveArtifactRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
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
            new ArtifactLifecycleTenantService(
                db);

        return await ExecuteAsync(
            () =>
                service.ArchiveAsync(
                    new ArchiveArtifactCommand(
                        assessmentId,
                        artifactId,
                        request.ExpectedConcurrencyToken,
                        request.Reason,
                        actor.Actor),
                    cancellationToken));
    }

    private static async Task<IResult>
        RestoreAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid artifactId,
            ArtifactConcurrencyRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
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
            new ArtifactLifecycleTenantService(
                db);

        return await ExecuteAsync(
            () =>
                service.RestoreAsync(
                    new RestoreArtifactCommand(
                        assessmentId,
                        artifactId,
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

        if (!DefinitionSchemaActorContextFactory
            .TryCreate(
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
            ArtifactLifecycleConcurrencyException exception)
        {
            return Results.Conflict(
                new
                {
                    error =
                        exception.Message
                });
        }
        catch (
            ArtifactLifecycleValidationException exception)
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
            InvalidOperationException exception)
        {
            return Results.Conflict(
                new
                {
                    error =
                        exception.Message
                });
        }
    }

    private static object? ProjectVersion(
        Arty.Api.Data.Tenant.Entities.ArtifactVersion? version)
    {
        if (version is null)
        {
            return null;
        }

        return new
        {
            version.Id,
            version.VersionNumber,
            version.LifecycleState,
            version.FileName,
            version.ContentType,
            version.FileSizeBytes,
            version.Sha256Hash,
            version.EvidenceObservedAtUtc,
            version.FreshUntilUtc,
            version.ExpiresAtUtc,
            version.FinalizedAtUtc,
            version.FinalizedByUserId,
            version.ReplacesVersionId,
            version.ReplacementReason,

            FreshnessState =
                ArtifactFreshnessEvaluator.Evaluate(
                    new ArtifactFreshnessWindow(
                        version.EvidenceObservedAtUtc,
                        version.FreshUntilUtc,
                        version.ExpiresAtUtc),
                    DateTime.UtcNow)
        };
    }

    private sealed record ActorResolution(
        DefinitionActorContext? Actor,
        IResult? Failure);
}

public sealed record ArtifactLifecycleTransitionRequest(
    Guid ExpectedConcurrencyToken,
    string? Reason);

public sealed record ArtifactConcurrencyRequest(
    Guid ExpectedConcurrencyToken);

public sealed record ArchiveArtifactRequest(
    Guid ExpectedConcurrencyToken,
    string? Reason);

public sealed record ArtifactVersionFreshnessRequest(
    DateTime? EvidenceObservedAtUtc,
    DateTime? FreshUntilUtc,
    DateTime? ExpiresAtUtc);

public sealed record ReplaceArtifactVersionRequest(
    Guid ExpectedConcurrencyToken,
    Guid ExpectedCurrentVersionId,
    string FileName,
    string StorageObjectKey,
    string? ContentType,
    long FileSizeBytes,
    string Sha256Hash,
    string? Notes,
    string? CreatedBy,
    DateTime? EvidenceObservedAtUtc,
    DateTime? FreshUntilUtc,
    DateTime? ExpiresAtUtc,
    string ReplacementReason);

public sealed record BindArtifactVersionRequest(
    Guid? AssessmentArtifactRequirementId,
    string BindingType);