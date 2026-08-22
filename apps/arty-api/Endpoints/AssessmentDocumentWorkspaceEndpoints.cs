using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Documents;
using Arty.Api.Services;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class AssessmentDocumentWorkspaceEndpoints
{
    public static void MapAssessmentDocumentWorkspaceEndpoints(
        this WebApplication app)
    {
        var group =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}");

        group.MapGet(
            "/documents",
            async (
                Guid organizationId,
                Guid assessmentId,
                TenantDbContextResolver resolver,
                AssessmentDocumentWorkspaceTenantService
                    service,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return await ExecuteAsync(
                    async () =>
                        await service.GetWorkspaceAsync(
                            db,
                            organizationId,
                            assessmentId,
                            cancellationToken));
            })
            .RequirePermission(
                ArtyPermissions.Document.View);

        var createCapture =
            group.MapPost(
                "/document-captures",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    CreateAssessmentDocumentCaptureRequest
                        request,
                    TenantDbContextResolver resolver,
                    AssessmentDocumentWorkspaceTenantService
                        service,
                    CancellationToken cancellationToken) =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return await ExecuteAsync(
                        async () =>
                            await service.CaptureAsync(
                                db,
                                organizationId,
                                assessmentId,
                                request,
                                cancellationToken));
                });

        /*
         * A historical Assessment capture is both an
         * Assessment mutation and a governed Document
         * operation. Require both policies.
         */
        createCapture.RequirePermission(
            ArtyPermissions.Assessment.Manage);

        createCapture.RequirePermission(
            ArtyPermissions.Document.View);

        group.MapGet(
            "/document-captures",
            async (
                Guid organizationId,
                Guid assessmentId,
                TenantDbContextResolver resolver,
                AssessmentDocumentWorkspaceTenantService
                    service,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return await ExecuteAsync(
                    async () =>
                        await service.ListCapturesAsync(
                            db,
                            organizationId,
                            assessmentId,
                            cancellationToken));
            })
            .RequirePermission(
                ArtyPermissions.Document.View);

        group.MapGet(
            "/document-captures/{captureId:guid}",
            async (
                Guid organizationId,
                Guid assessmentId,
                Guid captureId,
                TenantDbContextResolver resolver,
                AssessmentDocumentWorkspaceTenantService
                    service,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return await ExecuteAsync(
                    async () =>
                        await service.GetCaptureAsync(
                            db,
                            organizationId,
                            assessmentId,
                            captureId,
                            cancellationToken));
            })
            .RequirePermission(
                ArtyPermissions.Document.View);
    }

    private static async Task<IResult>
        ExecuteAsync(
            Func<Task<object>> action)
    {
        try
        {
            var result =
                await action();

            return Results.Ok(result);
        }
        catch (
            ManagedDocumentRegistryException exception)
        {
            return Results.Problem(
                statusCode:
                    exception.StatusCode,
                title:
                    "Assessment document workspace request failed.",
                detail:
                    exception.Message);
        }
    }
}