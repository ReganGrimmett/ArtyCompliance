// Step 237H: Organization Artifact Library operational workflow endpoints.

using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Services;
using Arty.Application.Artifacts;
using Arty.Application.Security;
using Arty.Domain.Security;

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

        group.MapGet(
                "/{artifactId:guid}/versions",
                ListVersionsAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.View);

        group.MapPost(
                "/{artifactId:guid}/review",
                SendToReviewAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.Upload);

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
        ListVersionsAsync(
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

    private static Task<IResult>
        SendToReviewAsync(
            Guid organizationId,
            Guid artifactId,
            OrganizationArtifactReviewTransitionRequest
                request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        return TransitionAsync(
            organizationId,
            artifactId,
            request,
            ArtifactLifecycleStates.InReview,
            resolver,
            securityContext,
            cancellationToken);
    }

    private static Task<IResult>
        RequestChangesAsync(
            Guid organizationId,
            Guid artifactId,
            OrganizationArtifactReviewTransitionRequest
                request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        return TransitionAsync(
            organizationId,
            artifactId,
            request,
            ArtifactLifecycleStates.ChangesRequested,
            resolver,
            securityContext,
            cancellationToken);
    }

    private static Task<IResult>
        RejectAsync(
            Guid organizationId,
            Guid artifactId,
            OrganizationArtifactReviewTransitionRequest
                request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        return TransitionAsync(
            organizationId,
            artifactId,
            request,
            ArtifactLifecycleStates.Rejected,
            resolver,
            securityContext,
            cancellationToken);
    }

    private static Task<IResult>
        ApproveAsync(
            Guid organizationId,
            Guid artifactId,
            OrganizationArtifactReviewTransitionRequest
                request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        return TransitionAsync(
            organizationId,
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
            Guid artifactId,
            OrganizationArtifactReviewTransitionRequest
                request,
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
            new OrganizationArtifactTenantService(
                db);

        return await ExecuteAsync(
            async () =>
                Results.Ok(
                    await service
                        .TransitionLifecycleAsync(
                            new TransitionOrganizationArtifactLifecycleCommand(
                                organizationId,
                                artifactId,
                                request
                                    .ExpectedConcurrencyToken,
                                targetState,
                                request.Reason,
                                access.Actor),
                            cancellationToken)));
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
    OrganizationArtifactReviewTransitionRequest(
        Guid ExpectedConcurrencyToken,
        string? Reason);
