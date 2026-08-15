using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Execution;
using Arty.Api.Services;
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
                "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/execution");

        group.MapGet(
                "",
                async (
                    Guid organizationId,
                    Guid assessmentId,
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
                                    .GetWorkspaceAsync(
                                        db,
                                        organizationId,
                                        assessmentId,
                                        cancellationToken));
                        }))
            .RequirePermission(
                ArtyPermissions
                    .AssessmentExecution.View);

        group.MapPut(
                "/nodes/{assessmentNodeId:guid}/narrative",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    Guid assessmentNodeId,
                    UpdateAssessmentExecutionNarrativeRequest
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
                                    .UpdateNarrativeAsync(
                                        db,
                                        organizationId,
                                        assessmentId,
                                        assessmentNodeId,
                                        request,
                                        cancellationToken));
                        }))
            .RequirePermission(
                ArtyPermissions
                    .AssessmentExecution.Edit);

        group.MapPut(
                "/nodes/{assessmentNodeId:guid}/determination",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    Guid assessmentNodeId,
                    UpdateAssessmentExecutionDeterminationRequest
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
                                    .UpdateDeterminationAsync(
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

        group.MapGet(
                "/nodes/{assessmentNodeId:guid}/history",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    Guid assessmentNodeId,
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
                                    .GetNodeHistoryAsync(
                                        db,
                                        organizationId,
                                        assessmentId,
                                        assessmentNodeId,
                                        cancellationToken));
                        }))
            .RequirePermission(
                ArtyPermissions
                    .AssessmentExecution.View);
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