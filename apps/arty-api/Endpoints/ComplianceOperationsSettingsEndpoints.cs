using Arty.Api.Authorization;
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