using System.Security.Claims;
using Arty.Api.Services;
using Arty.Api.Services.Authentication;
using Arty.Api.Services.Security;
using Arty.Application.Security;
using Arty.Contracts.Identity;
using Arty.Contracts.Organizations;
using Microsoft.AspNetCore.Authorization;

namespace Arty.Api.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this WebApplication app)
    {
        app.MapPost(
            "/api/auth/bootstrap/organization",
            async (
                CreateOrganizationRequest request,
                ClaimsPrincipal user,
                IOrganizationProvisioningService provisioningService,
                CancellationToken cancellationToken) =>
            {
                var userId =
                    user.FindFirst(ClaimTypes.NameIdentifier)?.Value
                    ?? user.FindFirst("sub")?.Value;

                if (string.IsNullOrWhiteSpace(userId))
                {
                    return Results.Unauthorized();
                }

                var organization =
                    await provisioningService.CreateAsync(
                        userId,
                        request,
                        cancellationToken);

                return Results.Created(
                    $"/api/organizations/{organization.Id}",
                    organization);
            })
            .RequireAuthorization();

        app.MapGet(
            "/api/auth/entra/organizations",
            async (
                ClaimsPrincipal user,
                IEntraOrganizationResolver organizationResolver,
                CancellationToken cancellationToken) =>
            {
                var userId =
                    user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                var tenantId =
                    user.FindFirst("tid")?.Value;

                if (string.IsNullOrWhiteSpace(userId) ||
                    string.IsNullOrWhiteSpace(tenantId))
                {
                    return Results.Unauthorized();
                }

                var organizations =
                    await organizationResolver.GetOrganizationsAsync(
                        userId,
                        tenantId,
                        cancellationToken);

                return Results.Ok(organizations);
            })
            .RequireAuthorization(
                new AuthorizeAttribute
                {
                    AuthenticationSchemes = "EntraBearer"
                });

        app.MapGet(
            "/api/auth/entra/workspaces",
            async (
                ClaimsPrincipal user,
                IEntraOrganizationResolver organizationResolver,
                CancellationToken cancellationToken) =>
            {
                var userId =
                    user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                var tenantId =
                    user.FindFirst("tid")?.Value;

                if (string.IsNullOrWhiteSpace(userId) ||
                    string.IsNullOrWhiteSpace(tenantId))
                {
                    return Results.Unauthorized();
                }

                var workspaces =
                    await organizationResolver.GetWorkspacesAsync(
                        userId,
                        tenantId,
                        cancellationToken);

                return Results.Ok(workspaces);
            })
            .RequireAuthorization(
                new AuthorizeAttribute
                {
                    AuthenticationSchemes = "EntraBearer"
                });

        app.MapPost(
            "/api/auth/entra/context/workspace",
            async (
                SelectWorkspaceContextRequest request,
                ClaimsPrincipal user,
                ISecurityContextSelectionService selectionService,
                CancellationToken cancellationToken) =>
            {
                var userId =
                    user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                var tenantId =
                    user.FindFirst("tid")?.Value;

                if (string.IsNullOrWhiteSpace(userId) ||
                    string.IsNullOrWhiteSpace(tenantId))
                {
                    return Results.Unauthorized();
                }

                var response =
                    await selectionService.SelectEntraWorkspaceAsync(
                        userId,
                        tenantId,
                        request,
                        cancellationToken);

                return response is null
                    ? Results.Forbid()
                    : Results.Ok(response);
            })
            .RequireAuthorization(
                new AuthorizeAttribute
                {
                    AuthenticationSchemes = "EntraBearer"
                });

        app.MapPost(
            "/api/auth/entra/context/organization",
            async (
                SelectOrganizationRequest request,
                ClaimsPrincipal user,
                ISecurityContextSelectionService selectionService,
                CancellationToken cancellationToken) =>
            {
                var userId =
                    user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                var tenantId =
                    user.FindFirst("tid")?.Value;

                if (string.IsNullOrWhiteSpace(userId) ||
                    string.IsNullOrWhiteSpace(tenantId))
                {
                    return Results.Unauthorized();
                }

                var response =
                    await selectionService.SelectEntraOrganizationAsync(
                        userId,
                        tenantId,
                        request.OrganizationId,
                        cancellationToken);

                return response is null
                    ? Results.Forbid()
                    : Results.Ok(response);
            })
            .RequireAuthorization(
                new AuthorizeAttribute
                {
                    AuthenticationSchemes = "EntraBearer"
                });

        app.MapGet(
            "/api/auth/context/current",
            async (
                ICurrentSecurityContext securityContext,
                CancellationToken cancellationToken) =>
            {
                var current =
                    await securityContext.GetCurrentAsync(
                        cancellationToken);

                if (current is null)
                {
                    return Results.Forbid();
                }

                return Results.Ok(
                    new CurrentSecurityContextResponse
                    {
                        UserId =
                            current.UserId,

                        TargetOrganizationId =
                            current.TargetOrganizationId,

                        ActorOrganizationId =
                            current.ActorOrganizationId,

                        AccessPath =
                            current.AccessPath.ToString(),

                        Designation =
                            current.Designation?.ToString(),

                        AccessGrantId =
                            current.AccessGrantId,

                        Permissions =
                            current.Permissions
                                .OrderBy(x => x)
                                .ToList()
                    });
            })
            .RequireAuthorization();
        app.MapPost(
            "/api/auth/context/organization",
            async (
                SelectOrganizationRequest request,
                ClaimsPrincipal user,
                ISecurityContextSelectionService selectionService,
                CancellationToken cancellationToken) =>
            {
                var userId =
                    user.FindFirst(ClaimTypes.NameIdentifier)?.Value
                    ?? user.FindFirst("sub")?.Value;

                if (string.IsNullOrWhiteSpace(userId))
                {
                    return Results.Unauthorized();
                }

                var response =
                    await selectionService.SelectOrganizationAsync(
                        userId,
                        request.OrganizationId,
                        cancellationToken);

                return response is null
                    ? Results.Forbid()
                    : Results.Ok(response);
            })
            .RequireAuthorization();
    }
}
