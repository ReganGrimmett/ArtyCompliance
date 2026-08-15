using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Poam;
using Arty.Api.Services;
using Arty.Application.Poam;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class PoamEndpoints
{
    public static void MapPoamEndpoints(
        this WebApplication app)
    {
        var assessmentGroup =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/poam");

        assessmentGroup.MapGet(
            "",
            async (
                Guid organizationId,
                Guid assessmentId,
                bool includeArchived,
                TenantDbContextResolver resolver,
                PoamTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        return Results.Ok(
                            await service.ListPlansAsync(
                                tenantDb,
                                organizationId,
                                assessmentId,
                                includeArchived,
                                cancellationToken));
                    });
            })
            .RequirePermission(
                ArtyPermissions.Poam.View);

        assessmentGroup.MapPost(
            "",
            async (
                Guid organizationId,
                Guid assessmentId,
                CreatePoamPlanRequest request,
                TenantDbContextResolver resolver,
                PoamTenantService service,
                CancellationToken cancellationToken) =>
            {
                if (request.AssessmentId !=
                    assessmentId)
                {
                    return Results.BadRequest(
                        new
                        {
                            error =
                                "The request assessment ID must match the route assessment ID."
                        });
                }

                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        var result =
                            await service.CreatePlanAsync(
                                tenantDb,
                                organizationId,
                                request,
                                cancellationToken);

                        return Results.Created(
                            $"/api/organizations/{organizationId}/poam/{result.PlanId}",
                            result);
                    });
            })
            .RequirePermission(
                ArtyPermissions.Poam.Create);

        var planGroup =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/poam");

        planGroup.MapGet(
            "/{planId:guid}",
            async (
                Guid organizationId,
                Guid planId,
                TenantDbContextResolver resolver,
                PoamTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        var plan =
                            await service.GetPlanAsync(
                                tenantDb,
                                organizationId,
                                planId,
                                cancellationToken);

                        return plan is null
                            ? Results.NotFound()
                            : Results.Ok(plan);
                    });
            })
            .RequirePermission(
                ArtyPermissions.Poam.View);

        planGroup.MapPut(
            "/{planId:guid}",
            async (
                Guid organizationId,
                Guid planId,
                UpdatePoamPlanRequest request,
                TenantDbContextResolver resolver,
                PoamTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        return Results.Ok(
                            await service.UpdatePlanAsync(
                                tenantDb,
                                organizationId,
                                planId,
                                request,
                                cancellationToken));
                    });
            })
            .RequirePermission(
                ArtyPermissions.Poam.Manage);

        planGroup.MapPost(
            "/{planId:guid}/workflow",
            async (
                Guid organizationId,
                Guid planId,
                TransitionPoamPlanRequest request,
                TenantDbContextResolver resolver,
                PoamTenantService service,
                CancellationToken cancellationToken) =>
            {
                if (request.ToState is
                    PoamPlanStates.Closed or
                    PoamPlanStates.Expired)
                {
                    return Results.BadRequest(
                        new
                        {
                            error =
                                "Closure and expiration require POA&M close authority."
                        });
                }

                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        return Results.Ok(
                            await service.TransitionPlanAsync(
                                tenantDb,
                                organizationId,
                                planId,
                                request,
                                cancellationToken));
                    });
            })
            .RequirePermission(
                ArtyPermissions.Poam.Manage);

        planGroup.MapPost(
            "/{planId:guid}/closeout",
            async (
                Guid organizationId,
                Guid planId,
                TransitionPoamPlanRequest request,
                TenantDbContextResolver resolver,
                PoamTenantService service,
                CancellationToken cancellationToken) =>
            {
                if (request.ToState is not (
                        PoamPlanStates.ReadyForCloseout or
                        PoamPlanStates.Active))
                {
                    return Results.BadRequest(
                        new
                        {
                            error =
                                "The requested transition is not a POA&M validation transition."
                        });
                }

                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        return Results.Ok(
                            await service.TransitionPlanAsync(
                                tenantDb,
                                organizationId,
                                planId,
                                request,
                                cancellationToken));
                    });
            })
            .RequirePermission(
                ArtyPermissions.Poam.Validate);

        planGroup.MapPost(
            "/{planId:guid}/closure",
            async (
                Guid organizationId,
                Guid planId,
                TransitionPoamPlanRequest request,
                TenantDbContextResolver resolver,
                PoamTenantService service,
                PoamCloseoutTenantService closeoutService,
                CancellationToken cancellationToken) =>
            {
                if (request.ToState is not (
                        PoamPlanStates.Closed or
                        PoamPlanStates.Expired))
                {
                    return Results.BadRequest(
                        new
                        {
                            error =
                                "The requested transition is not a POA&M closure transition."
                        });
                }

                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        if (request.ToState ==
                            PoamPlanStates.Closed)
                        {
                            return Results.Ok(
                                await closeoutService.ClosePlanAsync(
                                    tenantDb,
                                    organizationId,
                                    planId,
                                    new ClosePoamPlanRequest(
                                        request.ExpectedConcurrencyToken,
                                        request.Comment),
                                    cancellationToken));
                        }

                        return Results.Ok(
                            await service.TransitionPlanAsync(
                                tenantDb,
                                organizationId,
                                planId,
                                request,
                                cancellationToken));
                    });
            })
            .RequirePermission(
                ArtyPermissions.Poam.Close);

        planGroup.MapPost(
            "/{planId:guid}/archive",
            async (
                Guid organizationId,
                Guid planId,
                ArchivePoamPlanRequest request,
                TenantDbContextResolver resolver,
                PoamTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        return Results.Ok(
                            await service.ArchivePlanAsync(
                                tenantDb,
                                organizationId,
                                planId,
                                request,
                                restore: false,
                                cancellationToken));
                    });
            })
            .RequirePermission(
                ArtyPermissions.Poam.Manage);

        planGroup.MapPost(
            "/{planId:guid}/restore",
            async (
                Guid organizationId,
                Guid planId,
                ArchivePoamPlanRequest request,
                TenantDbContextResolver resolver,
                PoamTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        return Results.Ok(
                            await service.ArchivePlanAsync(
                                tenantDb,
                                organizationId,
                                planId,
                                request,
                                restore: true,
                                cancellationToken));
                    });
            })
            .RequirePermission(
                ArtyPermissions.Poam.Manage);

        planGroup.MapGet(
            "/{planId:guid}/items",
            async (
                Guid organizationId,
                Guid planId,
                bool includeArchived,
                TenantDbContextResolver resolver,
                PoamTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        return Results.Ok(
                            await service.ListItemsAsync(
                                tenantDb,
                                organizationId,
                                planId,
                                includeArchived,
                                cancellationToken));
                    });
            })
            .RequirePermission(
                ArtyPermissions.Poam.View);

        planGroup.MapPost(
            "/{planId:guid}/items",
            async (
                Guid organizationId,
                Guid planId,
                CreatePoamItemRequest request,
                TenantDbContextResolver resolver,
                PoamTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        return Results.Ok(
                            await service.CreateItemAsync(
                                tenantDb,
                                organizationId,
                                planId,
                                request,
                                cancellationToken));
                    });
            })
            .RequirePermission(
                ArtyPermissions.Poam.Manage);

        planGroup.MapPut(
            "/items/{itemId:guid}",
            async (
                Guid organizationId,
                Guid itemId,
                UpdatePoamItemRequest request,
                TenantDbContextResolver resolver,
                PoamTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        return Results.Ok(
                            await service.UpdateItemAsync(
                                tenantDb,
                                organizationId,
                                itemId,
                                request,
                                cancellationToken));
                    });
            })
            .RequirePermission(
                ArtyPermissions.Poam.Manage);

        planGroup.MapPost(
            "/items/{itemId:guid}/workflow",
            async (
                Guid organizationId,
                Guid itemId,
                TransitionPoamItemRequest request,
                TenantDbContextResolver resolver,
                PoamTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        return Results.Ok(
                            await service.TransitionItemAsync(
                                tenantDb,
                                organizationId,
                                itemId,
                                request,
                                cancellationToken));
                    });
            })
            .RequirePermission(
                ArtyPermissions.Poam.Manage);

        planGroup.MapPost(
            "/items/{itemId:guid}/milestones",
            async (
                Guid organizationId,
                Guid itemId,
                CreatePoamMilestoneRequest request,
                TenantDbContextResolver resolver,
                PoamTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        return Results.Ok(
                            await service.AddMilestoneAsync(
                                tenantDb,
                                organizationId,
                                itemId,
                                request,
                                cancellationToken));
                    });
            })
            .RequirePermission(
                ArtyPermissions.Poam.Manage);

        planGroup.MapPost(
            "/milestones/{milestoneId:guid}/workflow",
            async (
                Guid organizationId,
                Guid milestoneId,
                TransitionPoamMilestoneRequest request,
                TenantDbContextResolver resolver,
                PoamTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        return Results.Ok(
                            await service.TransitionMilestoneAsync(
                                tenantDb,
                                organizationId,
                                milestoneId,
                                request,
                                cancellationToken));
                    });
            })
            .RequirePermission(
                ArtyPermissions.Poam.Manage);

        planGroup.MapGet(
            "/{planId:guid}/evidence",
            async (
                Guid organizationId,
                Guid planId,
                bool includeRevoked,
                TenantDbContextResolver resolver,
                PoamCloseoutTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        return Results.Ok(
                            await service.ListEvidenceAsync(
                                tenantDb,
                                organizationId,
                                planId,
                                includeRevoked,
                                cancellationToken));
                    });
            })
            .RequirePermission(
                ArtyPermissions.Poam.View);

        planGroup.MapPost(
            "/{planId:guid}/evidence",
            async (
                Guid organizationId,
                Guid planId,
                CreatePoamEvidenceLinkRequest request,
                TenantDbContextResolver resolver,
                PoamCloseoutTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        return Results.Ok(
                            await service.AddEvidenceAsync(
                                tenantDb,
                                organizationId,
                                planId,
                                request,
                                cancellationToken));
                    });
            })
            .RequirePermission(
                ArtyPermissions.Poam.Manage);

        planGroup.MapPost(
            "/evidence/{evidenceLinkId:guid}/revoke",
            async (
                Guid organizationId,
                Guid evidenceLinkId,
                RevokePoamEvidenceLinkRequest request,
                TenantDbContextResolver resolver,
                PoamCloseoutTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        await service.RevokeEvidenceAsync(
                            tenantDb,
                            organizationId,
                            evidenceLinkId,
                            request,
                            cancellationToken);

                        return Results.NoContent();
                    });
            })
            .RequirePermission(
                ArtyPermissions.Poam.Manage);

        planGroup.MapGet(
            "/{planId:guid}/closeout-assessments",
            async (
                Guid organizationId,
                Guid planId,
                TenantDbContextResolver resolver,
                PoamCloseoutTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        return Results.Ok(
                            await service.ListCloseoutAssessmentsAsync(
                                tenantDb,
                                organizationId,
                                planId,
                                cancellationToken));
                    });
            })
            .RequirePermission(
                ArtyPermissions.Poam.View);

        planGroup.MapPost(
            "/{planId:guid}/closeout-assessments",
            async (
                Guid organizationId,
                Guid planId,
                RecordPoamCloseoutAssessmentRequest request,
                TenantDbContextResolver resolver,
                PoamCloseoutTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        return Results.Ok(
                            await service.RecordCloseoutAssessmentAsync(
                                tenantDb,
                                organizationId,
                                planId,
                                request,
                                cancellationToken));
                    });
            })
            .RequirePermission(
                ArtyPermissions.Poam.Validate);
        planGroup.MapGet(
            "/{planId:guid}/history",
            async (
                Guid organizationId,
                Guid planId,
                TenantDbContextResolver resolver,
                PoamTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        return Results.Ok(
                            await service.GetHistoryAsync(
                                tenantDb,
                                organizationId,
                                planId,
                                cancellationToken));
                    });
            })
            .RequirePermission(
                ArtyPermissions.Poam.View);
    }

    private static async Task<IResult>
        ExecuteAsync(
            Func<Task<IResult>> operation)
    {
        try
        {
            return await operation();
        }
        catch (PoamTenantException exception)
        {
            return Results.Problem(
                detail:
                    exception.Message,
                statusCode:
                    exception.StatusCode);
        }
    }
}