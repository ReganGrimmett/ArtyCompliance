using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Frameworks;
using Arty.Api.Services;
using Arty.Application.Security;
using Microsoft.AspNetCore.Routing;

namespace Arty.Api.Endpoints;

public static partial class FrameworksEndpoints
{
    /*
     * STEP238HB_READ_ONLY_DRILLDOWN_ROUTES
     *
     * All routes use framework.view. They expose canonical read
     * projections only and never mutate Framework source content,
     * lifecycle state, or downstream historical relationships.
     */
    private static void MapFrameworkDrilldownEndpoints(
        RouteGroupBuilder group)
    {
        group.MapGet(
                "/{frameworkId:guid}/workspace",
                GetFrameworkDrilldownWorkspaceAsync)
            .RequirePermission(
                ArtyPermissions.Framework.View);

        group.MapGet(
                "/{frameworkId:guid}/versions/{versionId:guid}/hierarchy",
                GetFrameworkDrilldownHierarchyAsync)
            .RequirePermission(
                ArtyPermissions.Framework.View);

        group.MapGet(
                "/{frameworkId:guid}/versions/{versionId:guid}/nodes/{nodeId:guid}",
                GetFrameworkDrilldownNodeAsync)
            .RequirePermission(
                ArtyPermissions.Framework.View);

        group.MapGet(
                "/{frameworkId:guid}/versions/{versionId:guid}/relationships",
                GetFrameworkDrilldownRelationshipsAsync)
            .RequirePermission(
                ArtyPermissions.Framework.View);

        group.MapGet(
                "/{frameworkId:guid}/versions/{versionId:guid}/usage",
                GetFrameworkDrilldownUsageAsync)
            .RequirePermission(
                ArtyPermissions.Framework.View);
    }

    private static async Task<IResult>
        GetFrameworkDrilldownWorkspaceAsync(
            Guid organizationId,
            Guid frameworkId,
            Guid? versionId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new FrameworkDrilldownTenantService(
                db);

        return
            await ExecuteFrameworkDrilldownAsync(
                () =>
                    service.GetOverviewAsync(
                        frameworkId,
                        versionId,
                        cancellationToken));
    }

    private static async Task<IResult>
        GetFrameworkDrilldownHierarchyAsync(
            Guid organizationId,
            Guid frameworkId,
            Guid versionId,
            Guid? parentNodeId,
            bool? searchAll,
            string? search,
            string? canonicalType,
            string? sortBy,
            string? sortDirection,
            int? page,
            int? pageSize,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new FrameworkDrilldownTenantService(
                db);

        return
            await ExecuteFrameworkDrilldownAsync(
                () =>
                    service.GetHierarchyAsync(
                        frameworkId,
                        versionId,
                        new FrameworkDrilldownHierarchyQuery(
                            parentNodeId,
                            searchAll ??
                                false,
                            search,
                            canonicalType,
                            sortBy,
                            sortDirection,
                            page,
                            pageSize),
                        cancellationToken));
    }

    private static async Task<IResult>
        GetFrameworkDrilldownNodeAsync(
            Guid organizationId,
            Guid frameworkId,
            Guid versionId,
            Guid nodeId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new FrameworkDrilldownTenantService(
                db);

        return
            await ExecuteFrameworkDrilldownAsync(
                () =>
                    service.GetNodeAsync(
                        frameworkId,
                        versionId,
                        nodeId,
                        cancellationToken));
    }

    private static async Task<IResult>
        GetFrameworkDrilldownRelationshipsAsync(
            Guid organizationId,
            Guid frameworkId,
            Guid versionId,
            Guid? logicalNodeId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new FrameworkDrilldownTenantService(
                db);

        return
            await ExecuteFrameworkDrilldownAsync(
                () =>
                    service.GetRelationshipsAsync(
                        frameworkId,
                        versionId,
                        logicalNodeId,
                        cancellationToken));
    }

    private static async Task<IResult>
        GetFrameworkDrilldownUsageAsync(
            Guid organizationId,
            Guid frameworkId,
            Guid versionId,
            Guid? logicalNodeId,
            string? search,
            string? status,
            string? assessmentType,
            string? sortBy,
            string? sortDirection,
            int? page,
            int? pageSize,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new FrameworkDrilldownTenantService(
                db);

        return
            await ExecuteFrameworkDrilldownAsync(
                () =>
                    service.GetUsageAsync(
                        frameworkId,
                        versionId,
                        new FrameworkDrilldownUsageQuery(
                            logicalNodeId,
                            search,
                            status,
                            assessmentType,
                            sortBy,
                            sortDirection,
                            page,
                            pageSize),
                        cancellationToken));
    }

    private static async Task<IResult>
        ExecuteFrameworkDrilldownAsync<T>(
            Func<Task<T>> operation)
    {
        try
        {
            return Results.Ok(
                await operation());
        }
        catch (
            FrameworkDrilldownNotFoundException
                exception)
        {
            return Results.NotFound(
                new
                {
                    error =
                        exception.Message
                });
        }
        catch (
            FrameworkDrilldownValidationException
                exception)
        {
            return Results.BadRequest(
                new
                {
                    code =
                        exception.Code,

                    error =
                        exception.Message
                });
        }
    }
}