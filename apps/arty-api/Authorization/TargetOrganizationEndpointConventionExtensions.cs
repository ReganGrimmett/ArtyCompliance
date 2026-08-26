using Arty.Application.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Authorization;

public static class
    TargetOrganizationEndpointConventionExtensions
{
    public static RouteGroupBuilder
        EnforceTargetOrganizationBoundary(
            this RouteGroupBuilder group)
    {
        group.AddEndpointFilter(
            async (
                invocationContext,
                next) =>
            {
                var routeValue =
                    invocationContext
                        .HttpContext
                        .Request
                        .RouteValues["organizationId"]?
                        .ToString();

                if (
                    !Guid.TryParse(
                        routeValue,
                        out var organizationId))
                {
                    return Results.NotFound();
                }

                var securityContext =
                    invocationContext
                        .HttpContext
                        .RequestServices
                        .GetRequiredService<
                            ICurrentSecurityContext>();

                var current =
                    await securityContext
                        .GetCurrentAsync(
                            invocationContext
                                .HttpContext
                                .RequestAborted);

                if (current is null)
                {
                    return Results.Unauthorized();
                }

                if (
                    current.TargetOrganizationId !=
                    organizationId)
                {
                    return Results.Problem(
                    statusCode: StatusCodes.Status403Forbidden,
                    title: "Forbidden",
                    detail: "Access to the requested organization is forbidden.");
                }

                return await next(
                    invocationContext);
            });

        return group;
    }
}
