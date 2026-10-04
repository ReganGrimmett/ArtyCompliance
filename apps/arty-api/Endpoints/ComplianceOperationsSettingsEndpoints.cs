using Arty.Api.Authorization;
using Arty.Api.Services;
using Arty.Api.Data;
using Arty.Api.Data.Tenant;
using Arty.Api.Services.Authority;
using Arty.Api.Services.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Arty.Application.Security;
using Arty.Contracts.ComplianceOperations;

namespace Arty.Api.Endpoints;

public static class ComplianceOperationsSettingsEndpoints
{
    public static IEndpointRouteBuilder
        MapComplianceOperationsSettingsEndpoints(
            this IEndpointRouteBuilder app)
    {
        var group =
            app.MapGroup(
                "/api/compliance-operations/targets/{targetKind}/{targetId:guid}/settings");

        group.MapGet(
                "",
                GetBundleAsync)
            .RequirePermission(
                ArtyPermissions
                    .ComplianceOperations
                    .Workspace
                    .View);

        group.MapGet(
                "/{sectionKey}",
                GetSectionAsync)
            .RequirePermission(
                ArtyPermissions
                    .ComplianceOperations
                    .Workspace
                    .View);

        group.MapPut(
                "/{sectionKey}",
                UpdateSectionAsync)
            .RequirePermission(
                ArtyPermissions
                    .ComplianceOperations
                    .Workspace
                    .View);

        group.MapGet(
                "/{sectionKey}/selectors/principals",
                ListPrincipalSelectorAsync)
            .RequirePermission(
                ArtyPermissions
                    .ComplianceOperations
                    .Workspace
                    .View);

        group.MapGet(
                "/{sectionKey}/selectors/inventory",
                ListInventorySelectorAsync)
            .RequirePermission(
                ArtyPermissions
                    .ComplianceOperations
                    .Workspace
                    .View);

        group.MapGet(
                "/{sectionKey}/selectors/source-connections",
                ListSourceConnectionSelectorAsync)
            .RequirePermission(
                ArtyPermissions
                    .ComplianceOperations
                    .Workspace
                    .View);

        return app;
    }

    private static async Task<IResult> GetBundleAsync(
        string targetKind,
        Guid targetId,
        ComplianceOperationsSettingsService service,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        http.Response.Headers.CacheControl =
            "no-store";

        return await ExecuteAsync(
            () =>
                service.GetBundleAsync(
                    new ComplianceOperationsTarget(
                        targetKind,
                        targetId),
                    cancellationToken));
    }

    private static async Task<IResult> GetSectionAsync(
        string targetKind,
        Guid targetId,
        string sectionKey,
        ComplianceOperationsSettingsService service,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        http.Response.Headers.CacheControl =
            "no-store";

        return await ExecuteAsync(
            () =>
                service.GetSectionAsync(
                    new ComplianceOperationsTarget(
                        targetKind,
                        targetId),
                    sectionKey,
                    cancellationToken));
    }

    private static async Task<IResult>
        ListPrincipalSelectorAsync(
            string targetKind,
            Guid targetId,
            string sectionKey,
            string kind,
            string? search,
            string? ids,
            int? take,
            ArtyDbContext controlDb,
            ComplianceOperationsAccessService accessService,
            TenantDbContextResolver resolver,
            HttpContext http,
            CancellationToken cancellationToken)
    {
        http.Response.Headers.CacheControl =
            "no-store";

        var service =
            new ComplianceOperationsSettingsSelectorService(
                controlDb,
                accessService,
                resolver);

        return await ExecuteAsync(
            () =>
                service.ListPrincipalsAsync(
                    new ComplianceOperationsTarget(
                        targetKind,
                        targetId),
                    sectionKey,
                    kind,
                    search,
                    take ?? 25,
                    cancellationToken,
                    ids));
    }

    private static async Task<IResult>
        ListInventorySelectorAsync(
            string targetKind,
            Guid targetId,
            string sectionKey,
            string kind,
            string? search,
            string? ids,
            int? take,
            ArtyDbContext controlDb,
            ComplianceOperationsAccessService accessService,
            TenantDbContextResolver resolver,
            HttpContext http,
            CancellationToken cancellationToken)
    {
        http.Response.Headers.CacheControl =
            "no-store";

        var service =
            new ComplianceOperationsSettingsSelectorService(
                controlDb,
                accessService,
                resolver);

        return await ExecuteAsync(
            () =>
                service.ListInventoryAsync(
                    new ComplianceOperationsTarget(
                        targetKind,
                        targetId),
                    sectionKey,
                    kind,
                    search,
                    take ?? 25,
                    cancellationToken,
                    ids));
    }

    private static async Task<IResult>
        ListSourceConnectionSelectorAsync(
            string targetKind,
            Guid targetId,
            string sectionKey,
            string? search,
            Guid? connectionId,
            Guid? connectionVersionId,
            int? take,
            ArtyDbContext controlDb,
            ComplianceOperationsAccessService accessService,
            TenantDbContextResolver resolver,
            Arty.Api.Data.Tenant.Artimation.IArtimationConnectionExecutionAuthority connectionAuthority,
            HttpContext http,
            CancellationToken cancellationToken)
    {
        http.Response.Headers.CacheControl =
            "no-store";

        var service =
            new ComplianceOperationsSettingsSelectorService(
                controlDb,
                accessService,
                resolver, connectionAuthority);

        return await ExecuteAsync(
            () =>
                service.ListSourceConnectionsAsync(
                    new ComplianceOperationsTarget(
                        targetKind,
                        targetId),
                    sectionKey,
                    search,
                    take ?? 25,
                    cancellationToken,
                    connectionId,
                    connectionVersionId));
    }

    private static async Task<IResult> UpdateSectionAsync(
        string targetKind,
        Guid targetId,
        string sectionKey,
        UpdateComplianceOperationsSettingsSectionRequest request,
        ComplianceOperationsSettingsService service,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            () =>
                service.UpdateSectionAsync(
                    new ComplianceOperationsTarget(
                        targetKind,
                        targetId),
                    sectionKey,
                    request,
                    cancellationToken));
    }

    private static async Task<IResult> ExecuteAsync<T>(
        Func<Task<T>> action)
    {
        try
        {
            return Results.Ok(
                await action());
        }
        catch (
            ComplianceOperationsSettingsException exception)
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
        catch (Arty.Api.Services.ComplianceOperations.Microsoft.ComplianceMicrosoftRuntimeException exception)
        {
            return Results.Problem(statusCode: exception.StatusCode,
                title: "Microsoft Connection selection is unavailable.",
                extensions: new Dictionary<string, object?> { ["code"] = exception.Code });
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