using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Findings;
using Arty.Api.Services;
using Arty.Application.Findings;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Endpoints;

public static class FindingEndpoints
{
    public static void MapFindingEndpoints(
        this WebApplication app)
    {
        var assessmentGroup =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/findings");

        assessmentGroup.MapGet(
            "",
            async (
                Guid organizationId,
                Guid assessmentId,
                bool includeArchived,
                TenantDbContextResolver resolver,
                FindingTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        var findings =
                            await service.ListAsync(
                                tenantDb,
                                organizationId,
                                assessmentId,
                                includeArchived,
                                cancellationToken);

                        return Results.Ok(
                            findings);
                    });
            })
            .RequirePermission(
                ArtyPermissions.Finding.View);

        assessmentGroup.MapPost(
            "",
            async (
                Guid organizationId,
                Guid assessmentId,
                CreateAssessmentFindingRequest request,
                TenantDbContextResolver resolver,
                FindingTenantService service,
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

                        var finding =
                            await service.CreateAsync(
                                tenantDb,
                                organizationId,
                                request,
                                cancellationToken);

                        return Results.Created(
                            $"/api/organizations/{organizationId}/findings/{finding.FindingId}",
                            finding);
                    });
            })
            .RequirePermission(
                ArtyPermissions.Finding.Create);

        var findingGroup =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/findings");

        findingGroup.MapGet(
            "/{findingId:guid}",
            async (
                Guid organizationId,
                Guid findingId,
                TenantDbContextResolver resolver,
                FindingTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        var finding =
                            await service.GetAsync(
                                tenantDb,
                                organizationId,
                                findingId,
                                cancellationToken);

                        return finding is null
                            ? Results.NotFound(
                                new
                                {
                                    error =
                                        "Finding was not found."
                                })
                            : Results.Ok(
                                finding);
                    });
            })
            .RequirePermission(
                ArtyPermissions.Finding.View);

        findingGroup.MapPut(
            "/{findingId:guid}",
            async (
                Guid organizationId,
                Guid findingId,
                UpdateAssessmentFindingRequest request,
                TenantDbContextResolver resolver,
                FindingTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        var finding =
                            await service.UpdateAsync(
                                tenantDb,
                                organizationId,
                                findingId,
                                request,
                                cancellationToken);

                        return Results.Ok(
                            finding);
                    });
            })
            .RequirePermission(
                ArtyPermissions.Finding.Manage);

        /*
         * Author/contributor workflow only:
         * Open -> UnderReview
         * UnderReview -> Open
         */
        findingGroup.MapPost(
            "/{findingId:guid}/workflow",
            async (
                Guid organizationId,
                Guid findingId,
                TransitionAssessmentFindingRequest request,
                TenantDbContextResolver resolver,
                FindingTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        var current =
                            await service.GetAsync(
                                tenantDb,
                                organizationId,
                                findingId,
                                cancellationToken);

                        if (current is null)
                        {
                            return Results.NotFound(
                                new
                                {
                                    error =
                                        "Finding was not found."
                                });
                        }

                        if (!IsManageTransition(
                                current.LifecycleState,
                                request.ToState))
                        {
                            return Results.BadRequest(
                                new
                                {
                                    error =
                                        "The requested lifecycle transition requires review or closure authority."
                                });
                        }

                        var result =
                            await service.TransitionAsync(
                                tenantDb,
                                organizationId,
                                findingId,
                                request,
                                cancellationToken);

                        return Results.Ok(
                            result);
                    });
            })
            .RequirePermission(
                ArtyPermissions.Finding.Manage);

        /*
         * Review authority:
         * Open -> Resolved
         * UnderReview -> Resolved
         * Resolved -> Open
         */
        findingGroup.MapPost(
            "/{findingId:guid}/resolution",
            async (
                Guid organizationId,
                Guid findingId,
                TransitionAssessmentFindingRequest request,
                TenantDbContextResolver resolver,
                FindingTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        var current =
                            await service.GetAsync(
                                tenantDb,
                                organizationId,
                                findingId,
                                cancellationToken);

                        if (current is null)
                        {
                            return Results.NotFound(
                                new
                                {
                                    error =
                                        "Finding was not found."
                                });
                        }

                        if (!IsReviewTransition(
                                current.LifecycleState,
                                request.ToState))
                        {
                            return Results.BadRequest(
                                new
                                {
                                    error =
                                        "The requested transition is not a review resolution transition."
                                });
                        }

                        var result =
                            await service.TransitionAsync(
                                tenantDb,
                                organizationId,
                                findingId,
                                request,
                                cancellationToken);

                        return Results.Ok(
                            result);
                    });
            })
            .RequirePermission(
                ArtyPermissions.Finding.Review);

        /*
         * Closure authority is intentionally
         * independent from review authority:
         * Resolved -> Closed
         * Closed -> Open
         */
        findingGroup.MapPost(
            "/{findingId:guid}/closure",
            async (
                Guid organizationId,
                Guid findingId,
                TransitionAssessmentFindingRequest request,
                TenantDbContextResolver resolver,
                FindingTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        var current =
                            await service.GetAsync(
                                tenantDb,
                                organizationId,
                                findingId,
                                cancellationToken);

                        if (current is null)
                        {
                            return Results.NotFound(
                                new
                                {
                                    error =
                                        "Finding was not found."
                                });
                        }

                        if (!IsClosureTransition(
                                current.LifecycleState,
                                request.ToState))
                        {
                            return Results.BadRequest(
                                new
                                {
                                    error =
                                        "The requested transition is not a closure transition."
                                });
                        }

                        var result =
                            await service.TransitionAsync(
                                tenantDb,
                                organizationId,
                                findingId,
                                request,
                                cancellationToken);

                        return Results.Ok(
                            result);
                    });
            })
            .RequirePermission(
                ArtyPermissions.Finding.Close);

        findingGroup.MapPost(
            "/{findingId:guid}/archive",
            async (
                Guid organizationId,
                Guid findingId,
                ArchiveAssessmentFindingRequest request,
                TenantDbContextResolver resolver,
                FindingTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        var result =
                            await service.ArchiveAsync(
                                tenantDb,
                                organizationId,
                                findingId,
                                request,
                                cancellationToken);

                        return Results.Ok(
                            result);
                    });
            })
            .RequirePermission(
                ArtyPermissions.Finding.Manage);

        findingGroup.MapPost(
            "/{findingId:guid}/restore",
            async (
                Guid organizationId,
                Guid findingId,
                ArchiveAssessmentFindingRequest request,
                TenantDbContextResolver resolver,
                FindingTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        var result =
                            await service.RestoreAsync(
                                tenantDb,
                                organizationId,
                                findingId,
                                request,
                                cancellationToken);

                        return Results.Ok(
                            result);
                    });
            })
            .RequirePermission(
                ArtyPermissions.Finding.Manage);

        findingGroup.MapGet(
            "/{findingId:guid}/links",
            async (
                Guid organizationId,
                Guid findingId,
                TenantDbContextResolver resolver,
                FindingTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        var finding =
                            await service.GetAsync(
                                tenantDb,
                                organizationId,
                                findingId,
                                cancellationToken);

                        if (finding is null)
                        {
                            return Results.NotFound(
                                new
                                {
                                    error =
                                        "Finding was not found."
                                });
                        }

                        var links =
                            await tenantDb
                                .Set<AssessmentFindingLink>()
                                .AsNoTracking()
                                .Where(
                                    x =>
                                        x.FindingId ==
                                            findingId)
                                .OrderBy(
                                    x => x.SortOrder)
                                .ThenBy(
                                    x => x.CreatedAtUtc)
                                .ToListAsync(
                                    cancellationToken);

                        return Results.Ok(
                            links);
                    });
            })
            .RequirePermission(
                ArtyPermissions.Finding.View);

        findingGroup.MapPost(
            "/{findingId:guid}/links",
            async (
                Guid organizationId,
                Guid findingId,
                CreateAssessmentFindingLinkRequest request,
                TenantDbContextResolver resolver,
                FindingTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        var link =
                            await service.AddLinkAsync(
                                tenantDb,
                                organizationId,
                                findingId,
                                request,
                                cancellationToken);

                        return Results.Created(
                            $"/api/organizations/{organizationId}/findings/{findingId}/links/{link.Id}",
                            link);
                    });
            })
            .RequirePermission(
                ArtyPermissions.Finding.Manage);

        findingGroup.MapDelete(
            "/{findingId:guid}/links/{linkId:guid}",
            async (
                Guid organizationId,
                Guid findingId,
                Guid linkId,
                Guid expectedConcurrencyToken,
                TenantDbContextResolver resolver,
                FindingTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        await service.RemoveLinkAsync(
                            tenantDb,
                            organizationId,
                            findingId,
                            linkId,
                            expectedConcurrencyToken,
                            cancellationToken);

                        return Results.NoContent();
                    });
            })
            .RequirePermission(
                ArtyPermissions.Finding.Manage);

        findingGroup.MapGet(
            "/{findingId:guid}/history",
            async (
                Guid organizationId,
                Guid findingId,
                TenantDbContextResolver resolver,
                FindingTenantService service,
                CancellationToken cancellationToken) =>
            {
                return await ExecuteAsync(
                    async () =>
                    {
                        await using var tenantDb =
                            await resolver.CreateAsync(
                                organizationId,
                                cancellationToken);

                        var history =
                            await service.GetHistoryAsync(
                                tenantDb,
                                organizationId,
                                findingId,
                                cancellationToken);

                        return Results.Ok(
                            history);
                    });
            })
            .RequirePermission(
                ArtyPermissions.Finding.View);
    }

    private static bool IsManageTransition(
        string fromState,
        string toState) =>
        (fromState ==
            FindingLifecycleStates.Open &&
         toState ==
            FindingLifecycleStates.UnderReview) ||
        (fromState ==
            FindingLifecycleStates.UnderReview &&
         toState ==
            FindingLifecycleStates.Open);

    private static bool IsReviewTransition(
        string fromState,
        string toState) =>
        ((fromState ==
              FindingLifecycleStates.Open ||
          fromState ==
              FindingLifecycleStates.UnderReview) &&
         toState ==
            FindingLifecycleStates.Resolved) ||
        (fromState ==
            FindingLifecycleStates.Resolved &&
         toState ==
            FindingLifecycleStates.Open);

    private static bool IsClosureTransition(
        string fromState,
        string toState) =>
        (fromState ==
            FindingLifecycleStates.Resolved &&
         toState ==
            FindingLifecycleStates.Closed) ||
        (fromState ==
            FindingLifecycleStates.Closed &&
         toState ==
            FindingLifecycleStates.Open);

    private static async Task<IResult>
        ExecuteAsync(
            Func<Task<IResult>> operation)
    {
        try
        {
            return await operation();
        }
        catch (FindingTenantException exception)
        {
            return Results.Problem(
                detail:
                    exception.Message,
                statusCode:
                    exception.StatusCode);
        }
    }
}