using Arty.Api.Authorization;
using Arty.Api.Services;
using Arty.Api.Services.Authority;
using Arty.Api.Services.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Endpoints;

public static class
    ComplianceOperationsOverviewEndpoints
{
    public static IEndpointRouteBuilder
        MapComplianceOperationsOverviewEndpoints(
            this IEndpointRouteBuilder app)
    {
        app.MapGet(
                "/api/compliance-operations/targets/{targetKind}/{targetId:guid}/overview",
                GetOverviewAsync)
            .RequirePermission(
                P.Workspace.View);

        app.MapComplianceOperationsWorkspaceRuntimeEndpoints();
        return app;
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
                new ComplianceOperationsOverviewReadService(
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
            OrganizationDataAuthorityUnavailableException
                exception)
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
                            exception.Code
                    });
        }
    }
}
