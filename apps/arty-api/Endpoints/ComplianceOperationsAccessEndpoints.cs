using Arty.Api.Authorization;
using Arty.Api.Services.Authority;
using Arty.Api.Services.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class ComplianceOperationsAccessEndpoints
{
    public static IEndpointRouteBuilder MapComplianceOperationsAccessEndpoints(
        this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/compliance-operations/targets/{targetKind}/{targetId:guid}/access",
            async Task<IResult> (string targetKind, Guid targetId,
                ComplianceOperationsAccessService service, HttpContext http,
                CancellationToken cancellationToken) =>
            {
                http.Response.Headers.CacheControl = "no-store";
                try
                {
                    return Results.Ok(await service.GetAccessAsync(
                        new ComplianceOperationsTarget(targetKind, targetId), cancellationToken));
                }
                catch (ComplianceOperationsAccessException exception)
                {
                    return Results.Problem(statusCode: exception.StatusCode,
                        title: exception.Message,
                        extensions: new Dictionary<string, object?> { ["code"] = exception.Code });
                }
                catch (OrganizationDataAuthorityUnavailableException)
                {
                    // Physical coordinates and deployment details stay in the control plane.
                    return Results.Problem(statusCode: StatusCodes.Status409Conflict,
                        title: "The target data authority is not available.",
                        extensions: new Dictionary<string, object?> {
                            ["code"] = "compliance.authority_unavailable"
                        });
                }
            })
            .RequirePermission(ArtyPermissions.ComplianceOperations.Workspace.View);

        app.MapGet(
                "/api/compliance-operations/targets/{targetKind}/{targetId:guid}/portfolio",
                async Task<IResult> (
                    string targetKind,
                    Guid targetId,
                    string? search,
                    int? page,
                    int? pageSize,
                    ComplianceOperationsProviderPortfolioReadService service,
                    HttpContext http,
                    CancellationToken cancellationToken) =>
                {
                    http.Response.Headers.CacheControl =
                        "no-store";

                    try
                    {
                        return Results.Ok(
                            await service.GetAsync(
                                new ComplianceOperationsTarget(
                                    targetKind,
                                    targetId),
                                new ComplianceOperationsProviderPortfolioQuery(
                                    search,
                                    page ?? 1,
                                    pageSize ?? 50),
                                cancellationToken));
                    }
                    catch (
                        ComplianceOperationsProviderPortfolioReadException
                            exception)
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
                        ComplianceOperationsAccessException
                            exception)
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
                })
            .RequirePermission(
                ArtyPermissions.ComplianceOperations
                    .Workspace.View);
        return app;
    }
}
