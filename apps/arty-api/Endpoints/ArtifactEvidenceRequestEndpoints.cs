using Arty.Api.Authorization;
using Arty.Api.Data;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Services;
using Arty.Api.Services.Assessments;
using Arty.Application.Artifacts;
using Arty.Application.Security;
using Arty.Domain.Security;

namespace Arty.Api.Endpoints;

// STEP234D1T_C_B2_EVIDENCE_REQUEST_ENDPOINTS

public static class ArtifactEvidenceRequestEndpoints
{
    public static void MapArtifactEvidenceRequestEndpoints(
        this WebApplication app)
    {
        var group =
            app.MapGroup(
                    "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts/evidence-requests")
                .EnforceTargetOrganizationBoundary();

        group.MapGet(
                "",
                ListAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.View);

        group.MapGet(
                "/{evidenceRequestId:guid}",
                GetAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.View);

        group.MapPost(
                "",
                CreateAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.Review);

        group.MapPut(
                "/{evidenceRequestId:guid}/assignment",
                AssignAsync)
            .RequirePermission(
                ArtyPermissions.Work.Assign);

        group.MapPost(
                "/{evidenceRequestId:guid}/start",
                StartAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.Upload);

        group.MapPost(
                "/{evidenceRequestId:guid}/submit",
                SubmitAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.Upload);

        group.MapPost(
                "/{evidenceRequestId:guid}/review",
                ReviewAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.Review);

        group.MapPost(
                "/{evidenceRequestId:guid}/request-update",
                RequestUpdateAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.Review);

        group.MapPost(
                "/{evidenceRequestId:guid}/accept",
                AcceptAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.Approve);

        group.MapPost(
                "/{evidenceRequestId:guid}/cancel",
                CancelAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.Review);

        group.MapPost(
                "/{evidenceRequestId:guid}/not-applicable",
                MarkNotApplicableAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.Approve);

        group.MapPost(
                "/{evidenceRequestId:guid}/artifacts/{artifactId:guid}/link",
                LinkArtifactAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.Upload);

        /*
         * Organization Artifacts exposes the same canonical
         * request records. This is a projection boundary only;
         * it never creates Organization-specific request copies.
         */
        var organizationEvidenceRequests =
            app.MapGroup(
                    "/api/organizations/{organizationId:guid}/artifacts/evidence-requests")
                .EnforceTargetOrganizationBoundary();

        organizationEvidenceRequests
            .MapGet(
                "",
                ListOrganizationAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.View);

        organizationEvidenceRequests
            .MapGet(
                "/{evidenceRequestId:guid}",
                GetOrganizationAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.View);
    }

    private static async Task<IResult>
        ListOrganizationAsync(
            Guid organizationId,
            string? search,
            string? statuses,
            string? priorities,
            Guid? assignedToUserId,
            DateTime? dueFromUtc,
            DateTime? dueToUtc,
            int? page,
            int? pageSize,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var context =
            await ResolveOrganizationReadContextAsync(
                organizationId,
                securityContext,
                cancellationToken);

        if (context.Failure is not null)
        {
            return context.Failure;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactEvidenceRequestTenantService(
                db);

        return await ExecuteAsync(
            async () =>
                Results.Ok(
                    await service.ListAsync(
                        new ArtifactEvidenceRequestQuery(
                            organizationId,
                            null,
                            search,
                            ParseCsv(statuses),
                            ParseCsv(priorities),
                            assignedToUserId,
                            dueFromUtc,
                            dueToUtc,
                            page ?? 1,
                            pageSize ?? 25),
                        cancellationToken)));
    }

    private static async Task<IResult>
        GetOrganizationAsync(
            Guid organizationId,
            Guid evidenceRequestId,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var context =
            await ResolveOrganizationReadContextAsync(
                organizationId,
                securityContext,
                cancellationToken);

        if (context.Failure is not null)
        {
            return context.Failure;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactEvidenceRequestTenantService(
                db);

        return await ExecuteAsync(
            async () =>
            {
                var result =
                    await service.GetForOrganizationAsync(
                        organizationId,
                        evidenceRequestId,
                        cancellationToken);

                return result is null
                    ? Results.NotFound()
                    : Results.Ok(result);
            });
    }
    private static async Task<IResult>
        ListAsync(
            Guid organizationId,
            Guid assessmentId,
            string? search,
            string? statuses,
            string? priorities,
            Guid? assignedToUserId,
            DateTime? dueFromUtc,
            DateTime? dueToUtc,
            int? page,
            int? pageSize,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var context =
            await ResolveReadContextAsync(
                organizationId,
                assessmentId,
                securityContext,
                cancellationToken);

        if (context.Failure is not null)
        {
            return context.Failure;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactEvidenceRequestTenantService(
                db);

        return await ExecuteAsync(
            async () =>
                Results.Ok(
                    await service.ListAsync(
                        new ArtifactEvidenceRequestQuery(
                            organizationId,
                            assessmentId,
                            search,
                            ParseCsv(statuses),
                            ParseCsv(priorities),
                            assignedToUserId,
                            dueFromUtc,
                            dueToUtc,
                            page ?? 1,
                            pageSize ?? 25),
                        cancellationToken)));
    }

    private static async Task<IResult>
        GetAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid evidenceRequestId,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var context =
            await ResolveReadContextAsync(
                organizationId,
                assessmentId,
                securityContext,
                cancellationToken);

        if (context.Failure is not null)
        {
            return context.Failure;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactEvidenceRequestTenantService(
                db);

        return await ExecuteAsync(
            async () =>
            {
                var result =
                    await service.GetAsync(
                        organizationId,
                        assessmentId,
                        evidenceRequestId,
                        cancellationToken);

                return result is null
                    ? Results.NotFound()
                    : Results.Ok(result);
            });
    }

    private static async Task<IResult>
        CreateAsync(
            Guid organizationId,
            Guid assessmentId,
            CreateArtifactEvidenceRequestRequest request,
            ArtyDbContext controlDb,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var context =
            await ResolveMutationContextAsync(
                organizationId,
                assessmentId,
                securityContext,
                cancellationToken);

        if (context.Failure is not null)
        {
            return context.Failure;
        }

        if (request.AssignedToUserId.HasValue)
        {
            if (
                !context.Current!.HasPermission(
                    ArtyPermissions.Work.Assign)
            )
            {
                return Results.Forbid();
            }

            var directory =
                new AssessmentParticipantDirectoryService(
                    controlDb,
                    securityContext);

            if (
                !await directory.IsResourceCandidateAsync(
                    organizationId,
                    assessmentId,
                    request.AssignedToUserId.Value,
                    cancellationToken)
            )
            {
                return Results.Forbid();
            }
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactEvidenceRequestTenantService(
                db);

        return await ExecuteAsync(
            async () =>
                Results.Ok(
                    await service.CreateAsync(
                        new CreateArtifactEvidenceRequestCommand(
                            organizationId,
                            assessmentId,
                            request.ArtifactDefinitionOwnerOrganizationId,
                            request.ArtifactDefinitionId,
                            request.ArtifactDefinitionVersionId,
                            request.RequirementNodeId,
                            request.ObjectiveNodeIds ??
                                Array.Empty<Guid>(),
                            request.Title,
                            request.EvidenceNeeded,
                            request.Description,
                            request.ExpectedFormat,
                            request.CollectionMethod,
                            request.AssignedToUserId,
                            request.Priority,
                            request.DueAtUtc,
                            request.Notes,
                            context.Actor!),
                        cancellationToken)));
    }

    private static async Task<IResult>
        AssignAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid evidenceRequestId,
            AssignArtifactEvidenceRequestRequest request,
            ArtyDbContext controlDb,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var context =
            await ResolveMutationContextAsync(
                organizationId,
                assessmentId,
                securityContext,
                cancellationToken);

        if (context.Failure is not null)
        {
            return context.Failure;
        }

        var directory =
            new AssessmentParticipantDirectoryService(
                controlDb,
                securityContext);

        if (
            !await directory.IsResourceCandidateAsync(
                organizationId,
                assessmentId,
                request.AssignedToUserId,
                cancellationToken)
        )
        {
            return Results.Forbid();
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactEvidenceRequestTenantService(
                db);

        return await ExecuteAsync(
            async () =>
                Results.Ok(
                    await service.AssignAsync(
                        new AssignArtifactEvidenceRequestCommand(
                            organizationId,
                            assessmentId,
                            evidenceRequestId,
                            request.AssignedToUserId,
                            request.ExpectedConcurrencyToken,
                            context.Actor!),
                        cancellationToken)));
    }

    private static Task<IResult>
        StartAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid evidenceRequestId,
            ArtifactEvidenceRequestTransitionRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken) =>
        TransitionAsync(
            organizationId,
            assessmentId,
            evidenceRequestId,
            ArtifactEvidenceRequestStatuses.InProgress,
            request,
            resolver,
            securityContext,
            cancellationToken);

    private static Task<IResult>
        SubmitAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid evidenceRequestId,
            ArtifactEvidenceRequestTransitionRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken) =>
        TransitionAsync(
            organizationId,
            assessmentId,
            evidenceRequestId,
            ArtifactEvidenceRequestStatuses.EvidenceSubmitted,
            request,
            resolver,
            securityContext,
            cancellationToken);

    private static Task<IResult>
        ReviewAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid evidenceRequestId,
            ArtifactEvidenceRequestTransitionRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken) =>
        TransitionAsync(
            organizationId,
            assessmentId,
            evidenceRequestId,
            ArtifactEvidenceRequestStatuses.UnderReview,
            request,
            resolver,
            securityContext,
            cancellationToken);

    private static Task<IResult>
        RequestUpdateAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid evidenceRequestId,
            ArtifactEvidenceRequestTransitionRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken) =>
        TransitionAsync(
            organizationId,
            assessmentId,
            evidenceRequestId,
            ArtifactEvidenceRequestStatuses.UpdateRequested,
            request,
            resolver,
            securityContext,
            cancellationToken);

    private static Task<IResult>
        AcceptAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid evidenceRequestId,
            ArtifactEvidenceRequestTransitionRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken) =>
        TransitionAsync(
            organizationId,
            assessmentId,
            evidenceRequestId,
            ArtifactEvidenceRequestStatuses.Accepted,
            request,
            resolver,
            securityContext,
            cancellationToken);

    private static Task<IResult>
        CancelAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid evidenceRequestId,
            ArtifactEvidenceRequestTransitionRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken) =>
        TransitionAsync(
            organizationId,
            assessmentId,
            evidenceRequestId,
            ArtifactEvidenceRequestStatuses.Cancelled,
            request,
            resolver,
            securityContext,
            cancellationToken);

    private static Task<IResult>
        MarkNotApplicableAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid evidenceRequestId,
            ArtifactEvidenceRequestTransitionRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken) =>
        TransitionAsync(
            organizationId,
            assessmentId,
            evidenceRequestId,
            ArtifactEvidenceRequestStatuses.NotApplicable,
            request,
            resolver,
            securityContext,
            cancellationToken);

    private static async Task<IResult>
        TransitionAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid evidenceRequestId,
            string canonicalStatus,
            ArtifactEvidenceRequestTransitionRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var context =
            await ResolveMutationContextAsync(
                organizationId,
                assessmentId,
                securityContext,
                cancellationToken);

        if (context.Failure is not null)
        {
            return context.Failure;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactEvidenceRequestTenantService(
                db);

        return await ExecuteAsync(
            async () =>
                Results.Ok(
                    await service.TransitionAsync(
                        new TransitionArtifactEvidenceRequestCommand(
                            organizationId,
                            assessmentId,
                            evidenceRequestId,
                            canonicalStatus,
                            request.Reason,
                            request.ExpectedConcurrencyToken,
                            context.Actor!),
                        cancellationToken)));
    }

    private static async Task<IResult>
        LinkArtifactAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid evidenceRequestId,
            Guid artifactId,
            LinkArtifactEvidenceRequestRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var context =
            await ResolveMutationContextAsync(
                organizationId,
                assessmentId,
                securityContext,
                cancellationToken);

        if (context.Failure is not null)
        {
            return context.Failure;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactEvidenceRequestTenantService(
                db);

        return await ExecuteAsync(
            async () =>
                Results.Ok(
                    await service.LinkArtifactAsync(
                        new LinkArtifactToEvidenceRequestCommand(
                            organizationId,
                            assessmentId,
                            evidenceRequestId,
                            artifactId,
                            request.ArtifactVersionId,
                            request.ExpectedConcurrencyToken,
                            context.Actor!),
                        cancellationToken)));
    }

    /*
     * Organization-library Evidence Request reads are broader than an
     * individual Assessment. They therefore require an Organization-wide
     * security context and must never widen an Assessment-scoped or
     * External Grant context.
     */
    private static async Task<
        SecurityContextResolution>
        ResolveOrganizationReadContextAsync(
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
                organizationId
        )
        {
            return new(
                null,
                Results.NotFound());
        }

        /*
         * Assessment-scoped contexts and External Grants are intentionally
         * narrower than the Organization Evidence Request library.
         */
        if (
            current.AssessmentId.HasValue ||
            current.AccessPath ==
                AccessPath.ExternalGrant
        )
        {
            return new(
                null,
                Results.Forbid());
        }

        return new(
            current,
            null);
    }
    private static async Task<
        SecurityContextResolution>
        ResolveReadContextAsync(
            Guid organizationId,
            Guid assessmentId,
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
                organizationId
        )
        {
            return new(
                null,
                Results.NotFound());
        }

        if (
            current.AssessmentId.HasValue &&
            current.AssessmentId.Value !=
                assessmentId
        )
        {
            return new(
                null,
                Results.NotFound());
        }

        /*
         * External grants are never allowed to widen into
         * Organization-library scope. Evidence Request reads
         * require an exact Assessment-scoped grant context.
         */
        if (
            current.AccessPath ==
                AccessPath.ExternalGrant &&
            (
                !current.AssessmentId.HasValue ||
                current.AssessmentId.Value !=
                    assessmentId ||
                !current.AccessGrantId.HasValue
            )
        )
        {
            return new(
                null,
                Results.NotFound());
        }

        return new(
            current,
            null);
    }

    private static async Task<
        MutationContextResolution>
        ResolveMutationContextAsync(
            Guid organizationId,
            Guid assessmentId,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var readContext =
            await ResolveReadContextAsync(
                organizationId,
                assessmentId,
                securityContext,
                cancellationToken);

        if (readContext.Failure is not null)
        {
            return new(
                null,
                null,
                readContext.Failure);
        }

        var current =
            readContext.Current!;

        /*
         * The current governance audit model requires an
         * attributed Actor Organization. External-grant
         * identities intentionally have no Actor Organization,
         * so they remain read-only at this boundary.
         */
        if (
            current.AccessPath ==
                AccessPath.ExternalGrant
        )
        {
            return new(
                current,
                null,
                Results.Forbid());
        }

        if (
            !current.ActorOrganizationId.HasValue
        )
        {
            return new(
                current,
                null,
                Results.Forbid());
        }

        if (
            !DefinitionSchemaActorContextFactory
                .TryCreate(
                    current,
                    organizationId,
                    out var actor)
        )
        {
            return new(
                current,
                null,
                Results.NotFound());
        }

        return new(
            current,
            actor,
            null);
    }

    private static IReadOnlyList<string>
        ParseCsv(
            string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Array.Empty<string>();
        }

        return value
            .Split(
                ',',
                StringSplitOptions.RemoveEmptyEntries |
                StringSplitOptions.TrimEntries)
            .Where(
                item =>
                    !string.IsNullOrWhiteSpace(
                        item))
            .Distinct(
                StringComparer.OrdinalIgnoreCase)
            .ToArray();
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
            ArtifactEvidenceRequestTenantException
                exception)
        {
            return Results.Json(
                new
                {
                    code =
                        exception.Code,

                    error =
                        exception.Message
                },
                statusCode:
                    exception.StatusCode);
        }
    }

    private sealed record SecurityContextResolution(
        ActiveSecurityContext? Current,
        IResult? Failure);

    private sealed record MutationContextResolution(
        ActiveSecurityContext? Current,
        DefinitionActorContext? Actor,
        IResult? Failure);
}

public sealed record CreateArtifactEvidenceRequestRequest(
    Guid? ArtifactDefinitionOwnerOrganizationId,
    Guid? ArtifactDefinitionId,
    Guid? ArtifactDefinitionVersionId,
    Guid? RequirementNodeId,
    IReadOnlyList<Guid>? ObjectiveNodeIds,
    string Title,
    string EvidenceNeeded,
    string? Description,
    string? ExpectedFormat,
    string? CollectionMethod,
    Guid? AssignedToUserId,
    string? Priority,
    DateTime? DueAtUtc,
    string? Notes);

public sealed record AssignArtifactEvidenceRequestRequest(
    Guid AssignedToUserId,
    Guid ExpectedConcurrencyToken);

public sealed record ArtifactEvidenceRequestTransitionRequest(
    Guid ExpectedConcurrencyToken,
    string? Reason);

public sealed record LinkArtifactEvidenceRequestRequest(
    Guid? ArtifactVersionId,
    Guid ExpectedConcurrencyToken);