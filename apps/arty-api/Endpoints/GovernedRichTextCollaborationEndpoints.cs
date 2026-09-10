using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Execution;
using Arty.Api.Data.Tenant.RichText;
using Arty.Api.Services;
using Arty.Application.RichText;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

/// <summary>
/// Resource-aware HTTP boundary for governed rich-text comment
/// collaboration.
///
/// There is intentionally no generic route that accepts ResourceType.
/// Each route pins the collaboration service to one canonical resource
/// type and exact route identity.
/// </summary>
public static class
    GovernedRichTextCollaborationEndpoints
{
    public static void
        MapGovernedRichTextCollaborationEndpoints(
            this WebApplication app)
    {
        MapOrganizationArtifactEndpoints(
            app);

        MapAssessmentObjectiveEndpoints(
            app);
    }

    private static void
        MapOrganizationArtifactEndpoints(
            WebApplication app)
    {
        var group =
            app.MapGroup(
                    "/api/organizations/{organizationId:guid}/artifacts/library/{artifactId:guid}/rich-text-comments/{fieldKey}")
                .EnforceTargetOrganizationBoundary();

        group.MapGet(
                "/threads",
                ListArtifactThreadsAsync)
            .RequirePermission(
                ArtyPermissions
                    .Artifact
                    .View);

        group.MapGet(
                "/threads/{threadId:guid}",
                GetArtifactThreadAsync)
            .RequirePermission(
                ArtyPermissions
                    .Artifact
                    .View);

        group.MapPost(
                "/threads",
                CreateArtifactThreadAsync)
            .RequirePermission(
                ArtyPermissions
                    .Artifact
                    .View)
            .RequirePermission(
                ArtyPermissions
                    .Artifact
                    .Upload);

        group.MapPost(
                "/threads/{threadId:guid}/replies",
                AddArtifactReplyAsync)
            .RequirePermission(
                ArtyPermissions
                    .Artifact
                    .View)
            .RequirePermission(
                ArtyPermissions
                    .Artifact
                    .Upload);

        group.MapPost(
                "/threads/{threadId:guid}/resolve",
                ResolveArtifactThreadAsync)
            .RequirePermission(
                ArtyPermissions
                    .Artifact
                    .View)
            .RequirePermission(
                ArtyPermissions
                    .Artifact
                    .Upload);

        group.MapPost(
                "/threads/{threadId:guid}/reopen",
                ReopenArtifactThreadAsync)
            .RequirePermission(
                ArtyPermissions
                    .Artifact
                    .View)
            .RequirePermission(
                ArtyPermissions
                    .Artifact
                    .Upload);
    }

    private static void
        MapAssessmentObjectiveEndpoints(
            WebApplication app)
    {
        var group =
            app.MapGroup(
                    "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/execution/nodes/{assessmentNodeId:guid}/objective/rich-text-comments/{fieldKey}")
                .EnforceTargetOrganizationBoundary();

        /*
         * Field-specific write permission cannot be expressed as one
         * static route policy because FieldKey is part of the canonical
         * resource identity. Every Objective request therefore requires
         * Objective View here and delegates exact field authorization to
         * AssessmentExecutionTenantService before collaboration access.
         */
        group.MapGet(
                "/threads",
                ListObjectiveThreadsAsync)
            .RequirePermission(
                ArtyPermissions
                    .AssessmentObjective
                    .View);

        group.MapGet(
                "/threads/{threadId:guid}",
                GetObjectiveThreadAsync)
            .RequirePermission(
                ArtyPermissions
                    .AssessmentObjective
                    .View);

        group.MapPost(
                "/threads",
                CreateObjectiveThreadAsync)
            .RequirePermission(
                ArtyPermissions
                    .AssessmentObjective
                    .View);

        group.MapPost(
                "/threads/{threadId:guid}/replies",
                AddObjectiveReplyAsync)
            .RequirePermission(
                ArtyPermissions
                    .AssessmentObjective
                    .View);

        group.MapPost(
                "/threads/{threadId:guid}/resolve",
                ResolveObjectiveThreadAsync)
            .RequirePermission(
                ArtyPermissions
                    .AssessmentObjective
                    .View);

        group.MapPost(
                "/threads/{threadId:guid}/reopen",
                ReopenObjectiveThreadAsync)
            .RequirePermission(
                ArtyPermissions
                    .AssessmentObjective
                    .View);
    }

    private static Task<IResult>
        ListArtifactThreadsAsync(
            Guid organizationId,
            Guid artifactId,
            string fieldKey,
            TenantDbContextResolver resolver,
            GovernedRichTextCollaborationEndpointAuthorizationService
                authorization,
            CancellationToken cancellationToken)
    {
        return ExecuteArtifactAsync(
            organizationId,
            artifactId,
            fieldKey,
            requireWrite:
                false,
            resolver,
            authorization,
            async (
                service,
                _,
                token) =>
                Results.Ok(
                    await service.ListAsync(
                        organizationId,
                        GovernedRichTextCollaborationResourceTypes
                            .ArtifactNarrative,
                        artifactId,
                        assessmentId:
                            null,
                        fieldKey,
                        token)),
            cancellationToken);
    }

    private static Task<IResult>
        GetArtifactThreadAsync(
            Guid organizationId,
            Guid artifactId,
            string fieldKey,
            Guid threadId,
            TenantDbContextResolver resolver,
            GovernedRichTextCollaborationEndpointAuthorizationService
                authorization,
            CancellationToken cancellationToken)
    {
        return ExecuteArtifactAsync(
            organizationId,
            artifactId,
            fieldKey,
            requireWrite:
                false,
            resolver,
            authorization,
            async (
                service,
                _,
                token) =>
                Results.Ok(
                    await service.GetAsync(
                        organizationId,
                        GovernedRichTextCollaborationResourceTypes
                            .ArtifactNarrative,
                        artifactId,
                        assessmentId:
                            null,
                        fieldKey,
                        threadId,
                        token)),
            cancellationToken);
    }

    private static Task<IResult>
        CreateArtifactThreadAsync(
            Guid organizationId,
            Guid artifactId,
            string fieldKey,
            CreateGovernedRichTextCommentThreadRequest
                request,
            TenantDbContextResolver resolver,
            GovernedRichTextCollaborationEndpointAuthorizationService
                authorization,
            CancellationToken cancellationToken)
    {
        return ExecuteArtifactAsync(
            organizationId,
            artifactId,
            fieldKey,
            requireWrite:
                true,
            resolver,
            authorization,
            async (
                service,
                actor,
                token) =>
            {
                var result =
                    await service
                        .CreateThreadAsync(
                            new
                                CreateGovernedRichTextCommentThreadCommand(
                                    request.ThreadId,
                                    request.InitialCommentId,
                                    organizationId,
                                    GovernedRichTextCollaborationResourceTypes
                                        .ArtifactNarrative,
                                    artifactId,
                                    AssessmentId:
                                        null,
                                    fieldKey,
                                    request.AnchorTextSnapshot,
                                    request.InitialCommentBody,
                                    actor),
                            token);

                return Results.Created(
                    $"/api/organizations/{organizationId}/artifacts/library/{artifactId}/rich-text-comments/{fieldKey}/threads/{result.ThreadId}",
                    result);
            },
            cancellationToken);
    }

    private static Task<IResult>
        AddArtifactReplyAsync(
            Guid organizationId,
            Guid artifactId,
            string fieldKey,
            Guid threadId,
            AddGovernedRichTextCommentReplyRequest
                request,
            TenantDbContextResolver resolver,
            GovernedRichTextCollaborationEndpointAuthorizationService
                authorization,
            CancellationToken cancellationToken)
    {
        return ExecuteArtifactAsync(
            organizationId,
            artifactId,
            fieldKey,
            requireWrite:
                true,
            resolver,
            authorization,
            async (
                service,
                actor,
                token) =>
                Results.Ok(
                    await service.AddReplyAsync(
                        new
                            AddGovernedRichTextCommentReplyCommand(
                                request.CommentId,
                                organizationId,
                                GovernedRichTextCollaborationResourceTypes
                                    .ArtifactNarrative,
                                artifactId,
                                AssessmentId:
                                    null,
                                fieldKey,
                                threadId,
                                request.ExpectedConcurrencyToken,
                                request.Body,
                                actor),
                        token)),
            cancellationToken);
    }

    private static Task<IResult>
        ResolveArtifactThreadAsync(
            Guid organizationId,
            Guid artifactId,
            string fieldKey,
            Guid threadId,
            GovernedRichTextCommentThreadConcurrencyRequest
                request,
            TenantDbContextResolver resolver,
            GovernedRichTextCollaborationEndpointAuthorizationService
                authorization,
            CancellationToken cancellationToken)
    {
        return ExecuteArtifactAsync(
            organizationId,
            artifactId,
            fieldKey,
            requireWrite:
                true,
            resolver,
            authorization,
            async (
                service,
                actor,
                token) =>
                Results.Ok(
                    await service.ResolveAsync(
                        new
                            ChangeGovernedRichTextCommentThreadStatusCommand(
                                organizationId,
                                GovernedRichTextCollaborationResourceTypes
                                    .ArtifactNarrative,
                                artifactId,
                                AssessmentId:
                                    null,
                                fieldKey,
                                threadId,
                                request.ExpectedConcurrencyToken,
                                actor),
                        token)),
            cancellationToken);
    }

    private static Task<IResult>
        ReopenArtifactThreadAsync(
            Guid organizationId,
            Guid artifactId,
            string fieldKey,
            Guid threadId,
            GovernedRichTextCommentThreadConcurrencyRequest
                request,
            TenantDbContextResolver resolver,
            GovernedRichTextCollaborationEndpointAuthorizationService
                authorization,
            CancellationToken cancellationToken)
    {
        return ExecuteArtifactAsync(
            organizationId,
            artifactId,
            fieldKey,
            requireWrite:
                true,
            resolver,
            authorization,
            async (
                service,
                actor,
                token) =>
                Results.Ok(
                    await service.ReopenAsync(
                        new
                            ChangeGovernedRichTextCommentThreadStatusCommand(
                                organizationId,
                                GovernedRichTextCollaborationResourceTypes
                                    .ArtifactNarrative,
                                artifactId,
                                AssessmentId:
                                    null,
                                fieldKey,
                                threadId,
                                request.ExpectedConcurrencyToken,
                                actor),
                        token)),
            cancellationToken);
    }

    private static Task<IResult>
        ListObjectiveThreadsAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid assessmentNodeId,
            string fieldKey,
            TenantDbContextResolver resolver,
            GovernedRichTextCollaborationEndpointAuthorizationService
                authorization,
            CancellationToken cancellationToken)
    {
        return ExecuteAssessmentObjectiveAsync(
            organizationId,
            assessmentId,
            assessmentNodeId,
            fieldKey,
            requireWrite:
                false,
            resolver,
            authorization,
            async (
                service,
                _,
                token) =>
                Results.Ok(
                    await service.ListAsync(
                        organizationId,
                        GovernedRichTextCollaborationResourceTypes
                            .AssessmentObjectiveNarrative,
                        assessmentNodeId,
                        assessmentId,
                        fieldKey,
                        token)),
            cancellationToken);
    }

    private static Task<IResult>
        GetObjectiveThreadAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid assessmentNodeId,
            string fieldKey,
            Guid threadId,
            TenantDbContextResolver resolver,
            GovernedRichTextCollaborationEndpointAuthorizationService
                authorization,
            CancellationToken cancellationToken)
    {
        return ExecuteAssessmentObjectiveAsync(
            organizationId,
            assessmentId,
            assessmentNodeId,
            fieldKey,
            requireWrite:
                false,
            resolver,
            authorization,
            async (
                service,
                _,
                token) =>
                Results.Ok(
                    await service.GetAsync(
                        organizationId,
                        GovernedRichTextCollaborationResourceTypes
                            .AssessmentObjectiveNarrative,
                        assessmentNodeId,
                        assessmentId,
                        fieldKey,
                        threadId,
                        token)),
            cancellationToken);
    }

    private static Task<IResult>
        CreateObjectiveThreadAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid assessmentNodeId,
            string fieldKey,
            CreateGovernedRichTextCommentThreadRequest
                request,
            TenantDbContextResolver resolver,
            GovernedRichTextCollaborationEndpointAuthorizationService
                authorization,
            CancellationToken cancellationToken)
    {
        return ExecuteAssessmentObjectiveAsync(
            organizationId,
            assessmentId,
            assessmentNodeId,
            fieldKey,
            requireWrite:
                true,
            resolver,
            authorization,
            async (
                service,
                actor,
                token) =>
            {
                var result =
                    await service
                        .CreateThreadAsync(
                            new
                                CreateGovernedRichTextCommentThreadCommand(
                                    request.ThreadId,
                                    request.InitialCommentId,
                                    organizationId,
                                    GovernedRichTextCollaborationResourceTypes
                                        .AssessmentObjectiveNarrative,
                                    assessmentNodeId,
                                    assessmentId,
                                    fieldKey,
                                    request.AnchorTextSnapshot,
                                    request.InitialCommentBody,
                                    actor),
                            token);

                return Results.Created(
                    $"/api/organizations/{organizationId}/assessments/{assessmentId}/execution/nodes/{assessmentNodeId}/objective/rich-text-comments/{fieldKey}/threads/{result.ThreadId}",
                    result);
            },
            cancellationToken);
    }

    private static Task<IResult>
        AddObjectiveReplyAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid assessmentNodeId,
            string fieldKey,
            Guid threadId,
            AddGovernedRichTextCommentReplyRequest
                request,
            TenantDbContextResolver resolver,
            GovernedRichTextCollaborationEndpointAuthorizationService
                authorization,
            CancellationToken cancellationToken)
    {
        return ExecuteAssessmentObjectiveAsync(
            organizationId,
            assessmentId,
            assessmentNodeId,
            fieldKey,
            requireWrite:
                true,
            resolver,
            authorization,
            async (
                service,
                actor,
                token) =>
                Results.Ok(
                    await service.AddReplyAsync(
                        new
                            AddGovernedRichTextCommentReplyCommand(
                                request.CommentId,
                                organizationId,
                                GovernedRichTextCollaborationResourceTypes
                                    .AssessmentObjectiveNarrative,
                                assessmentNodeId,
                                assessmentId,
                                fieldKey,
                                threadId,
                                request.ExpectedConcurrencyToken,
                                request.Body,
                                actor),
                        token)),
            cancellationToken);
    }

    private static Task<IResult>
        ResolveObjectiveThreadAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid assessmentNodeId,
            string fieldKey,
            Guid threadId,
            GovernedRichTextCommentThreadConcurrencyRequest
                request,
            TenantDbContextResolver resolver,
            GovernedRichTextCollaborationEndpointAuthorizationService
                authorization,
            CancellationToken cancellationToken)
    {
        return ExecuteAssessmentObjectiveAsync(
            organizationId,
            assessmentId,
            assessmentNodeId,
            fieldKey,
            requireWrite:
                true,
            resolver,
            authorization,
            async (
                service,
                actor,
                token) =>
                Results.Ok(
                    await service.ResolveAsync(
                        new
                            ChangeGovernedRichTextCommentThreadStatusCommand(
                                organizationId,
                                GovernedRichTextCollaborationResourceTypes
                                    .AssessmentObjectiveNarrative,
                                assessmentNodeId,
                                assessmentId,
                                fieldKey,
                                threadId,
                                request.ExpectedConcurrencyToken,
                                actor),
                        token)),
            cancellationToken);
    }

    private static Task<IResult>
        ReopenObjectiveThreadAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid assessmentNodeId,
            string fieldKey,
            Guid threadId,
            GovernedRichTextCommentThreadConcurrencyRequest
                request,
            TenantDbContextResolver resolver,
            GovernedRichTextCollaborationEndpointAuthorizationService
                authorization,
            CancellationToken cancellationToken)
    {
        return ExecuteAssessmentObjectiveAsync(
            organizationId,
            assessmentId,
            assessmentNodeId,
            fieldKey,
            requireWrite:
                true,
            resolver,
            authorization,
            async (
                service,
                actor,
                token) =>
                Results.Ok(
                    await service.ReopenAsync(
                        new
                            ChangeGovernedRichTextCommentThreadStatusCommand(
                                organizationId,
                                GovernedRichTextCollaborationResourceTypes
                                    .AssessmentObjectiveNarrative,
                                assessmentNodeId,
                                assessmentId,
                                fieldKey,
                                threadId,
                                request.ExpectedConcurrencyToken,
                                actor),
                        token)),
            cancellationToken);
    }

    private static async Task<IResult>
        ExecuteArtifactAsync(
            Guid organizationId,
            Guid artifactId,
            string fieldKey,
            bool requireWrite,
            TenantDbContextResolver resolver,
            GovernedRichTextCollaborationEndpointAuthorizationService
                authorization,
            Func<
                GovernedRichTextCollaborationTenantService,
                DefinitionActorContext,
                CancellationToken,
                Task<IResult>>
                operation,
            CancellationToken cancellationToken)
    {
        return await TranslateAsync(
            async () =>
            {
                /*
                 * Authenticate and bind actor/target context before the
                 * route identifier can select a tenant database.
                 */
                var actor =
                    await authorization
                        .AuthorizeOrganizationArtifactAsync(
                            organizationId,
                            artifactId,
                            fieldKey,
                            requireWrite,
                            cancellationToken);

                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                /*
                 * Canonical artifact existence, ownership,
                 * archived/deleted writability, exact field scope,
                 * thread scope, idempotency, concurrency, and audit
                 * persistence remain inside this tenant service.
                 */
                var service =
                    new GovernedRichTextCollaborationTenantService(
                        db);

                return await operation(
                    service,
                    actor,
                    cancellationToken);
            });
    }

    private static async Task<IResult>
        ExecuteAssessmentObjectiveAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid assessmentNodeId,
            string fieldKey,
            bool requireWrite,
            TenantDbContextResolver resolver,
            GovernedRichTextCollaborationEndpointAuthorizationService
                authorization,
            Func<
                GovernedRichTextCollaborationTenantService,
                DefinitionActorContext,
                CancellationToken,
                Task<IResult>>
                operation,
            CancellationToken cancellationToken)
    {
        return await TranslateAsync(
            async () =>
            {
                /*
                 * First bind the route to the active target/assessment
                 * context before tenant resolution.
                 */
                var actor =
                    await authorization
                        .PrepareAssessmentObjectiveAsync(
                            organizationId,
                            assessmentId,
                            assessmentNodeId,
                            fieldKey,
                            cancellationToken);

                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                /*
                 * Then enforce the canonical Objective authorization
                 * boundary against the selected target tenant before
                 * any collaboration row is read or mutated.
                 */
                await authorization
                    .AuthorizeAssessmentObjectiveResourceAsync(
                        db,
                        organizationId,
                        assessmentId,
                        assessmentNodeId,
                        fieldKey,
                        requireWrite,
                        cancellationToken);

                var service =
                    new GovernedRichTextCollaborationTenantService(
                        db);

                return await operation(
                    service,
                    actor,
                    cancellationToken);
            });
    }

    private static async Task<IResult>
        TranslateAsync(
            Func<Task<IResult>> operation)
    {
        try
        {
            return await operation();
        }
        catch (
            GovernedRichTextCollaborationTenantException
                exception)
        {
            return Results.Problem(
                title:
                    exception.Code,
                detail:
                    exception.Message,
                statusCode:
                    exception.StatusCode);
        }
        catch (
            AssessmentExecutionTenantException
                exception)
        {
            return Results.Problem(
                title:
                    "rich_text.comments.objective_authorization_failed",
                detail:
                    exception.Message,
                statusCode:
                    exception.StatusCode);
        }
        catch (
            ArgumentException exception)
        {
            return Results.Problem(
                title:
                    "rich_text.comments.validation_failed",
                detail:
                    exception.Message,
                statusCode:
                    StatusCodes
                        .Status400BadRequest);
        }
        catch (
            UnauthorizedAccessException
                exception)
        {
            return Results.Problem(
                title:
                    "rich_text.comments.access_denied",
                detail:
                    exception.Message,
                statusCode:
                    StatusCodes
                        .Status403Forbidden);
        }
    }
}

public sealed record
    CreateGovernedRichTextCommentThreadRequest(
        Guid ThreadId,
        Guid InitialCommentId,
        string AnchorTextSnapshot,
        string InitialCommentBody);

public sealed record
    AddGovernedRichTextCommentReplyRequest(
        Guid CommentId,
        Guid ExpectedConcurrencyToken,
        string Body);

public sealed record
    GovernedRichTextCommentThreadConcurrencyRequest(
        Guid ExpectedConcurrencyToken);