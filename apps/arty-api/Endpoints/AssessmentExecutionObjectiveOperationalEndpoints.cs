using Arty.Api.Data.Tenant.RichText;
using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Execution;
using Arty.Api.Services;
using Arty.Application.Security;
using Microsoft.AspNetCore.Routing;

namespace Arty.Api.Endpoints;

public static class
    AssessmentExecutionObjectiveOperationalEndpoints
{
    public static void Map(
        RouteGroupBuilder group)
    {
        group.MapGet(
                "/nodes/{assessmentNodeId:guid}/objective",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    Guid assessmentNodeId,
                    TenantDbContextResolver resolver,
                    AssessmentExecutionTenantService
                        service,
                    CancellationToken cancellationToken) =>
                    await ExecuteAsync(
                        async () =>
                        {
                            await using var db =
                                await resolver.CreateAsync(
                                    organizationId,
                                    cancellationToken);

                            return Results.Ok(
                                await service
                                    .GetObjectiveOperationalWorkspaceAsync(
                                        db,
                                        organizationId,
                                        assessmentId,
                                        assessmentNodeId,
                                        cancellationToken));
                        }))
            .RequirePermission(
                ArtyPermissions
                    .AssessmentObjective
                    .View);

        group.MapPut(
                "/nodes/{assessmentNodeId:guid}/objective/preparation-statuses",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    Guid assessmentNodeId,
                    UpdateAssessmentObjectivePreparationStatusesRequest
                        request,
                    TenantDbContextResolver resolver,
                    AssessmentExecutionTenantService
                        service,
                    CancellationToken cancellationToken) =>
                    await ExecuteAsync(
                        async () =>
                        {
                            await using var db =
                                await resolver.CreateAsync(
                                    organizationId,
                                    cancellationToken);

                            return Results.Ok(
                                await service
                                    .UpdateObjectivePreparationStatusesAsync(
                                        db,
                                        organizationId,
                                        assessmentId,
                                        assessmentNodeId,
                                        request,
                                        cancellationToken));
                        }))
            .RequirePermission(
                ArtyPermissions
                    .AssessmentObjective
                    .EditPreparationStatus);

        group.MapPut(
                "/nodes/{assessmentNodeId:guid}/objective/trending",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    Guid assessmentNodeId,
                    UpdateAssessmentObjectiveTrendingRequest
                        request,
                    TenantDbContextResolver resolver,
                    AssessmentExecutionTenantService
                        service,
                    CancellationToken cancellationToken) =>
                    await ExecuteAsync(
                        async () =>
                        {
                            await using var db =
                                await resolver.CreateAsync(
                                    organizationId,
                                    cancellationToken);

                            return Results.Ok(
                                await service
                                    .UpdateObjectiveTrendingAsync(
                                        db,
                                        organizationId,
                                        assessmentId,
                                        assessmentNodeId,
                                        request,
                                        cancellationToken));
                        }))
            .RequirePermission(
                ArtyPermissions
                    .AssessmentObjective
                    .EditTrendingDetermination);

        group.MapPut(
                "/nodes/{assessmentNodeId:guid}/objective/implementation-statement",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    Guid assessmentNodeId,
                    UpdateAssessmentObjectiveImplementationStatementRequest
                        request,
                    TenantDbContextResolver resolver,
                    AssessmentExecutionTenantService
                        service,
                    GovernedRichTextReferencePersistenceValidator
                        referenceValidator,
                    GovernedRichTextEditLeaseTenantService
                        editLeaseService,
                    CancellationToken cancellationToken) =>
                    await ExecuteAsync(
                        async () =>
                        {
                            await using var db =
                                await resolver.CreateAsync(
                                    organizationId,
                                    cancellationToken);

                            await editLeaseService
                                .RequireOwnedActiveAsync(
                                    db,
                                    organizationId,
                                    GovernedRichTextEditLeaseResourceTypes
                                        .AssessmentObjectiveNarrative,
                                    assessmentNodeId,
                                    assessmentId,
                                    request.EditLeaseToken ??
                                        Guid.Empty,
                                    request.EditLeaseClientInstanceId,
                                    cancellationToken);

                            await referenceValidator
                                .ValidateAsync(
                                    db,
                                    organizationId,
                                    request.ImplementationStatement?
                                        .SchemaVersion,
                                    request.ImplementationStatement?
                                        .ContentJson,
                                    assessmentId,
                                    cancellationToken);

return Results.Ok(
                                await service
                                    .UpdateObjectiveImplementationStatementAsync(
                                        db,
                                        organizationId,
                                        assessmentId,
                                        assessmentNodeId,
                                        request,
                                        cancellationToken));
                        }))
            .RequirePermission(
                ArtyPermissions
                    .AssessmentObjective
                    .EditImplementationStatement);

        group.MapPut(
                "/nodes/{assessmentNodeId:guid}/objective/summary-notes",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    Guid assessmentNodeId,
                    UpdateAssessmentObjectiveSummaryNotesRequest
                        request,
                    TenantDbContextResolver resolver,
                    AssessmentExecutionTenantService
                        service,
                    GovernedRichTextReferencePersistenceValidator
                        referenceValidator,
                    GovernedRichTextEditLeaseTenantService
                        editLeaseService,
                    CancellationToken cancellationToken) =>
                    await ExecuteAsync(
                        async () =>
                        {
                            await using var db =
                                await resolver.CreateAsync(
                                    organizationId,
                                    cancellationToken);

                            await editLeaseService
                                .RequireOwnedActiveAsync(
                                    db,
                                    organizationId,
                                    GovernedRichTextEditLeaseResourceTypes
                                        .AssessmentObjectiveNarrative,
                                    assessmentNodeId,
                                    assessmentId,
                                    request.EditLeaseToken ??
                                        Guid.Empty,
                                    request.EditLeaseClientInstanceId,
                                    cancellationToken);

                            await referenceValidator
                                .ValidateAsync(
                                    db,
                                    organizationId,
                                    request.SummaryNotes?
                                        .SchemaVersion,
                                    request.SummaryNotes?
                                        .ContentJson,
                                    assessmentId,
                                    cancellationToken);

return Results.Ok(
                                await service
                                    .UpdateObjectiveSummaryNotesAsync(
                                        db,
                                        organizationId,
                                        assessmentId,
                                        assessmentNodeId,
                                        request,
                                        cancellationToken));
                        }))
            .RequirePermission(
                ArtyPermissions
                    .AssessmentObjective
                    .EditSummaryNotes);

        group.MapPut(
                "/nodes/{assessmentNodeId:guid}/objective/c3pao-evidence-statuses",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    Guid assessmentNodeId,
                    UpdateAssessmentObjectiveC3PaoEvidenceStatusesRequest
                        request,
                    TenantDbContextResolver resolver,
                    AssessmentExecutionTenantService
                        service,
                    CancellationToken cancellationToken) =>
                    await ExecuteAsync(
                        async () =>
                        {
                            await using var db =
                                await resolver.CreateAsync(
                                    organizationId,
                                    cancellationToken);

                            return Results.Ok(
                                await service
                                    .UpdateObjectiveC3PaoEvidenceStatusesAsync(
                                        db,
                                        organizationId,
                                        assessmentId,
                                        assessmentNodeId,
                                        request,
                                        cancellationToken));
                        }))
            .RequirePermission(
                ArtyPermissions
                    .AssessmentObjective
                    .EditC3PaoEvidenceStatus);

        group.MapPut(
                "/nodes/{assessmentNodeId:guid}/objective/final-determination",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    Guid assessmentNodeId,
                    UpdateAssessmentObjectiveFinalDeterminationRequest
                        request,
                    TenantDbContextResolver resolver,
                    AssessmentExecutionTenantService
                        service,
                    CancellationToken cancellationToken) =>
                    await ExecuteAsync(
                        async () =>
                        {
                            await using var db =
                                await resolver.CreateAsync(
                                    organizationId,
                                    cancellationToken);

                            return Results.Ok(
                                await service
                                    .UpdateObjectiveFinalDeterminationAsync(
                                        db,
                                        organizationId,
                                        assessmentId,
                                        assessmentNodeId,
                                        request,
                                        cancellationToken));
                        }))
            .RequirePermission(
                ArtyPermissions
                    .AssessmentObjective
                    .SetFinalDetermination);

        group.MapPut(
                "/nodes/{assessmentNodeId:guid}/objective/c3pao-assessment-notes",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    Guid assessmentNodeId,
                    UpdateAssessmentObjectiveC3PaoAssessmentNotesRequest
                        request,
                    TenantDbContextResolver resolver,
                    AssessmentExecutionTenantService
                        service,
                    GovernedRichTextReferencePersistenceValidator
                        referenceValidator,
                    GovernedRichTextEditLeaseTenantService
                        editLeaseService,
                    CancellationToken cancellationToken) =>
                    await ExecuteAsync(
                        async () =>
                        {
                            await using var db =
                                await resolver.CreateAsync(
                                    organizationId,
                                    cancellationToken);

                            await editLeaseService
                                .RequireOwnedActiveAsync(
                                    db,
                                    organizationId,
                                    GovernedRichTextEditLeaseResourceTypes
                                        .AssessmentObjectiveNarrative,
                                    assessmentNodeId,
                                    assessmentId,
                                    request.EditLeaseToken ??
                                        Guid.Empty,
                                    request.EditLeaseClientInstanceId,
                                    cancellationToken);

                            await referenceValidator
                                .ValidateAsync(
                                    db,
                                    organizationId,
                                    request.C3PaoAssessmentNotes?
                                        .SchemaVersion,
                                    request.C3PaoAssessmentNotes?
                                        .ContentJson,
                                    assessmentId,
                                    cancellationToken);

return Results.Ok(
                                await service
                                    .UpdateObjectiveC3PaoAssessmentNotesAsync(
                                        db,
                                        organizationId,
                                        assessmentId,
                                        assessmentNodeId,
                                        request,
                                        cancellationToken));
                        }))
            .RequirePermission(
                ArtyPermissions
                    .AssessmentObjective
                    .EditC3PaoAssessmentNotes);

        group.MapGet(
                "/nodes/{assessmentNodeId:guid}/objective/history",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    Guid assessmentNodeId,
                    TenantDbContextResolver resolver,
                    AssessmentExecutionTenantService
                        service,
                    CancellationToken cancellationToken) =>
                    await ExecuteAsync(
                        async () =>
                        {
                            await using var db =
                                await resolver.CreateAsync(
                                    organizationId,
                                    cancellationToken);

                            return Results.Ok(
                                await service
                                    .GetObjectiveOperationalHistoryAsync(
                                        db,
                                        organizationId,
                                        assessmentId,
                                        assessmentNodeId,
                                        cancellationToken));
                        }))
            .RequirePermission(
                ArtyPermissions
                    .AssessmentObjective
                    .ViewHistory);
    }

    private static async Task<IResult>
        ExecuteAsync(
            Func<Task<IResult>> action)
    {
        try
        {
            return await action();
        }
        catch (
            GovernedRichTextEditLeaseTenantException
                exception)
        {
            return Results.Json(
                new
                {
                    error =
                        exception.Message,

                    code =
                        exception.Code,

                    lease =
                        exception.Lease
                },
                statusCode:
                    exception.StatusCode);
        }
        catch (
            GovernedRichTextReferenceTenantException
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
                detail:
                    exception.Message,
                statusCode:
                    exception.StatusCode);
        }
    }
}
