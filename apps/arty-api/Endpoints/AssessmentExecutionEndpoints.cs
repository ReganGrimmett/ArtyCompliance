using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Execution;
using Arty.Api.Services;
using Arty.Application.AssessmentExecution;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class AssessmentExecutionEndpoints
{
    public static void
        MapAssessmentExecutionEndpoints(
            this WebApplication app)
    {
        var group =
            app.MapGroup(
                    "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/execution")
                .EnforceTargetOrganizationBoundary();
        AssessmentExecutionObjectiveConnectedEndpoints.Map(
            group);

        AssessmentExecutionObjectiveOperationalEndpoints.Map(
            group);

        group.MapGet(
                "",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    TenantDbContextResolver resolver,
                    AssessmentExecutionTenantService service,
                    CancellationToken cancellationToken) =>
                    await ExecuteAsync(
                        async () =>
                        {
                            await using var db =
                                await resolver.CreateAsync(
                                    organizationId,
                                    cancellationToken);

                            return Results.Ok(
                                await service.GetWorkspaceAsync(
                                    db,
                                    organizationId,
                                    assessmentId,
                                    cancellationToken));
                        }))
            .RequirePermission(
                ArtyPermissions
                    .AssessmentExecution.View);

        group.MapGet(
                "/nodes/{assessmentNodeId:guid}/provider-internal-notes",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    Guid assessmentNodeId,
                    TenantDbContextResolver resolver,
                    ICurrentSecurityContext securityContext,
                    AssessmentExecutionTenantService service,
                    CancellationToken cancellationToken) =>
                    await ExecuteAsync(
                        async () =>
                        {
                            var providerOrganizationId =
                                await ResolveProviderActorAsync(
                                    securityContext,
                                    organizationId,
                                    assessmentId,
                                    cancellationToken);

                            await using var targetDb =
                                await resolver.CreateAsync(
                                    organizationId,
                                    cancellationToken);

                            await using var providerDb =
                                await resolver.CreateAsync(
                                    providerOrganizationId,
                                    cancellationToken);

                            return Results.Ok(
                                await service.GetObjectiveProviderInternalNotesAsync(
                                    targetDb,
                                    providerDb,
                                    organizationId,
                                    providerOrganizationId,
                                    assessmentId,
                                    assessmentNodeId,
                                    cancellationToken));
                        }))
            .RequirePermission(
                ArtyPermissions
                    .AssessmentExecution.Edit);

        group.MapPut(
                "/nodes/{assessmentNodeId:guid}/provider-internal-notes",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    Guid assessmentNodeId,
                    UpdateAssessmentObjectiveProviderInternalNotesRequest request,
                    TenantDbContextResolver resolver,
                    ICurrentSecurityContext securityContext,
                    AssessmentExecutionTenantService service,
                    CancellationToken cancellationToken) =>
                    await ExecuteAsync(
                        async () =>
                        {
                            var providerOrganizationId =
                                await ResolveProviderActorAsync(
                                    securityContext,
                                    organizationId,
                                    assessmentId,
                                    cancellationToken);

                            await using var targetDb =
                                await resolver.CreateAsync(
                                    organizationId,
                                    cancellationToken);

                            await using var providerDb =
                                await resolver.CreateAsync(
                                    providerOrganizationId,
                                    cancellationToken);

                            return Results.Ok(
                                await service.UpdateObjectiveProviderInternalNotesAsync(
                                    targetDb,
                                    providerDb,
                                    organizationId,
                                    providerOrganizationId,
                                    assessmentId,
                                    assessmentNodeId,
                                    request,
                                    cancellationToken));
                        }))
            .RequirePermission(
                ArtyPermissions
                    .AssessmentExecution.Edit);

        group.MapGet(
                "/nodes/{assessmentNodeId:guid}/provider-internal-notes/history",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    Guid assessmentNodeId,
                    TenantDbContextResolver resolver,
                    ICurrentSecurityContext securityContext,
                    AssessmentExecutionTenantService service,
                    CancellationToken cancellationToken) =>
                    await ExecuteAsync(
                        async () =>
                        {
                            var providerOrganizationId =
                                await ResolveProviderActorAsync(
                                    securityContext,
                                    organizationId,
                                    assessmentId,
                                    cancellationToken);

                            await using var targetDb =
                                await resolver.CreateAsync(
                                    organizationId,
                                    cancellationToken);

                            await using var providerDb =
                                await resolver.CreateAsync(
                                    providerOrganizationId,
                                    cancellationToken);

                            return Results.Ok(
                                await service.GetObjectiveProviderInternalNoteHistoryAsync(
                                    targetDb,
                                    providerDb,
                                    organizationId,
                                    providerOrganizationId,
                                    assessmentId,
                                    assessmentNodeId,
                                    cancellationToken));
                        }))
            .RequirePermission(
                ArtyPermissions
                    .AssessmentExecution.Edit);

        group.MapPut(
                "/nodes/{assessmentNodeId:guid}/special-scoring-state",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    Guid assessmentNodeId,
                    UpdateAssessmentExecutionSpecialScoringStateRequest
                        request,
                    TenantDbContextResolver resolver,
                    AssessmentExecutionTenantService
                        service,
                    CancellationToken
                        cancellationToken) =>
                    await ExecuteAsync(
                        async () =>
                        {
                            await using var db =
                                await resolver
                                    .CreateAsync(
                                        organizationId,
                                        cancellationToken);

                            return Results.Ok(
                                await service
                                    .UpdateSpecialScoringStateAsync(
                                        db,
                                        organizationId,
                                        assessmentId,
                                        assessmentNodeId,
                                        request,
                                        cancellationToken));
                        }))
            .RequirePermission(
                ArtyPermissions
                    .AssessmentExecution.Determine);

    }

    private static async Task<Guid>
        ResolveProviderActorAsync(
            ICurrentSecurityContext securityContext,
            Guid targetOrganizationId,
            Guid assessmentId,
            CancellationToken cancellationToken)
    {
        var current =
            await securityContext.GetCurrentAsync(
                cancellationToken)
            ?? throw new
                AssessmentExecutionTenantException(
                    StatusCodes.Status401Unauthorized,
                    "An active security context is required.");

        if (
            current.TargetOrganizationId !=
                targetOrganizationId ||
            (
                current.AssessmentId.HasValue &&
                current.AssessmentId.Value !=
                    assessmentId
            ) ||
            !AssessmentObjectiveWorkspaceRules
                .CanAccessProviderInternalNotes(
                    current.AccessPath,
                    current.ActorOrganizationId,
                    targetOrganizationId))
        {
            throw new
                AssessmentExecutionTenantException(
                    StatusCodes.Status403Forbidden,
                    "Provider Internal Notes require the active Provider-delegated Assessment context.");
        }

        return current.ActorOrganizationId!.Value;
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
            AssessmentExecutionTenantException exception)
        {
            return Results.Problem(
                detail:
                    exception.Message,
                statusCode:
                    exception.StatusCode);
        }
    }
}
