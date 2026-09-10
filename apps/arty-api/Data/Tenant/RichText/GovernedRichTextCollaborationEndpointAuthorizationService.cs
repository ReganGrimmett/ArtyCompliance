using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Execution;
using Arty.Application.RichText;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.AspNetCore.Http;

namespace Arty.Api.Data.Tenant.RichText;

/// <summary>
/// Establishes the HTTP-facing security boundary before a governed
/// rich-text collaboration operation is allowed to enter the tenant
/// collaboration service.
///
/// Resource type is never supplied by the caller. The endpoint selects
/// one canonical resource type and this service validates the exact
/// resource and field identity again before authorization.
/// </summary>
public sealed class
    GovernedRichTextCollaborationEndpointAuthorizationService
{
    private readonly ICurrentSecurityContext
        _securityContext;

    private readonly AssessmentExecutionTenantService
        _assessmentExecutionService;

    public
        GovernedRichTextCollaborationEndpointAuthorizationService(
            ICurrentSecurityContext securityContext,
            AssessmentExecutionTenantService
                assessmentExecutionService)
    {
        _securityContext =
            securityContext ??
            throw new ArgumentNullException(
                nameof(securityContext));

        _assessmentExecutionService =
            assessmentExecutionService ??
            throw new ArgumentNullException(
                nameof(assessmentExecutionService));
    }

    public async Task<DefinitionActorContext>
        AuthorizeOrganizationArtifactAsync(
            Guid organizationId,
            Guid artifactId,
            string fieldKey,
            bool requireWrite,
            CancellationToken cancellationToken =
                default)
    {
        ValidateScope(
            organizationId,
            GovernedRichTextCollaborationResourceTypes
                .ArtifactNarrative,
            artifactId,
            assessmentId:
                null,
            fieldKey);

        var current =
            await RequireCurrentAsync(
                organizationId,
                assessmentId:
                    null,
                allowAssessmentScopedContext:
                    false,
                allowExternalGrant:
                    false,
                cancellationToken);

        RequirePermission(
            current,
            ArtyPermissions
                .Artifact
                .View);

        if (requireWrite)
        {
            RequirePermission(
                current,
                ArtyPermissions
                    .Artifact
                    .Upload);
        }

        return RequireActor(
            current,
            organizationId);
    }

    public async Task<DefinitionActorContext>
        PrepareAssessmentObjectiveAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid assessmentNodeId,
            string fieldKey,
            CancellationToken cancellationToken =
                default)
    {
        ValidateScope(
            organizationId,
            GovernedRichTextCollaborationResourceTypes
                .AssessmentObjectiveNarrative,
            assessmentNodeId,
            assessmentId,
            fieldKey);

        var current =
            await RequireCurrentAsync(
                organizationId,
                assessmentId,
                allowAssessmentScopedContext:
                    true,
                allowExternalGrant:
                    true,
                cancellationToken);

        /*
         * The endpoint itself also carries the View policy. Keep this
         * check here as defense in depth so a future route refactor
         * cannot open tenant resolution to an unauthorized principal.
         *
         * Exact write authority remains field-aware and is delegated
         * to AssessmentExecutionTenantService below.
         */
        RequirePermission(
            current,
            ArtyPermissions
                .AssessmentObjective
                .View);

        return RequireActor(
            current,
            organizationId);
    }

    public async Task
        AuthorizeAssessmentObjectiveResourceAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            Guid assessmentNodeId,
            string fieldKey,
            bool requireWrite,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        ValidateScope(
            organizationId,
            GovernedRichTextCollaborationResourceTypes
                .AssessmentObjectiveNarrative,
            assessmentNodeId,
            assessmentId,
            fieldKey);

        /*
         * This is the canonical Objective authorization boundary.
         * It enforces:
         *
         *   exact Assessment context
         *   exact assessable Objective
         *   field-specific permissions
         *   preparation lifecycle restrictions
         *   formal C3PAO access restrictions
         *
         * Do not replace this with a generic collaboration permission.
         */
        await _assessmentExecutionService
            .AuthorizeObjectiveRichTextCollaborationAsync(
                db,
                organizationId,
                assessmentId,
                assessmentNodeId,
                fieldKey,
                requireWrite,
                cancellationToken);
    }

    private async Task<ActiveSecurityContext>
        RequireCurrentAsync(
            Guid organizationId,
            Guid? assessmentId,
            bool allowAssessmentScopedContext,
            bool allowExternalGrant,
            CancellationToken cancellationToken)
    {
        var current =
            await _securityContext
                .GetCurrentAsync(
                    cancellationToken);

        if (current is null)
        {
            throw Failure(
                StatusCodes
                    .Status401Unauthorized,
                "rich_text.comments.authentication_required",
                "An active security context is required for governed rich-text collaboration.");
        }

        /*
         * Fail closed without disclosing whether a resource exists in
         * another tenant.
         */
        if (
            current.TargetOrganizationId !=
                organizationId)
        {
            throw Failure(
                StatusCodes
                    .Status404NotFound,
                "rich_text.comments.target_not_found",
                "The governed collaboration resource was not found in the active Target Organization.");
        }

        if (
            !allowAssessmentScopedContext &&
            current.AssessmentId.HasValue)
        {
            throw Failure(
                StatusCodes
                    .Status403Forbidden,
                "rich_text.comments.organization_scope_required",
                "Organization Artifact collaboration requires an Organization-level security context.");
        }

        if (
            assessmentId.HasValue &&
            current.AssessmentId.HasValue &&
            current.AssessmentId.Value !=
                assessmentId.Value)
        {
            throw Failure(
                StatusCodes
                    .Status404NotFound,
                "rich_text.comments.assessment_not_found",
                "The governed collaboration resource was not found in the active Assessment context.");
        }

        if (
            !allowExternalGrant &&
            current.AccessPath ==
                AccessPath.ExternalGrant)
        {
            throw Failure(
                StatusCodes
                    .Status403Forbidden,
                "rich_text.comments.external_grant_forbidden",
                "The active external grant cannot access Organization Artifact collaboration.");
        }

        return current;
    }

    private static DefinitionActorContext
        RequireActor(
            ActiveSecurityContext current,
            Guid organizationId)
    {
        if (
            !DefinitionSchemaActorContextFactory
                .TryCreate(
                    current,
                    organizationId,
                    out var actor))
        {
            throw Failure(
                StatusCodes
                    .Status403Forbidden,
                "rich_text.comments.actor_invalid",
                "Governed rich-text collaboration requires a fully attributed actor security context.");
        }

        return actor;
    }

    private static void RequirePermission(
        ActiveSecurityContext current,
        string permission)
    {
        if (
            !current.HasPermission(
                permission))
        {
            throw Failure(
                StatusCodes
                    .Status403Forbidden,
                "rich_text.comments.permission_denied",
                "The active security context does not have permission to access this governed collaboration scope.");
        }
    }

    private static void ValidateScope(
        Guid organizationId,
        string resourceType,
        Guid resourceId,
        Guid? assessmentId,
        string fieldKey)
    {
        try
        {
            _ =
                GovernedRichTextCollaborationRules
                    .ValidateIdentity(
                        organizationId,
                        resourceType,
                        resourceId,
                        assessmentId,
                        fieldKey);
        }
        catch (
            ArgumentException exception)
        {
            throw Failure(
                StatusCodes
                    .Status400BadRequest,
                "rich_text.comments.scope_invalid",
                exception.Message,
                exception);
        }
    }

    private static
        GovernedRichTextCollaborationTenantException
        Failure(
            int statusCode,
            string code,
            string message,
            Exception? innerException =
                null)
    {
        return new(
            statusCode,
            code,
            message,
            innerException);
    }
}