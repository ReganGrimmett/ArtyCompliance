using Arty.Api.Services.Assessments;
using Arty.Api.Data;
using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.WorkManagement;
using Arty.Api.Services;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class WorkManagementEndpoints
{
    public static void MapWorkManagementEndpoints(
        this WebApplication app)
    {
        var group =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/work")
            .EnforceTargetOrganizationBoundary();

        group.MapGet(
            "/resource-roles",
            async (
                Guid organizationId,
                bool includeArchived,
                TenantDbContextResolver resolver,
                WorkManagementTenantService service,
                CancellationToken cancellationToken) =>
            await ExecuteAsync(
                async () =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return Results.Ok(
                        await service.ListResourceRolesAsync(
                            db,
                            organizationId,
                            includeArchived,
                            cancellationToken));
                }))
            .RequirePermission(
                ArtyPermissions.Work.View);

        group.MapPost(
            "/resource-roles",
            async (
                Guid organizationId,
                CreateResourceRoleRequest request,
                TenantDbContextResolver resolver,
                WorkManagementTenantService service,
                CancellationToken cancellationToken) =>
            await ExecuteAsync(
                async () =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return Results.Ok(
                        await service.CreateResourceRoleAsync(
                            db,
                            organizationId,
                            request,
                            cancellationToken));
                }))
            .RequirePermission(
                ArtyPermissions.Work.Manage);

        group.MapPut(
            "/resource-roles/{roleId:guid}",
            async (
                Guid organizationId,
                Guid roleId,
                UpdateResourceRoleRequest request,
                TenantDbContextResolver resolver,
                WorkManagementTenantService service,
                CancellationToken cancellationToken) =>
            await ExecuteAsync(
                async () =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return Results.Ok(
                        await service.UpdateResourceRoleAsync(
                            db,
                            organizationId,
                            roleId,
                            request,
                            cancellationToken));
                }))
            .RequirePermission(
                ArtyPermissions.Work.Manage);

        group.MapPost(
            "/resource-roles/{roleId:guid}/archive",
            async (
                Guid organizationId,
                Guid roleId,
                ArchiveResourceRoleRequest request,
                TenantDbContextResolver resolver,
                WorkManagementTenantService service,
                CancellationToken cancellationToken) =>
            await ExecuteAsync(
                async () =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return Results.Ok(
                        await service.ArchiveResourceRoleAsync(
                            db,
                            organizationId,
                            roleId,
                            request,
                            false,
                            cancellationToken));
                }))
            .RequirePermission(
                ArtyPermissions.Work.Manage);

        group.MapPost(
            "/resource-roles/{roleId:guid}/restore",
            async (
                Guid organizationId,
                Guid roleId,
                ArchiveResourceRoleRequest request,
                TenantDbContextResolver resolver,
                WorkManagementTenantService service,
                CancellationToken cancellationToken) =>
            await ExecuteAsync(
                async () =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return Results.Ok(
                        await service.ArchiveResourceRoleAsync(
                            db,
                            organizationId,
                            roleId,
                            request,
                            true,
                            cancellationToken));
                }))
            .RequirePermission(
                ArtyPermissions.Work.Manage);

        group.MapGet(
            "/assessments/{assessmentId:guid}/resources",
            async (
                Guid organizationId,
                Guid assessmentId,
                bool includeEnded,
                TenantDbContextResolver resolver,
                WorkManagementTenantService service,
                CancellationToken cancellationToken) =>
            await ExecuteAsync(
                async () =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return Results.Ok(
                        await service.ListAssessmentAssignmentsAsync(
                            db,
                            organizationId,
                            assessmentId,
                            includeEnded,
                            cancellationToken));
                }))
            .RequirePermission(
                ArtyPermissions.Work.View);

        group.MapPost(
            "/assessments/{assessmentId:guid}/resources",
            async (
                Guid organizationId,
                Guid assessmentId,
                AssignAssessmentResourceRequest request,
                ArtyDbContext controlDb,
                ICurrentSecurityContext securityContext,
                TenantDbContextResolver resolver,
                WorkManagementTenantService service,
                CancellationToken cancellationToken) =>
            await ExecuteAsync(
                async () =>
                {
                    var participantDirectory =
                        new AssessmentParticipantDirectoryService(
                            controlDb,
                            securityContext);

                    if (
                        !await participantDirectory
                            .IsResourceCandidateAsync(
                                organizationId,
                                assessmentId,
                                request.AssignedUserId,
                                cancellationToken))
                    {
                        return Results.Forbid();
                    }

                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return Results.Ok(
                        await service.AssignAssessmentResourceAsync(
                            db,
                            organizationId,
                            assessmentId,
                            request,
                            cancellationToken));
                }))
            .RequirePermission(
                ArtyPermissions.Work.Assign);

                group.MapPut(
            "/assessment-resource-assignments/{assignmentId:guid}/primary",
            async (
                Guid organizationId,
                Guid assignmentId,
                SetAssessmentResourcePrimaryRequest request,
                TenantDbContextResolver resolver,
                WorkManagementTenantService service,
                CancellationToken cancellationToken) =>
            await ExecuteAsync(
                async () =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return Results.Ok(
                        await service.SetAssessmentResourcePrimaryAsync(
                            db,
                            organizationId,
                            assignmentId,
                            request,
                            cancellationToken));
                }))
            .RequirePermission(
                ArtyPermissions.Work.Assign);

group.MapPost(
            "/assessment-resource-assignments/{assignmentId:guid}/end",
            async (
                Guid organizationId,
                Guid assignmentId,
                EndAssessmentResourceAssignmentRequest request,
                TenantDbContextResolver resolver,
                WorkManagementTenantService service,
                CancellationToken cancellationToken) =>
            await ExecuteAsync(
                async () =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    await service.EndAssessmentResourceAssignmentAsync(
                        db,
                        organizationId,
                        assignmentId,
                        request,
                        cancellationToken);

                    return Results.NoContent();
                }))
            .RequirePermission(
                ArtyPermissions.Work.Assign);

        /*
         * STEP240OBR35BB2BA_TASK_WORKSPACE_MUTATIONS
         *
         * Production Tasks / My Tasks writes use canonical Work
         * Management mutations behind a scope-aware workspace
         * authority boundary.
         */
        group.MapGet(
            "/workspace/options/{kind}",
            async (
                Guid organizationId,
                string kind,
                string intent,
                string? search,
                int? take,
                ArtyDbContext controlDb,
                TenantDbContextResolver resolver,
                ICurrentSecurityContext securityContext,
                WorkManagementTenantService workManagement,
                CancellationToken cancellationToken) =>
            await ExecuteAsync(
                async () =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    var workspace =
                        new WorkManagementTaskWorkspaceMutationService(
                            controlDb,
                            securityContext,
                            workManagement);

                    return Results.Ok(
                        await workspace.ListOptionsAsync(
                            db,
                            organizationId,
                            kind,
                            intent,
                            search,
                            take ?? 50,
                            cancellationToken));
                }))
            .RequirePermission(
                ArtyPermissions.Work.View);

        group.MapPost(
            "/workspace/items",
            async (
                Guid organizationId,
                CreateWorkItemRequest request,
                ArtyDbContext controlDb,
                TenantDbContextResolver resolver,
                ICurrentSecurityContext securityContext,
                WorkManagementTenantService workManagement,
                CancellationToken cancellationToken) =>
            await ExecuteAsync(
                async () =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    var workspace =
                        new WorkManagementTaskWorkspaceMutationService(
                            controlDb,
                            securityContext,
                            workManagement);

                    return Results.Ok(
                        await workspace.CreateAsync(
                            db,
                            organizationId,
                            request,
                            cancellationToken));
                }))
            .RequirePermission(
                ArtyPermissions.Work.Create);

        group.MapPut(
            "/workspace/items/{workItemId:guid}",
            async (
                Guid organizationId,
                Guid workItemId,
                UpdateWorkItemRequest request,
                ArtyDbContext controlDb,
                TenantDbContextResolver resolver,
                ICurrentSecurityContext securityContext,
                WorkManagementTenantService workManagement,
                CancellationToken cancellationToken) =>
            await ExecuteAsync(
                async () =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    var workspace =
                        new WorkManagementTaskWorkspaceMutationService(
                            controlDb,
                            securityContext,
                            workManagement);

                    return Results.Ok(
                        await workspace.UpdateAsync(
                            db,
                            organizationId,
                            workItemId,
                            request,
                            cancellationToken));
                }))
            .RequirePermission(
                ArtyPermissions.Work.Manage);

        group.MapPost(
            "/workspace/items/{workItemId:guid}/workflow",
            async (
                Guid organizationId,
                Guid workItemId,
                TransitionWorkItemRequest request,
                ArtyDbContext controlDb,
                TenantDbContextResolver resolver,
                ICurrentSecurityContext securityContext,
                WorkManagementTenantService workManagement,
                CancellationToken cancellationToken) =>
            await ExecuteAsync(
                async () =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    var workspace =
                        new WorkManagementTaskWorkspaceMutationService(
                            controlDb,
                            securityContext,
                            workManagement);

                    return Results.Ok(
                        await workspace.TransitionAsync(
                            db,
                            organizationId,
                            workItemId,
                            request,
                            cancellationToken));
                }))
            .RequirePermission(
                ArtyPermissions.Work.Manage);

        group.MapPost(
            "/workspace/items/{workItemId:guid}/archive",
            async (
                Guid organizationId,
                Guid workItemId,
                ArchiveWorkItemRequest request,
                ArtyDbContext controlDb,
                TenantDbContextResolver resolver,
                ICurrentSecurityContext securityContext,
                WorkManagementTenantService workManagement,
                CancellationToken cancellationToken) =>
            await ExecuteAsync(
                async () =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    var workspace =
                        new WorkManagementTaskWorkspaceMutationService(
                            controlDb,
                            securityContext,
                            workManagement);

                    return Results.Ok(
                        await workspace.ArchiveAsync(
                            db,
                            organizationId,
                            workItemId,
                            request,
                            restore: false,
                            cancellationToken));
                }))
            .RequirePermission(
                ArtyPermissions.Work.Manage);

        group.MapPost(
            "/workspace/items/{workItemId:guid}/restore",
            async (
                Guid organizationId,
                Guid workItemId,
                ArchiveWorkItemRequest request,
                ArtyDbContext controlDb,
                TenantDbContextResolver resolver,
                ICurrentSecurityContext securityContext,
                WorkManagementTenantService workManagement,
                CancellationToken cancellationToken) =>
            await ExecuteAsync(
                async () =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    var workspace =
                        new WorkManagementTaskWorkspaceMutationService(
                            controlDb,
                            securityContext,
                            workManagement);

                    return Results.Ok(
                        await workspace.ArchiveAsync(
                            db,
                            organizationId,
                            workItemId,
                            request,
                            restore: true,
                            cancellationToken));
                }))
            .RequirePermission(
                ArtyPermissions.Work.Manage);

        group.MapPost(
            "/workspace/items/{workItemId:guid}/assignments",
            async (
                Guid organizationId,
                Guid workItemId,
                AssignWorkItemRequest request,
                ArtyDbContext controlDb,
                TenantDbContextResolver resolver,
                ICurrentSecurityContext securityContext,
                WorkManagementTenantService workManagement,
                CancellationToken cancellationToken) =>
            await ExecuteAsync(
                async () =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    var workspace =
                        new WorkManagementTaskWorkspaceMutationService(
                            controlDb,
                            securityContext,
                            workManagement);

                    return Results.Ok(
                        await workspace.AssignAsync(
                            db,
                            organizationId,
                            workItemId,
                            request,
                            cancellationToken));
                }))
            .RequirePermission(
                ArtyPermissions.Work.Assign);

        group.MapPost(
            "/workspace/assignments/{assignmentId:guid}/end",
            async (
                Guid organizationId,
                Guid assignmentId,
                EndWorkItemAssignmentRequest request,
                ArtyDbContext controlDb,
                TenantDbContextResolver resolver,
                ICurrentSecurityContext securityContext,
                WorkManagementTenantService workManagement,
                CancellationToken cancellationToken) =>
            await ExecuteAsync(
                async () =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    var workspace =
                        new WorkManagementTaskWorkspaceMutationService(
                            controlDb,
                            securityContext,
                            workManagement);

                    await workspace.EndAssignmentAsync(
                        db,
                        organizationId,
                        assignmentId,
                        request,
                        cancellationToken);

                    return Results.NoContent();
                }))
            .RequirePermission(
                ArtyPermissions.Work.Assign);
        /*
         * STEP240OBR35BB1_TASK_WORKSPACE_ENDPOINTS
         *
         * Workspace-grade reads are additive to the existing canonical
         * Work Management CRUD API. Existing callers of /items remain
         * backward compatible.
         */
        group.MapGet(
            "/workspace/items",
            async (
                Guid organizationId,
                string? search,
                string? statuses,
                string? priorities,
                bool? assignedToMeOnly,
                Guid? assessmentId,
                bool? includeArchived,
                int? page,
                int? pageSize,
                string? sort,
                string? direction,
                TenantDbContextResolver resolver,
                ICurrentSecurityContext securityContext,
                CancellationToken cancellationToken) =>
            await ExecuteAsync(
                async () =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    var workspace =
                        new WorkManagementWorkspaceReadService(
                            securityContext);

                    return Results.Ok(
                        await workspace.ListAsync(
                            db,
                            organizationId,
                            new WorkItemWorkspaceQuery(
                                search,
                                statuses,
                                priorities,
                                assignedToMeOnly ??
                                    false,
                                assessmentId,
                                includeArchived ??
                                    false,
                                page ??
                                    1,
                                pageSize ??
                                    25,
                                sort,
                                direction),
                            cancellationToken));
                }))
            .RequirePermission(
                ArtyPermissions.Work.View);

        group.MapGet(
            "/workspace/items/{workItemId:guid}",
            async (
                Guid organizationId,
                Guid workItemId,
                TenantDbContextResolver resolver,
                ICurrentSecurityContext securityContext,
                CancellationToken cancellationToken) =>
            await ExecuteAsync(
                async () =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    var workspace =
                        new WorkManagementWorkspaceReadService(
                            securityContext);

                    return Results.Ok(
                        await workspace.GetAsync(
                            db,
                            organizationId,
                            workItemId,
                            cancellationToken));
                }))
            .RequirePermission(
                ArtyPermissions.Work.View);
        group.MapGet(
            "/items",
            async (
                Guid organizationId,
                Guid? assessmentId,
                bool includeArchived,
                TenantDbContextResolver resolver,
                WorkManagementTenantService service,
                CancellationToken cancellationToken) =>
            await ExecuteAsync(
                async () =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return Results.Ok(
                        await service.ListWorkItemsAsync(
                            db,
                            organizationId,
                            assessmentId,
                            includeArchived,
                            cancellationToken));
                }))
            .RequirePermission(
                ArtyPermissions.Work.View);

        group.MapPost(
            "/items",
            async (
                Guid organizationId,
                CreateWorkItemRequest request,
                TenantDbContextResolver resolver,
                WorkManagementTenantService service,
                CancellationToken cancellationToken) =>
            await ExecuteAsync(
                async () =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return Results.Ok(
                        await service.CreateWorkItemAsync(
                            db,
                            organizationId,
                            request,
                            cancellationToken));
                }))
            .RequirePermission(
                ArtyPermissions.Work.Create);

        group.MapGet(
            "/items/{workItemId:guid}",
            async (
                Guid organizationId,
                Guid workItemId,
                TenantDbContextResolver resolver,
                WorkManagementTenantService service,
                CancellationToken cancellationToken) =>
            await ExecuteAsync(
                async () =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    var item =
                        await service.GetWorkItemAsync(
                            db,
                            organizationId,
                            workItemId,
                            cancellationToken);

                    return item is null
                        ? Results.NotFound()
                        : Results.Ok(item);
                }))
            .RequirePermission(
                ArtyPermissions.Work.View);

        group.MapPut(
            "/items/{workItemId:guid}",
            async (
                Guid organizationId,
                Guid workItemId,
                UpdateWorkItemRequest request,
                TenantDbContextResolver resolver,
                WorkManagementTenantService service,
                CancellationToken cancellationToken) =>
            await ExecuteAsync(
                async () =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return Results.Ok(
                        await service.UpdateWorkItemAsync(
                            db,
                            organizationId,
                            workItemId,
                            request,
                            cancellationToken));
                }))
            .RequirePermission(
                ArtyPermissions.Work.Manage);

        group.MapPost(
            "/items/{workItemId:guid}/workflow",
            async (
                Guid organizationId,
                Guid workItemId,
                TransitionWorkItemRequest request,
                TenantDbContextResolver resolver,
                WorkManagementTenantService service,
                CancellationToken cancellationToken) =>
            await ExecuteAsync(
                async () =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return Results.Ok(
                        await service.TransitionWorkItemAsync(
                            db,
                            organizationId,
                            workItemId,
                            request,
                            cancellationToken));
                }))
            .RequirePermission(
                ArtyPermissions.Work.Manage);

        group.MapPost(
            "/items/{workItemId:guid}/archive",
            async (
                Guid organizationId,
                Guid workItemId,
                ArchiveWorkItemRequest request,
                TenantDbContextResolver resolver,
                WorkManagementTenantService service,
                CancellationToken cancellationToken) =>
            await ExecuteAsync(
                async () =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return Results.Ok(
                        await service.ArchiveWorkItemAsync(
                            db,
                            organizationId,
                            workItemId,
                            request,
                            false,
                            cancellationToken));
                }))
            .RequirePermission(
                ArtyPermissions.Work.Manage);

        group.MapPost(
            "/items/{workItemId:guid}/restore",
            async (
                Guid organizationId,
                Guid workItemId,
                ArchiveWorkItemRequest request,
                TenantDbContextResolver resolver,
                WorkManagementTenantService service,
                CancellationToken cancellationToken) =>
            await ExecuteAsync(
                async () =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return Results.Ok(
                        await service.ArchiveWorkItemAsync(
                            db,
                            organizationId,
                            workItemId,
                            request,
                            true,
                            cancellationToken));
                }))
            .RequirePermission(
                ArtyPermissions.Work.Manage);

        group.MapGet(
            "/items/{workItemId:guid}/assignments",
            async (
                Guid organizationId,
                Guid workItemId,
                bool includeEnded,
                TenantDbContextResolver resolver,
                WorkManagementTenantService service,
                CancellationToken cancellationToken) =>
            await ExecuteAsync(
                async () =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return Results.Ok(
                        await service.ListWorkItemAssignmentsAsync(
                            db,
                            organizationId,
                            workItemId,
                            includeEnded,
                            cancellationToken));
                }))
            .RequirePermission(
                ArtyPermissions.Work.View);

        group.MapPost(
            "/items/{workItemId:guid}/assignments",
            async (
                Guid organizationId,
                Guid workItemId,
                AssignWorkItemRequest request,
                TenantDbContextResolver resolver,
                WorkManagementTenantService service,
                CancellationToken cancellationToken) =>
            await ExecuteAsync(
                async () =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return Results.Ok(
                        await service.AssignWorkItemAsync(
                            db,
                            organizationId,
                            workItemId,
                            request,
                            cancellationToken));
                }))
            .RequirePermission(
                ArtyPermissions.Work.Assign);

        group.MapPost(
            "/assignments/{assignmentId:guid}/end",
            async (
                Guid organizationId,
                Guid assignmentId,
                EndWorkItemAssignmentRequest request,
                TenantDbContextResolver resolver,
                WorkManagementTenantService service,
                CancellationToken cancellationToken) =>
            await ExecuteAsync(
                async () =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    await service.EndWorkItemAssignmentAsync(
                        db,
                        organizationId,
                        assignmentId,
                        request,
                        cancellationToken);

                    return Results.NoContent();
                }))
            .RequirePermission(
                ArtyPermissions.Work.Assign);

        group.MapGet(
            "/items/{workItemId:guid}/links",
            async (
                Guid organizationId,
                Guid workItemId,
                bool includeRevoked,
                TenantDbContextResolver resolver,
                WorkManagementTenantService service,
                CancellationToken cancellationToken) =>
            await ExecuteAsync(
                async () =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return Results.Ok(
                        await service.ListLinksAsync(
                            db,
                            organizationId,
                            workItemId,
                            includeRevoked,
                            cancellationToken));
                }))
            .RequirePermission(
                ArtyPermissions.Work.View);

        group.MapPost(
            "/items/{workItemId:guid}/links",
            async (
                Guid organizationId,
                Guid workItemId,
                CreateWorkItemLinkRequest request,
                TenantDbContextResolver resolver,
                WorkManagementTenantService service,
                CancellationToken cancellationToken) =>
            await ExecuteAsync(
                async () =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return Results.Ok(
                        await service.AddLinkAsync(
                            db,
                            organizationId,
                            workItemId,
                            request,
                            cancellationToken));
                }))
            .RequirePermission(
                ArtyPermissions.Work.Manage);

        group.MapPost(
            "/links/{linkId:guid}/revoke",
            async (
                Guid organizationId,
                Guid linkId,
                RevokeWorkItemLinkRequest request,
                TenantDbContextResolver resolver,
                WorkManagementTenantService service,
                CancellationToken cancellationToken) =>
            await ExecuteAsync(
                async () =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    await service.RevokeLinkAsync(
                        db,
                        organizationId,
                        linkId,
                        request,
                        cancellationToken);

                    return Results.NoContent();
                }))
            .RequirePermission(
                ArtyPermissions.Work.Manage);

        group.MapGet(
            "/items/{workItemId:guid}/history",
            async (
                Guid organizationId,
                Guid workItemId,
                TenantDbContextResolver resolver,
                WorkManagementTenantService service,
                CancellationToken cancellationToken) =>
            await ExecuteAsync(
                async () =>
                {
                    await using var db =
                        await resolver.CreateAsync(
                            organizationId,
                            cancellationToken);

                    return Results.Ok(
                        await service.GetHistoryAsync(
                            db,
                            organizationId,
                            workItemId,
                            cancellationToken));
                }))
            .RequirePermission(
                ArtyPermissions.Work.View);
    }

    private static async Task<IResult>
        ExecuteAsync(
            Func<Task<IResult>> operation)
    {
        try
        {
            return await operation();
        }
        catch (WorkManagementTenantException exception)
        {
            return Results.Problem(
                detail:
                    exception.Message,
                statusCode:
                    exception.StatusCode);
        }
    }
}
