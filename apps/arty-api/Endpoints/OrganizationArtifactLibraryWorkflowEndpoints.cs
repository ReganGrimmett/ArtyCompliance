using Arty.Api.Authorization;
using Arty.Api.Data;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Services;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Endpoints;

public static class
    OrganizationArtifactLibraryWorkflowEndpoints
{
    public static void
        MapOrganizationArtifactLibraryWorkflowEndpoints(
            this WebApplication app)
    {
        var group =
            app.MapGroup(
                    "/api/organizations/{organizationId:guid}/artifacts/library")
                .EnforceTargetOrganizationBoundary();

        group.MapGet(
                "/summary",
                GetSummaryAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.View);

        /*
         * Existing evidence/file versions remain separately readable.
         */
        group.MapGet(
                "/{artifactId:guid}/versions",
                ListEvidenceVersionsAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.View);

        group.MapGet(
                "/{artifactId:guid}/publication",
                GetPublicationAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.View);

        group.MapGet(
                "/{artifactId:guid}/revisions",
                ListPublicationRevisionsAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.View);

        group.MapGet(
                "/{artifactId:guid}/history",
                ListHistoryAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.View);

        /*
         * Author boundary:
         * working Draft -> immutable published candidate.
         */
        group.MapPost(
                "/{artifactId:guid}/publish",
                PublishAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.Upload);

        /*
         * Governance boundary:
         * exact pending publication revision receives disposition.
         */
        group.MapPost(
                "/{artifactId:guid}/request-changes",
                RequestChangesAsync)
            .RequirePermission(
                ArtyPermissions.Artifact
                    .GovernanceManage);

        group.MapPost(
                "/{artifactId:guid}/reject",
                RejectAsync)
            .RequirePermission(
                ArtyPermissions.Artifact
                    .GovernanceManage);

        group.MapPost(
                "/{artifactId:guid}/approve",
                ApproveAsync)
            .RequirePermission(
                ArtyPermissions.Artifact
                    .GovernanceManage);
    }

    private static async Task<IResult>
        GetSummaryAsync(
            Guid organizationId,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var access =
            await ResolveLibraryActorAsync(
                organizationId,
                securityContext,
                cancellationToken);

        if (access.Actor is null)
        {
            return access.Failure!;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new OrganizationArtifactTenantService(
                db);

        return await ExecuteAsync(
            async () =>
                Results.Ok(
                    await service
                        .GetLibrarySummaryAsync(
                            organizationId,
                            cancellationToken)));
    }

    private static async Task<IResult>
        ListEvidenceVersionsAsync(
            Guid organizationId,
            Guid artifactId,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var access =
            await ResolveLibraryActorAsync(
                organizationId,
                securityContext,
                cancellationToken);

        if (access.Actor is null)
        {
            return access.Failure!;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new OrganizationArtifactTenantService(
                db);

        return await ExecuteAsync(
            async () =>
                Results.Ok(
                    await service.ListVersionsAsync(
                        organizationId,
                        artifactId,
                        cancellationToken)));
    }

    private static async Task<IResult>
        GetPublicationAsync(
            Guid organizationId,
            Guid artifactId,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var access =
            await ResolveLibraryActorAsync(
                organizationId,
                securityContext,
                cancellationToken);

        if (access.Actor is null)
        {
            return access.Failure!;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new OrganizationArtifactPublicationTenantService(
                db);

        return await ExecuteAsync(
            async () =>
                Results.Ok(
                    await service.GetPublicationAsync(
                        organizationId,
                        artifactId,
                        cancellationToken)));
    }

    private static async Task<IResult>
        ListPublicationRevisionsAsync(
            Guid organizationId,
            Guid artifactId,
            ArtyDbContext controlDb,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var access =
            await ResolveLibraryActorAsync(
                organizationId,
                securityContext,
                cancellationToken);

        if (access.Actor is null)
        {
            return access.Failure!;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new OrganizationArtifactPublicationTenantService(
                db);

        return await ExecuteAsync(
            async () =>
            {
                var revisions =
                    await service.ListRevisionsAsync(
                        organizationId,
                        artifactId,
                        cancellationToken);

                var names =
                    await LoadUserDisplayNamesAsync(
                        controlDb,
                        revisions
                            .Select(
                                revision =>
                                    revision.PublishedByUserId)
                            .Concat(
                                revisions
                                    .Where(
                                        revision =>
                                            revision.ReviewedByUserId
                                                .HasValue)
                                    .Select(
                                        revision =>
                                            revision.ReviewedByUserId!
                                                .Value)),
                        cancellationToken);

                var enriched =
                    revisions
                        .Select(
                            revision =>
                                revision with
                                {
                                    PublishedByDisplayName =
                                        ResolveDisplayName(
                                            names,
                                            revision.PublishedByUserId),

                                    ReviewedByDisplayName =
                                        revision.ReviewedByUserId
                                            .HasValue
                                            ? ResolveDisplayName(
                                                names,
                                                revision.ReviewedByUserId
                                                    .Value)
                                            : null
                                })
                        .ToArray();

                return Results.Ok(
                    enriched);
            });
    }

    private static async Task<IResult>
        ListHistoryAsync(
            Guid organizationId,
            Guid artifactId,
            ArtyDbContext controlDb,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var access =
            await ResolveLibraryActorAsync(
                organizationId,
                securityContext,
                cancellationToken);

        if (access.Actor is null)
        {
            return access.Failure!;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new OrganizationArtifactPublicationTenantService(
                db);

        return await ExecuteAsync(
            async () =>
            {
                var history =
                    await service.ListHistoryAsync(
                        organizationId,
                        artifactId,
                        cancellationToken);

                var names =
                    await LoadUserDisplayNamesAsync(
                        controlDb,
                        history.Select(
                            item =>
                                item.UserId),
                        cancellationToken);

                return Results.Ok(
                    history
                        .Select(
                            item =>
                                item with
                                {
                                    ActorDisplayName =
                                        ResolveDisplayName(
                                            names,
                                            item.UserId)
                                })
                        .ToArray());
            });
    }

    private static async Task<IResult>
        PublishAsync(
            Guid organizationId,
            Guid artifactId,
            OrganizationArtifactPublishRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var access =
            await ResolveLibraryActorAsync(
                organizationId,
                securityContext,
                cancellationToken);

        if (access.Actor is null)
        {
            return access.Failure!;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new OrganizationArtifactPublicationTenantService(
                db);

        return await ExecuteAsync(
            async () =>
                Results.Ok(
                    await service.PublishAsync(
                        new PublishOrganizationArtifactCommand(
                            organizationId,
                            artifactId,
                            request.ExpectedConcurrencyToken,
                            request.Comment,
                            access.Actor),
                        cancellationToken)));
    }

    private static Task<IResult>
        RequestChangesAsync(
            Guid organizationId,
            Guid artifactId,
            OrganizationArtifactPublicationReviewRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        return ReviewAsync(
            organizationId,
            artifactId,
            request,
            OrganizationArtifactPublicationStates
                .ChangesRequested,
            resolver,
            securityContext,
            cancellationToken);
    }

    private static Task<IResult>
        RejectAsync(
            Guid organizationId,
            Guid artifactId,
            OrganizationArtifactPublicationReviewRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        return ReviewAsync(
            organizationId,
            artifactId,
            request,
            OrganizationArtifactPublicationStates
                .Declined,
            resolver,
            securityContext,
            cancellationToken);
    }

    private static Task<IResult>
        ApproveAsync(
            Guid organizationId,
            Guid artifactId,
            OrganizationArtifactPublicationReviewRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        return ReviewAsync(
            organizationId,
            artifactId,
            request,
            OrganizationArtifactPublicationStates
                .Approved,
            resolver,
            securityContext,
            cancellationToken);
    }

    private static async Task<IResult>
        ReviewAsync(
            Guid organizationId,
            Guid artifactId,
            OrganizationArtifactPublicationReviewRequest request,
            string targetState,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var access =
            await ResolveLibraryActorAsync(
                organizationId,
                securityContext,
                cancellationToken);

        if (access.Actor is null)
        {
            return access.Failure!;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new OrganizationArtifactPublicationTenantService(
                db);

        return await ExecuteAsync(
            async () =>
                Results.Ok(
                    await service.ReviewAsync(
                        new ReviewOrganizationArtifactPublicationCommand(
                            organizationId,
                            artifactId,
                            request.RevisionId,
                            request.ExpectedConcurrencyToken,
                            targetState,
                            request.Reason,
                            access.Actor),
                        cancellationToken)));
    }

    private static async Task<
        IReadOnlyDictionary<string, string>>
        LoadUserDisplayNamesAsync(
            ArtyDbContext controlDb,
            IEnumerable<Guid> userIds,
            CancellationToken cancellationToken)
    {
        var ids =
            userIds
                .Where(
                    userId =>
                        userId !=
                            Guid.Empty)
                .Select(
                    userId =>
                        userId.ToString())
                .Distinct(
                    StringComparer.OrdinalIgnoreCase)
                .ToArray();

        if (ids.Length == 0)
        {
            return new Dictionary<
                string,
                string>(
                    StringComparer.OrdinalIgnoreCase);
        }

        var users =
            await controlDb.Users
                .AsNoTracking()
                .Where(
                    user =>
                        ids.Contains(
                            user.Id))
                .Select(
                    user =>
                        new
                        {
                            user.Id,
                            user.DisplayName
                        })
                .ToArrayAsync(
                    cancellationToken);

        return users.ToDictionary(
            user =>
                user.Id,
            user =>
                string.IsNullOrWhiteSpace(
                    user.DisplayName)
                    ? user.Id
                    : user.DisplayName,
            StringComparer.OrdinalIgnoreCase);
    }

    private static string ResolveDisplayName(
        IReadOnlyDictionary<string, string> names,
        Guid userId)
    {
        if (userId == Guid.Empty)
        {
            return "Arty System";
        }

        return names.TryGetValue(
            userId.ToString(),
            out var displayName)
            ? displayName
            : $"User {userId.ToString()[..8]}";
    }

    private static async Task<ActorResolution>
        ResolveLibraryActorAsync(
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

        if (
            current.AccessPath ==
                AccessPath.ExternalGrant)
        {
            return new(
                null,
                Results.Forbid());
        }

        if (current.AssessmentId.HasValue)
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
        ExecuteAsync(
            Func<Task<IResult>> operation)
    {
        try
        {
            return await operation();
        }
        catch (
            OrganizationArtifactTenantException
                exception)
        {
            return Results.Json(
                new
                {
                    error =
                        exception.Message,

                    code =
                        exception.Code
                },
                statusCode:
                    exception.StatusCode);
        }
    }

    private sealed record ActorResolution(
        DefinitionActorContext? Actor,
        IResult? Failure);
}

public sealed record
    OrganizationArtifactPublishRequest(
        Guid ExpectedConcurrencyToken,
        string? Comment);

public sealed record
    OrganizationArtifactPublicationReviewRequest(
        Guid ExpectedConcurrencyToken,
        Guid RevisionId,
        string Reason);
