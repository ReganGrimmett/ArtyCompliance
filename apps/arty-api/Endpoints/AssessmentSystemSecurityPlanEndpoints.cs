using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Documents;
using Arty.Api.Data.Tenant.Ssp;
using Arty.Api.Services;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class AssessmentSystemSecurityPlanEndpoints
{
    public static void
        MapAssessmentSystemSecurityPlanEndpoints(
            this WebApplication app)
    {
        var group =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/ssp");

        MapReadEndpoints(group);
        MapGenerationEndpoints(group);
        MapEditingEndpoints(group);
        MapWorkflowEndpoints(group);
    }

    private static void MapReadEndpoints(
        RouteGroupBuilder group)
    {
        var getSsp =
            group.MapGet(
                "",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    TenantDbContextResolver resolver,
                    AssessmentSystemSecurityPlanTenantService
                        service,
                    CancellationToken cancellationToken) =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return await ExecuteAsync(
                        async () =>
                            await service.GetAsync(
                                db,
                                organizationId,
                                assessmentId,
                                cancellationToken));
                });

        Require(
            getSsp,
            ArtyPermissions.Ssp.View);

        var listRevisions =
            group.MapGet(
                "/revisions",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    TenantDbContextResolver resolver,
                    AssessmentSystemSecurityPlanTenantService
                        service,
                    CancellationToken cancellationToken) =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return await ExecuteAsync(
                        async () =>
                            await service
                                .ListRevisionsAsync(
                                    db,
                                    organizationId,
                                    assessmentId,
                                    cancellationToken));
                });

        Require(
            listRevisions,
            ArtyPermissions.Ssp.View);

        var getRevision =
            group.MapGet(
                "/revisions/{revisionId:guid}",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    Guid revisionId,
                    TenantDbContextResolver resolver,
                    AssessmentSystemSecurityPlanTenantService
                        service,
                    CancellationToken cancellationToken) =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return await ExecuteAsync(
                        async () =>
                            await service.GetRevisionAsync(
                                db,
                                organizationId,
                                assessmentId,
                                revisionId,
                                cancellationToken));
                });

        Require(
            getRevision,
            ArtyPermissions.Ssp.View);
    }

    private static void MapGenerationEndpoints(
        RouteGroupBuilder group)
    {
        var initialize =
            group.MapPost(
                "/initialize",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    InitializeAssessmentSystemSecurityPlanRequest
                        request,
                    TenantDbContextResolver resolver,
                    AssessmentSystemSecurityPlanTenantService
                        service,
                    CancellationToken cancellationToken) =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return await ExecuteAsync(
                        async () =>
                            await service.InitializeAsync(
                                db,
                                organizationId,
                                assessmentId,
                                request,
                                cancellationToken));
                });

        Require(
            initialize,
            ArtyPermissions.Ssp.Edit);

        var generate =
            group.MapPost(
                "/generate",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    GenerateAssessmentSystemSecurityPlanRequest
                        request,
                    TenantDbContextResolver resolver,
                    AssessmentSystemSecurityPlanTenantService
                        service,
                    CancellationToken cancellationToken) =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return await ExecuteAsync(
                        async () =>
                            await service.GenerateAsync(
                                db,
                                organizationId,
                                assessmentId,
                                request,
                                cancellationToken));
                });

        Require(
            generate,
            ArtyPermissions.Ssp.Generate);
    }

    private static void MapEditingEndpoints(
        RouteGroupBuilder group)
    {
        var state =
            group.MapGet(
                "/editing",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    TenantDbContextResolver resolver,
                    AssessmentSystemSecurityPlanTenantService
                        service,
                    CancellationToken cancellationToken) =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return await ExecuteAsync(
                        async () =>
                            await service.GetEditingStateAsync(
                                db,
                                organizationId,
                                assessmentId,
                                cancellationToken));
                });

        Require(
            state,
            ArtyPermissions.Ssp.View);

        var lease =
            group.MapPost(
                "/editing/lease",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    AcquireManagedDocumentEditLeaseRequest
                        request,
                    TenantDbContextResolver resolver,
                    AssessmentSystemSecurityPlanTenantService
                        service,
                    CancellationToken cancellationToken) =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return await ExecuteAsync(
                        async () =>
                            await service.AcquireEditLeaseAsync(
                                db,
                                organizationId,
                                assessmentId,
                                request,
                                cancellationToken));
                });

        Require(
            lease,
            ArtyPermissions.Ssp.Edit);

        var heartbeat =
            group.MapPost(
                "/editing/heartbeat",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    ManagedDocumentEditHeartbeatRequest
                        request,
                    TenantDbContextResolver resolver,
                    AssessmentSystemSecurityPlanTenantService
                        service,
                    CancellationToken cancellationToken) =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return await ExecuteAsync(
                        async () =>
                            await service
                                .HeartbeatEditLeaseAsync(
                                    db,
                                    organizationId,
                                    assessmentId,
                                    request,
                                    cancellationToken));
                });

        Require(
            heartbeat,
            ArtyPermissions.Ssp.Edit);

        var autosave =
            group.MapPost(
                "/editing/autosave",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    ManagedDocumentAutosaveRequest request,
                    TenantDbContextResolver resolver,
                    AssessmentSystemSecurityPlanTenantService
                        service,
                    CancellationToken cancellationToken) =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return await ExecuteAsync(
                        async () =>
                            await service.AutosaveAsync(
                                db,
                                organizationId,
                                assessmentId,
                                request,
                                cancellationToken));
                });

        Require(
            autosave,
            ArtyPermissions.Ssp.Edit);

        var release =
            group.MapPost(
                "/editing/release",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    ReleaseManagedDocumentEditLeaseRequest
                        request,
                    TenantDbContextResolver resolver,
                    AssessmentSystemSecurityPlanTenantService
                        service,
                    CancellationToken cancellationToken) =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return await ExecuteAsync(
                        async () =>
                            await service
                                .ReleaseEditLeaseAsync(
                                    db,
                                    organizationId,
                                    assessmentId,
                                    request,
                                    cancellationToken));
                });

        Require(
            release,
            ArtyPermissions.Ssp.Edit);
    }

    private static void MapWorkflowEndpoints(
        RouteGroupBuilder group)
    {
        var submit =
            group.MapPost(
                "/submit",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    AssessmentSystemSecurityPlanWorkflowRequest
                        request,
                    TenantDbContextResolver resolver,
                    AssessmentSystemSecurityPlanTenantService
                        service,
                    CancellationToken cancellationToken) =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return await ExecuteAsync(
                        async () =>
                            await service.SubmitAsync(
                                db,
                                organizationId,
                                assessmentId,
                                request,
                                cancellationToken));
                });

        Require(
            submit,
            ArtyPermissions.Ssp.Edit);

        var reject =
            group.MapPost(
                "/reject",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    AssessmentSystemSecurityPlanWorkflowRequest
                        request,
                    TenantDbContextResolver resolver,
                    AssessmentSystemSecurityPlanTenantService
                        service,
                    CancellationToken cancellationToken) =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return await ExecuteAsync(
                        async () =>
                            await service.RejectAsync(
                                db,
                                organizationId,
                                assessmentId,
                                request,
                                cancellationToken));
                });

        Require(
            reject,
            ArtyPermissions.Ssp.Review);

        var approve =
            group.MapPost(
                "/approve",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    AssessmentSystemSecurityPlanWorkflowRequest
                        request,
                    TenantDbContextResolver resolver,
                    AssessmentSystemSecurityPlanTenantService
                        service,
                    CancellationToken cancellationToken) =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return await ExecuteAsync(
                        async () =>
                            await service.ApproveAsync(
                                db,
                                organizationId,
                                assessmentId,
                                request,
                                cancellationToken));
                });

        Require(
            approve,
            ArtyPermissions.Ssp.Approve);

        var finalize =
            group.MapPost(
                "/finalize",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    AssessmentSystemSecurityPlanWorkflowRequest
                        request,
                    TenantDbContextResolver resolver,
                    AssessmentSystemSecurityPlanTenantService
                        service,
                    CancellationToken cancellationToken) =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return await ExecuteAsync(
                        async () =>
                            await service.FinalizeAsync(
                                db,
                                organizationId,
                                assessmentId,
                                request,
                                cancellationToken));
                });

        Require(
            finalize,
            ArtyPermissions.Ssp.Finalize);
    }

    private static void Require(
        RouteHandlerBuilder endpoint,
        string permission)
    {
        endpoint.RequirePermission(
            ArtyPermissions.Assessment.View);

        endpoint.RequirePermission(
            permission);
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
            AssessmentSystemSecurityPlanTenantException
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
            AssessmentSspValidationException
                exception)
        {
            return Results.Problem(
                title:
                    exception.Code,
                detail:
                    exception.Message,
                statusCode:
                    StatusCodes.Status400BadRequest);
        }
        catch (
            ManagedDocumentRegistryException exception)
        {
            return Results.Problem(
                title:
                    "ssp.document_operation_failed",
                detail:
                    exception.Message,
                statusCode:
                    exception.StatusCode);
        }
    }
}