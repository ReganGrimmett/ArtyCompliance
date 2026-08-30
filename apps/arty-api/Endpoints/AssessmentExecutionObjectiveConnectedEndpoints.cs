using Arty.Api.Authorization;
using Arty.Api.Data;
using Arty.Api.Data.Tenant.Execution;
using Arty.Api.Data.Tenant.Findings;
using Arty.Api.Data.Tenant.Poam;
using Arty.Api.Data.Tenant.WorkManagement;
using Arty.Api.Services;
using Arty.Api.Services.Assessments;
using Arty.Application.Security;
using Microsoft.AspNetCore.Routing;

namespace Arty.Api.Endpoints;

public static class
    AssessmentExecutionObjectiveConnectedEndpoints
{
    public static void Map(
        RouteGroupBuilder group)
    {
        group.MapGet(
                "/nodes/{assessmentNodeId:guid}/objective/connected",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    Guid assessmentNodeId,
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
                                await service
                                    .GetObjectiveConnectedWorkspaceAsync(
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

        group.MapGet(
                "/nodes/{assessmentNodeId:guid}/objective/capabilities",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    Guid assessmentNodeId,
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
                                await service
                                    .GetObjectiveConnectedCapabilitiesAsync(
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

        group.MapGet(
                "/nodes/{assessmentNodeId:guid}/objective/discussion",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    Guid assessmentNodeId,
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
                                await service
                                    .GetObjectiveDiscussionAsync(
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

        group.MapGet(
                "/nodes/{assessmentNodeId:guid}/objective/poam/plans",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    Guid assessmentNodeId,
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
                                await service
                                    .GetObjectivePoamPlanOptionsAsync(
                                        db,
                                        organizationId,
                                        assessmentId,
                                        assessmentNodeId,
                                        cancellationToken));
                        }))
            .RequirePermission(
                ArtyPermissions.Poam.View);

        group.MapGet(
                "/nodes/{assessmentNodeId:guid}/objective/poam",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    Guid assessmentNodeId,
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
                                await service
                                    .GetObjectivePoamAsync(
                                        db,
                                        organizationId,
                                        assessmentId,
                                        assessmentNodeId,
                                        cancellationToken));
                        }))
            .RequirePermission(
                ArtyPermissions.Poam.View);

        group.MapGet(
                "/nodes/{assessmentNodeId:guid}/objective/history/aggregate",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    Guid assessmentNodeId,
                    int? limit,
                    ArtyDbContext controlDb,
                    ICurrentSecurityContext securityContext,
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

                            var history =
                                await service
                                    .GetObjectiveAggregateHistoryAsync(
                                        db,
                                        organizationId,
                                        assessmentId,
                                        assessmentNodeId,
                                        limit ?? 200,
                                        cancellationToken);

                            /*
                             * Audit identity remains canonical in the
                             * control plane. The target tenant stores
                             * stable IDs only; names are projected here
                             * after the tenant-scoped History query has
                             * already passed authorization.
                             */
                            var directory =
                                new AssessmentParticipantDirectoryService(
                                    controlDb,
                                    securityContext);

                            var users =
                                await directory.ResolveUsersAsync(
                                    history
                                        .Where(
                                            item =>
                                                item.ActorUserId
                                                    .HasValue)
                                        .Select(
                                            item =>
                                                item.ActorUserId
                                                    .GetValueOrDefault()),
                                    cancellationToken);

                            var organizationNames =
                                await directory
                                    .ResolveOrganizationNamesAsync(
                                        history
                                            .SelectMany(
                                                item =>
                                                    new Guid?[]
                                                    {
                                                        item.ActorOrganizationId,
                                                        item.TargetOrganizationId
                                                    })
                                            .Where(
                                                organizationId =>
                                                    organizationId
                                                        .HasValue)
                                            .Select(
                                                organizationId =>
                                                    organizationId
                                                        .GetValueOrDefault()),
                                        cancellationToken);

                            var result =
                                history
                                    .Select(
                                        item =>
                                        {
                                            string? actorDisplayName =
                                                null;

                                            if (
                                                item.ActorUserId
                                                    .HasValue)
                                            {
                                                actorDisplayName =
                                                    users.TryGetValue(
                                                        item.ActorUserId
                                                            .Value,
                                                        out var actorUser)
                                                        ? actorUser
                                                            .DisplayName
                                                        : "Unknown user";
                                            }

                                            string?
                                                actorOrganizationName =
                                                    null;

                                            if (
                                                item.ActorOrganizationId
                                                    .HasValue)
                                            {
                                                actorOrganizationName =
                                                    organizationNames
                                                        .TryGetValue(
                                                            item.ActorOrganizationId
                                                                .Value,
                                                            out var resolvedActorOrganizationName)
                                                        ? resolvedActorOrganizationName
                                                        : "Unknown organization";
                                            }

                                            string?
                                                targetOrganizationName =
                                                    null;

                                            if (
                                                item.TargetOrganizationId
                                                    .HasValue)
                                            {
                                                targetOrganizationName =
                                                    organizationNames
                                                        .TryGetValue(
                                                            item.TargetOrganizationId
                                                                .Value,
                                                            out var resolvedTargetOrganizationName)
                                                        ? resolvedTargetOrganizationName
                                                        : "Unknown organization";
                                            }

                                            return item with
                                            {
                                                ActorDisplayName =
                                                    actorDisplayName,

                                                ActorOrganizationName =
                                                    actorOrganizationName,

                                                TargetOrganizationName =
                                                    targetOrganizationName
                                            };
                                        })
                                    .ToArray();

                            return Results.Ok(
                                result);
                        }))
            .RequirePermission(
                ArtyPermissions
                    .AssessmentObjective
                    .ViewHistory);

        group.MapPost(
                "/nodes/{assessmentNodeId:guid}/objective/findings",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    Guid assessmentNodeId,
                    CreateAssessmentObjectiveFindingRequest request,
                    TenantDbContextResolver resolver,
                    AssessmentExecutionTenantService service,
                    FindingTenantService findingService,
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
                                    .CreateObjectiveFindingAsync(
                                        db,
                                        organizationId,
                                        assessmentId,
                                        assessmentNodeId,
                                        request,
                                        findingService,
                                        cancellationToken));
                        }))
            .RequirePermission(
                ArtyPermissions.Finding.Create);

        group.MapPost(
                "/nodes/{assessmentNodeId:guid}/objective/poam/{planId:guid}/items",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    Guid assessmentNodeId,
                    Guid planId,
                    CreateAssessmentObjectivePoamItemRequest request,
                    TenantDbContextResolver resolver,
                    AssessmentExecutionTenantService service,
                    PoamTenantService poamService,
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
                                    .CreateObjectivePoamItemAsync(
                                        db,
                                        organizationId,
                                        assessmentId,
                                        assessmentNodeId,
                                        planId,
                                        request,
                                        poamService,
                                        cancellationToken));
                        }))
            .RequirePermission(
                ArtyPermissions.Poam.Manage);

        group.MapPost(
                "/nodes/{assessmentNodeId:guid}/objective/tasks",
                async (
                    Guid organizationId,
                    Guid assessmentId,
                    Guid assessmentNodeId,
                    CreateAssessmentObjectiveTaskRequest request,
                    TenantDbContextResolver resolver,
                    AssessmentExecutionTenantService service,
                    WorkManagementTenantService workService,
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
                                    .CreateObjectiveTaskAsync(
                                        db,
                                        organizationId,
                                        assessmentId,
                                        assessmentNodeId,
                                        request,
                                        workService,
                                        cancellationToken));
                        }))
            .RequirePermission(
                ArtyPermissions.Work.Create);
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
            AssessmentExecutionTenantException
                exception)
        {
            return Results.Problem(
                detail:
                    exception.Message,
                statusCode:
                    exception.StatusCode);
        }
        catch (
            FindingTenantException
                exception)
        {
            return Results.Problem(
                detail:
                    exception.Message,
                statusCode:
                    exception.StatusCode);
        }
        catch (
            PoamTenantException
                exception)
        {
            return Results.Problem(
                detail:
                    exception.Message,
                statusCode:
                    exception.StatusCode);
        }
        catch (
            WorkManagementTenantException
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