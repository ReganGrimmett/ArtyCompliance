using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Services;
using Arty.Api.Services.Authority;
using Arty.Api.Services.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Endpoints;

public static class
    ComplianceOperationsInventoryReadEndpoints
{
    public static IEndpointRouteBuilder
        MapComplianceOperationsInventoryReadEndpoints(
            this IEndpointRouteBuilder app)
    {
        app.MapGet(
                "/api/compliance-operations/targets/{targetKind}/{targetId:guid}/inventory/overview",
                GetOverviewAsync)
            .RequirePermission(
                P.Workspace.View);

        app.MapGet(
                "/api/compliance-operations/targets/{targetKind}/{targetId:guid}/inventory/users",
                ListUsersAsync)
            .RequirePermission(
                P.Workspace.View);

        app.MapGet(
                "/api/compliance-operations/targets/{targetKind}/{targetId:guid}/inventory/users/{userId:guid}",
                GetUserDetailAsync)
            .RequirePermission(
                P.Workspace.View);

        app.MapGet(
                "/api/compliance-operations/targets/{targetKind}/{targetId:guid}/inventory/devices",
                ListDevicesAsync)
            .RequirePermission(
                P.Workspace.View);

        app.MapGet(
                "/api/compliance-operations/targets/{targetKind}/{targetId:guid}/inventory/devices/{deviceId:guid}",
                GetDeviceDetailAsync)
            .RequirePermission(
                P.Workspace.View);
        app.MapGet(
                "/api/compliance-operations/targets/{targetKind}/{targetId:guid}/inventory/groups",
                ListGroupsAsync)
            .RequirePermission(
                P.Workspace.View);

        app.MapGet(
                "/api/compliance-operations/targets/{targetKind}/{targetId:guid}/inventory/groups/{groupId:guid}",
                GetGroupDetailAsync)
            .RequirePermission(
                P.Workspace.View);

        app.MapGet(
                "/api/compliance-operations/targets/{targetKind}/{targetId:guid}/inventory/privileged-access",
                ListPrivilegedAccessAsync)
            .RequirePermission(
                P.Workspace.View);

        app.MapGet(
                "/api/compliance-operations/targets/{targetKind}/{targetId:guid}/inventory/privileged-access/{assignmentId:guid}",
                GetPrivilegedAccessDetailAsync)
            .RequirePermission(
                P.Workspace.View);
        return app;
    }

    private static async Task<IResult>
        ListGroupsAsync(
            string targetKind,
            Guid targetId,
            string? search,
            string? groupTypes,
            string? membershipTypes,
            bool? roleAssignableOnly,
            bool? securityEnabledOnly,
            bool? privilegedOnly,
            bool? pendingReviewOnly,
            int? page,
            int? pageSize,
            string? sort,
            string? direction,
            ComplianceOperationsAccessService accessService,
            TenantDbContextResolver resolver,
            HttpContext http,
            CancellationToken cancellationToken)
    {
        http.Response.Headers.CacheControl =
            "no-store";

        try
        {
            var service =
                new ComplianceOperationsGroupsPrivilegedReadApiService(
                    accessService,
                    resolver);

            return Results.Ok(
                await service.ListGroupsAsync(
                    new ComplianceOperationsTarget(
                        targetKind,
                        targetId),
                    new ComplianceOperationsGroupsListQuery(
                        search,
                        groupTypes,
                        membershipTypes,
                        roleAssignableOnly ?? false,
                        securityEnabledOnly ?? false,
                        privilegedOnly ?? false,
                        pendingReviewOnly ?? false,
                        page ?? 1,
                        pageSize ?? 25,
                        sort,
                        direction),
                    cancellationToken));
        }
        catch (
            ComplianceOperationsGroupsPrivilegedReadException exception)
        {
            return Results.Problem(
                statusCode:
                    exception.StatusCode,
                title:
                    exception.Message,
                extensions:
                    new Dictionary<string, object?>
                    {
                        ["code"] =
                            exception.Code
                    });
        }
        catch (
            ComplianceOperationsAccessException exception)
        {
            return Results.Problem(
                statusCode:
                    exception.StatusCode,
                title:
                    exception.Message,
                extensions:
                    new Dictionary<string, object?>
                    {
                        ["code"] =
                            exception.Code
                    });
        }
        catch (
            OrganizationDataAuthorityUnavailableException)
        {
            return Results.Problem(
                statusCode:
                    StatusCodes.Status409Conflict,
                title:
                    "The target data authority is not available.",
                extensions:
                    new Dictionary<string, object?>
                    {
                        ["code"] =
                            "compliance.authority_unavailable"
                    });
        }
    }

    private static async Task<IResult>
        GetGroupDetailAsync(
            string targetKind,
            Guid targetId,
            Guid groupId,
            ComplianceOperationsAccessService accessService,
            TenantDbContextResolver resolver,
            HttpContext http,
            CancellationToken cancellationToken)
    {
        http.Response.Headers.CacheControl =
            "no-store";

        try
        {
            var service =
                new ComplianceOperationsGroupsPrivilegedReadApiService(
                    accessService,
                    resolver);

            return Results.Ok(
                await service.GetGroupDetailAsync(
                    new ComplianceOperationsTarget(
                        targetKind,
                        targetId),
                    groupId,
                    cancellationToken));
        }
        catch (
            ComplianceOperationsGroupsPrivilegedReadException exception)
        {
            return Results.Problem(
                statusCode:
                    exception.StatusCode,
                title:
                    exception.Message,
                extensions:
                    new Dictionary<string, object?>
                    {
                        ["code"] =
                            exception.Code
                    });
        }
        catch (
            ComplianceOperationsAccessException exception)
        {
            return Results.Problem(
                statusCode:
                    exception.StatusCode,
                title:
                    exception.Message,
                extensions:
                    new Dictionary<string, object?>
                    {
                        ["code"] =
                            exception.Code
                    });
        }
        catch (
            OrganizationDataAuthorityUnavailableException)
        {
            return Results.Problem(
                statusCode:
                    StatusCodes.Status409Conflict,
                title:
                    "The target data authority is not available.",
                extensions:
                    new Dictionary<string, object?>
                    {
                        ["code"] =
                            "compliance.authority_unavailable"
                    });
        }
    }

    private static async Task<IResult>
        ListPrivilegedAccessAsync(
            string targetKind,
            Guid targetId,
            string? search,
            string? assignmentStates,
            string? assignmentPaths,
            bool? pimOnly,
            bool? pendingReviewOnly,
            int? page,
            int? pageSize,
            string? sort,
            string? direction,
            ComplianceOperationsAccessService accessService,
            TenantDbContextResolver resolver,
            HttpContext http,
            CancellationToken cancellationToken)
    {
        http.Response.Headers.CacheControl =
            "no-store";

        try
        {
            var service =
                new ComplianceOperationsGroupsPrivilegedReadApiService(
                    accessService,
                    resolver);

            return Results.Ok(
                await service.ListPrivilegedAccessAsync(
                    new ComplianceOperationsTarget(
                        targetKind,
                        targetId),
                    new ComplianceOperationsPrivilegedAccessListQuery(
                        search,
                        assignmentStates,
                        assignmentPaths,
                        pimOnly ?? false,
                        pendingReviewOnly ?? false,
                        page ?? 1,
                        pageSize ?? 25,
                        sort,
                        direction),
                    cancellationToken));
        }
        catch (
            ComplianceOperationsGroupsPrivilegedReadException exception)
        {
            return Results.Problem(
                statusCode:
                    exception.StatusCode,
                title:
                    exception.Message,
                extensions:
                    new Dictionary<string, object?>
                    {
                        ["code"] =
                            exception.Code
                    });
        }
        catch (
            ComplianceOperationsAccessException exception)
        {
            return Results.Problem(
                statusCode:
                    exception.StatusCode,
                title:
                    exception.Message,
                extensions:
                    new Dictionary<string, object?>
                    {
                        ["code"] =
                            exception.Code
                    });
        }
        catch (
            OrganizationDataAuthorityUnavailableException)
        {
            return Results.Problem(
                statusCode:
                    StatusCodes.Status409Conflict,
                title:
                    "The target data authority is not available.",
                extensions:
                    new Dictionary<string, object?>
                    {
                        ["code"] =
                            "compliance.authority_unavailable"
                    });
        }
    }

    private static async Task<IResult>
        GetPrivilegedAccessDetailAsync(
            string targetKind,
            Guid targetId,
            Guid assignmentId,
            ComplianceOperationsAccessService accessService,
            TenantDbContextResolver resolver,
            HttpContext http,
            CancellationToken cancellationToken)
    {
        http.Response.Headers.CacheControl =
            "no-store";

        try
        {
            var service =
                new ComplianceOperationsGroupsPrivilegedReadApiService(
                    accessService,
                    resolver);

            return Results.Ok(
                await service.GetPrivilegedAccessDetailAsync(
                    new ComplianceOperationsTarget(
                        targetKind,
                        targetId),
                    assignmentId,
                    cancellationToken));
        }
        catch (
            ComplianceOperationsGroupsPrivilegedReadException exception)
        {
            return Results.Problem(
                statusCode:
                    exception.StatusCode,
                title:
                    exception.Message,
                extensions:
                    new Dictionary<string, object?>
                    {
                        ["code"] =
                            exception.Code
                    });
        }
        catch (
            ComplianceOperationsAccessException exception)
        {
            return Results.Problem(
                statusCode:
                    exception.StatusCode,
                title:
                    exception.Message,
                extensions:
                    new Dictionary<string, object?>
                    {
                        ["code"] =
                            exception.Code
                    });
        }
        catch (
            OrganizationDataAuthorityUnavailableException)
        {
            return Results.Problem(
                statusCode:
                    StatusCodes.Status409Conflict,
                title:
                    "The target data authority is not available.",
                extensions:
                    new Dictionary<string, object?>
                    {
                        ["code"] =
                            "compliance.authority_unavailable"
                    });
        }
    }
    private static async Task<IResult>
        GetDeviceDetailAsync(
            string targetKind,
            Guid targetId,
            Guid deviceId,
            ComplianceOperationsAccessService accessService,
            TenantDbContextResolver resolver,
            HttpContext http,
            CancellationToken cancellationToken)
    {
        http.Response.Headers.CacheControl =
            "no-store";

        try
        {
            var service =
                new ComplianceOperationsDevicesReadApiService(
                    accessService,
                    resolver);

            return Results.Ok(
                await service.GetDetailAsync(
                    new ComplianceOperationsTarget(
                        targetKind,
                        targetId),
                    deviceId,
                    cancellationToken));
        }
        catch (
            ComplianceOperationsDevicesReadException exception)
        {
            return Results.Problem(
                statusCode:
                    exception.StatusCode,
                title:
                    exception.Message,
                extensions:
                    new Dictionary<string, object?>
                    {
                        ["code"] =
                            exception.Code
                    });
        }
        catch (
            ComplianceOperationsAccessException exception)
        {
            return Results.Problem(
                statusCode:
                    exception.StatusCode,
                title:
                    exception.Message,
                extensions:
                    new Dictionary<string, object?>
                    {
                        ["code"] =
                            exception.Code
                    });
        }
        catch (
            OrganizationDataAuthorityUnavailableException)
        {
            return Results.Problem(
                statusCode:
                    StatusCodes.Status409Conflict,
                title:
                    "The target data authority is not available.",
                extensions:
                    new Dictionary<string, object?>
                    {
                        ["code"] =
                            "compliance.authority_unavailable"
                    });
        }
    }

    private static async Task<IResult>
        ListDevicesAsync(
            string targetKind,
            Guid targetId,
            string? search,
            string? classificationKeys,
            string? operatingSystems,
            string? missingSourceKeys,
            bool? inactiveOnly,
            bool? pendingReviewOnly,
            int? page,
            int? pageSize,
            string? sort,
            string? direction,
            ComplianceOperationsAccessService accessService,
            TenantDbContextResolver resolver,
            HttpContext http,
            CancellationToken cancellationToken)
    {
        http.Response.Headers.CacheControl =
            "no-store";

        try
        {
            var service =
                new ComplianceOperationsDevicesReadApiService(
                    accessService,
                    resolver);

            return Results.Ok(
                await service.ListAsync(
                    new ComplianceOperationsTarget(
                        targetKind,
                        targetId),
                    new ComplianceOperationsDevicesListQuery(
                        search,
                        classificationKeys,
                        operatingSystems,
                        missingSourceKeys,
                        inactiveOnly ?? false,
                        pendingReviewOnly ?? false,
                        page ?? 1,
                        pageSize ?? 25,
                        sort,
                        direction),
                    cancellationToken));
        }
        catch (
            ComplianceOperationsDevicesReadException exception)
        {
            return Results.Problem(
                statusCode:
                    exception.StatusCode,
                title:
                    exception.Message,
                extensions:
                    new Dictionary<string, object?>
                    {
                        ["code"] =
                            exception.Code
                    });
        }
        catch (
            ComplianceOperationsAccessException exception)
        {
            return Results.Problem(
                statusCode:
                    exception.StatusCode,
                title:
                    exception.Message,
                extensions:
                    new Dictionary<string, object?>
                    {
                        ["code"] =
                            exception.Code
                    });
        }
        catch (
            OrganizationDataAuthorityUnavailableException)
        {
            return Results.Problem(
                statusCode:
                    StatusCodes.Status409Conflict,
                title:
                    "The target data authority is not available.",
                extensions:
                    new Dictionary<string, object?>
                    {
                        ["code"] =
                            "compliance.authority_unavailable"
                    });
        }
    }
    private static async Task<IResult>
        GetUserDetailAsync(
            string targetKind,
            Guid targetId,
            Guid userId,
            ComplianceOperationsAccessService accessService,
            TenantDbContextResolver resolver,
            HttpContext http,
            CancellationToken cancellationToken)
    {
        http.Response.Headers.CacheControl =
            "no-store";

        try
        {
            var service =
                new ComplianceOperationsUsersReadApiService(
                    accessService,
                    resolver);

            return Results.Ok(
                await service.GetDetailAsync(
                    new ComplianceOperationsTarget(
                        targetKind,
                        targetId),
                    userId,
                    cancellationToken));
        }
        catch (
            ComplianceOperationsUsersReadException exception)
        {
            return Results.Problem(
                statusCode:
                    exception.StatusCode,
                title:
                    exception.Message,
                extensions:
                    new Dictionary<string, object?>
                    {
                        ["code"] =
                            exception.Code
                    });
        }
        catch (
            ComplianceOperationsAccessException exception)
        {
            return Results.Problem(
                statusCode:
                    exception.StatusCode,
                title:
                    exception.Message,
                extensions:
                    new Dictionary<string, object?>
                    {
                        ["code"] =
                            exception.Code
                    });
        }
        catch (
            OrganizationDataAuthorityUnavailableException)
        {
            return Results.Problem(
                statusCode:
                    StatusCodes.Status409Conflict,
                title:
                    "The target data authority is not available.",
                extensions:
                    new Dictionary<string, object?>
                    {
                        ["code"] =
                            "compliance.authority_unavailable"
                    });
        }
    }

    private static async Task<IResult>
        ListUsersAsync(
            string targetKind,
            Guid targetId,
            string? search,
            string? statuses,
            string? userTypes,
            string? classificationKeys,
            string? departments,
            bool? inactiveOnly,
            bool? pendingReviewOnly,
            int? page,
            int? pageSize,
            string? sort,
            string? direction,
            ComplianceOperationsAccessService accessService,
            TenantDbContextResolver resolver,
            HttpContext http,
            CancellationToken cancellationToken)
    {
        http.Response.Headers.CacheControl =
            "no-store";

        try
        {
            var service =
                new ComplianceOperationsUsersReadApiService(
                    accessService,
                    resolver);

            return Results.Ok(
                await service.ListAsync(
                    new ComplianceOperationsTarget(
                        targetKind,
                        targetId),
                    new ComplianceOperationsUsersListQuery(
                        search,
                        statuses,
                        userTypes,
                        classificationKeys,
                        departments,
                        inactiveOnly ?? false,
                        pendingReviewOnly ?? false,
                        page ?? 1,
                        pageSize ?? 25,
                        sort,
                        direction),
                    cancellationToken));
        }
        catch (
            ComplianceOperationsUsersReadException exception)
        {
            return Results.Problem(
                statusCode:
                    exception.StatusCode,
                title:
                    exception.Message,
                extensions:
                    new Dictionary<string, object?>
                    {
                        ["code"] =
                            exception.Code
                    });
        }
        catch (
            ComplianceOperationsAccessException exception)
        {
            return Results.Problem(
                statusCode:
                    exception.StatusCode,
                title:
                    exception.Message,
                extensions:
                    new Dictionary<string, object?>
                    {
                        ["code"] =
                            exception.Code
                    });
        }
        catch (
            OrganizationDataAuthorityUnavailableException)
        {
            return Results.Problem(
                statusCode:
                    StatusCodes.Status409Conflict,
                title:
                    "The target data authority is not available.",
                extensions:
                    new Dictionary<string, object?>
                    {
                        ["code"] =
                            "compliance.authority_unavailable"
                    });
        }
    }

    private static async Task<IResult>
        GetOverviewAsync(
            string targetKind,
            Guid targetId,
            ComplianceOperationsAccessService accessService,
            TenantDbContextResolver resolver,
            HttpContext http,
            CancellationToken cancellationToken)
    {
        http.Response.Headers.CacheControl =
            "no-store";

        try
        {
            var service =
                new ComplianceOperationsInventoryOverviewService(
                    accessService,
                    resolver);

            return Results.Ok(
                await service.GetAsync(
                    new ComplianceOperationsTarget(
                        targetKind,
                        targetId),
                    cancellationToken));
        }
        catch (
            ComplianceOperationsAccessException exception)
        {
            return Results.Problem(
                statusCode:
                    exception.StatusCode,
                title:
                    exception.Message,
                extensions:
                    new Dictionary<string, object?>
                    {
                        ["code"] =
                            exception.Code
                    });
        }
        catch (
            OrganizationDataAuthorityUnavailableException)
        {
            return Results.Problem(
                statusCode:
                    StatusCodes.Status409Conflict,
                title:
                    "The target data authority is not available.",
                extensions:
                    new Dictionary<string, object?>
                    {
                        ["code"] =
                            "compliance.authority_unavailable"
                    });
        }
    }
}