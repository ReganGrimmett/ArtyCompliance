using System.Security.Claims;
using Arty.Api.Services;
using Arty.Api.Services.Authentication;
using Arty.Api.Services.Security;
using Arty.Application.Auditing;
using Arty.Application.Security;
using Arty.Contracts.Identity;
using Arty.Contracts.Organizations;
using Arty.Domain.Security;
using Microsoft.AspNetCore.Authorization;

namespace Arty.Api.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(
        this WebApplication app)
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
                    user.FindFirst(
                        ClaimTypes.NameIdentifier)?.Value
                    ?? user.FindFirst("sub")?.Value;

                if (string.IsNullOrWhiteSpace(
                        userId))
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
                    user.FindFirst(
                        ClaimTypes.NameIdentifier)?.Value;

                var tenantId =
                    user.FindFirst("tid")?.Value;

                if (string.IsNullOrWhiteSpace(userId) ||
                    string.IsNullOrWhiteSpace(tenantId))
                {
                    return Results.Unauthorized();
                }

                var organizations =
                    await organizationResolver
                        .GetOrganizationsAsync(
                            userId,
                            tenantId,
                            cancellationToken);

                return Results.Ok(
                    organizations);
            })
            .RequireAuthorization(
                new AuthorizeAttribute
                {
                    AuthenticationSchemes =
                        "EntraBearer"
                });

        app.MapGet(
            "/api/auth/entra/workspaces",
            async (
                ClaimsPrincipal user,
                IEntraOrganizationResolver organizationResolver,
                ISecurityAuditWriter auditWriter,
                CancellationToken cancellationToken) =>
            {
                var userId =
                    user.FindFirst(
                        ClaimTypes.NameIdentifier)?.Value;

                var tenantId =
                    user.FindFirst("tid")?.Value;

                if (string.IsNullOrWhiteSpace(userId) ||
                    string.IsNullOrWhiteSpace(tenantId))
                {
                    await auditWriter.WriteAsync(
                        new SecurityAuditWriteRequest(
                            EventType:
                                SecurityAuditEventTypes
                                    .WorkspaceDiscovery,

                            Outcome:
                                SecurityAuditOutcomes
                                    .Denied,

                            UserId:
                                userId,

                            Reason:
                                "Missing required Entra identity claims."),
                        cancellationToken);

                    return Results.Unauthorized();
                }

                var workspaces =
                    await organizationResolver
                        .GetWorkspacesAsync(
                            userId,
                            tenantId,
                            cancellationToken);

                await auditWriter.WriteAsync(
                    new SecurityAuditWriteRequest(
                        EventType:
                            SecurityAuditEventTypes
                                .WorkspaceDiscovery,

                        Outcome:
                            SecurityAuditOutcomes
                                .Succeeded,

                        UserId:
                            userId,

                        Reason:
                            $"WorkspaceCount={workspaces.Count()}"),
                    cancellationToken);

                return Results.Ok(
                    workspaces);
            })
            .RequireAuthorization(
                new AuthorizeAttribute
                {
                    AuthenticationSchemes =
                        "EntraBearer"
                });

        app.MapPost(
            "/api/auth/entra/context/workspace",
            async (
                SelectWorkspaceContextRequest request,
                ClaimsPrincipal user,
                ISecurityContextSelectionService selectionService,
                ISecurityAuditWriter auditWriter,
                CancellationToken cancellationToken) =>
            {
                var userId =
                    user.FindFirst(
                        ClaimTypes.NameIdentifier)?.Value;

                var tenantId =
                    user.FindFirst("tid")?.Value;

                if (string.IsNullOrWhiteSpace(userId) ||
                    string.IsNullOrWhiteSpace(tenantId))
                {
                    await auditWriter.WriteAsync(
                        new SecurityAuditWriteRequest(
                            EventType:
                                SecurityAuditEventTypes
                                    .WorkspaceSelection,

                            Outcome:
                                SecurityAuditOutcomes
                                    .Denied,

                            UserId:
                                userId,

                            TargetOrganizationId:
                                request.TargetOrganizationId,

                            AccessPath:
                                request.AccessPath,

                            AccessGrantId:
                                request.AccessGrantId,

                            Reason:
                                "Missing required Entra identity claims."),
                        cancellationToken);

                    return Results.Unauthorized();
                }

                var response =
                    await selectionService
                        .SelectEntraWorkspaceAsync(
                            userId,
                            tenantId,
                            request,
                            cancellationToken);

                if (response is null)
                {
                    await auditWriter.WriteAsync(
                        new SecurityAuditWriteRequest(
                            EventType:
                                SecurityAuditEventTypes
                                    .WorkspaceSelection,

                            Outcome:
                                SecurityAuditOutcomes
                                    .Denied,

                            UserId:
                                userId,

                            TargetOrganizationId:
                                request.TargetOrganizationId,

                            AccessPath:
                                request.AccessPath,

                            AccessGrantId:
                                request.AccessGrantId,

                            Reason:
                                "Workspace security context selection was denied."),
                        cancellationToken);

                    return Results.Forbid();
                }

                await auditWriter.WriteAsync(
                    new SecurityAuditWriteRequest(
                        EventType:
                            SecurityAuditEventTypes
                                .WorkspaceSelection,

                        Outcome:
                            SecurityAuditOutcomes
                                .Succeeded,

                        UserId:
                            userId,

                        TargetOrganizationId:
                            response.TargetOrganizationId,

                        ActorOrganizationId:
                            response.ActorOrganizationId,

                        AccessPath:
                            response.AccessPath,

                        Designation:
                            response.Designation,

                        AccessGrantId:
                            response.AccessGrantId),
                    cancellationToken);

                return Results.Ok(
                    response);
            })
            .RequireAuthorization(
                new AuthorizeAttribute
                {
                    AuthenticationSchemes =
                        "EntraBearer"
                });

        app.MapPost(
            "/api/auth/entra/context/organization",
            async (
                SelectOrganizationRequest request,
                ClaimsPrincipal user,
                ISecurityContextSelectionService selectionService,
                ISecurityAuditWriter auditWriter,
                CancellationToken cancellationToken) =>
            {
                var userId =
                    user.FindFirst(
                        ClaimTypes.NameIdentifier)?.Value;

                var tenantId =
                    user.FindFirst("tid")?.Value;

                if (string.IsNullOrWhiteSpace(userId) ||
                    string.IsNullOrWhiteSpace(tenantId))
                {
                    await auditWriter.WriteAsync(
                        new SecurityAuditWriteRequest(
                            EventType:
                                SecurityAuditEventTypes
                                    .WorkspaceSelection,

                            Outcome:
                                SecurityAuditOutcomes
                                    .Denied,

                            UserId:
                                userId,

                            TargetOrganizationId:
                                request.OrganizationId,

                            AccessPath:
                                AccessPath
                                    .DirectMember
                                    .ToString(),

                            Reason:
                                "Missing required Entra identity claims."),
                        cancellationToken);

                    return Results.Unauthorized();
                }

                var response =
                    await selectionService
                        .SelectEntraOrganizationAsync(
                            userId,
                            tenantId,
                            request.OrganizationId,
                            cancellationToken);

                if (response is null)
                {
                    await auditWriter.WriteAsync(
                        new SecurityAuditWriteRequest(
                            EventType:
                                SecurityAuditEventTypes
                                    .WorkspaceSelection,

                            Outcome:
                                SecurityAuditOutcomes
                                    .Denied,

                            UserId:
                                userId,

                            TargetOrganizationId:
                                request.OrganizationId,

                            AccessPath:
                                AccessPath
                                    .DirectMember
                                    .ToString(),

                            Reason:
                                "Organization security context selection was denied."),
                        cancellationToken);

                    return Results.Forbid();
                }

                await auditWriter.WriteAsync(
                    new SecurityAuditWriteRequest(
                        EventType:
                            SecurityAuditEventTypes
                                .WorkspaceSelection,

                        Outcome:
                            SecurityAuditOutcomes
                                .Succeeded,

                        UserId:
                            userId,

                        TargetOrganizationId:
                            response.TargetOrganizationId,

                        ActorOrganizationId:
                            response.ActorOrganizationId,

                        AccessPath:
                            response.AccessPath,

                        Designation:
                            response.Designation,

                        AccessGrantId:
                            response.AccessGrantId),
                    cancellationToken);

                return Results.Ok(
                    response);
            })
            .RequireAuthorization(
                new AuthorizeAttribute
                {
                    AuthenticationSchemes =
                        "EntraBearer"
                });

        app.MapGet(
            "/api/auth/context/current",
            async (
                ClaimsPrincipal user,
                ICurrentSecurityContext securityContext,
                ISecurityAuditWriter auditWriter,
                CancellationToken cancellationToken) =>
            {
                var current =
                    await securityContext.GetCurrentAsync(
                        cancellationToken);

                if (current is null)
                {
                    var userId =
                        user.FindFirst(
                            ClaimTypes.NameIdentifier)?.Value
                        ?? user.FindFirst("sub")?.Value;

                    await auditWriter.WriteAsync(
                        new SecurityAuditWriteRequest(
                            EventType:
                                SecurityAuditEventTypes
                                    .ContextValidation,

                            Outcome:
                                SecurityAuditOutcomes
                                    .Denied,

                            UserId:
                                userId,

                            Reason:
                                "Active security context validation failed."),
                        cancellationToken);

                    return Results.Forbid();
                }

                await auditWriter.WriteAsync(
                    new SecurityAuditWriteRequest(
                        EventType:
                            SecurityAuditEventTypes
                                .ContextValidation,

                        Outcome:
                            SecurityAuditOutcomes
                                .Succeeded,

                        UserId:
                            current.UserId.ToString(),

                        TargetOrganizationId:
                            current.TargetOrganizationId,

                        ActorOrganizationId:
                            current.ActorOrganizationId,

                        AccessPath:
                            current.AccessPath.ToString(),

                        Designation:
                            current.Designation?.ToString(),

                        AccessGrantId:
                            current.AccessGrantId),
                    cancellationToken);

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
                ISecurityAuditWriter auditWriter,
                CancellationToken cancellationToken) =>
            {
                var userId =
                    user.FindFirst(
                        ClaimTypes.NameIdentifier)?.Value
                    ?? user.FindFirst("sub")?.Value;

                if (string.IsNullOrWhiteSpace(
                        userId))
                {
                    await auditWriter.WriteAsync(
                        new SecurityAuditWriteRequest(
                            EventType:
                                SecurityAuditEventTypes
                                    .WorkspaceSelection,

                            Outcome:
                                SecurityAuditOutcomes
                                    .Denied,

                            TargetOrganizationId:
                                request.OrganizationId,

                            AccessPath:
                                AccessPath
                                    .DirectMember
                                    .ToString(),

                            Reason:
                                "Authenticated user identifier was missing."),
                        cancellationToken);

                    return Results.Unauthorized();
                }

                var response =
                    await selectionService
                        .SelectOrganizationAsync(
                            userId,
                            request.OrganizationId,
                            cancellationToken);

                if (response is null)
                {
                    await auditWriter.WriteAsync(
                        new SecurityAuditWriteRequest(
                            EventType:
                                SecurityAuditEventTypes
                                    .WorkspaceSelection,

                            Outcome:
                                SecurityAuditOutcomes
                                    .Denied,

                            UserId:
                                userId,

                            TargetOrganizationId:
                                request.OrganizationId,

                            AccessPath:
                                AccessPath
                                    .DirectMember
                                    .ToString(),

                            Reason:
                                "Organization security context selection was denied."),
                        cancellationToken);

                    return Results.Forbid();
                }

                await auditWriter.WriteAsync(
                    new SecurityAuditWriteRequest(
                        EventType:
                            SecurityAuditEventTypes
                                .WorkspaceSelection,

                        Outcome:
                            SecurityAuditOutcomes
                                .Succeeded,

                        UserId:
                            userId,

                        TargetOrganizationId:
                            response.TargetOrganizationId,

                        ActorOrganizationId:
                            response.ActorOrganizationId,

                        AccessPath:
                            response.AccessPath,

                        Designation:
                            response.Designation,

                        AccessGrantId:
                            response.AccessGrantId),
                    cancellationToken);

                return Results.Ok(
                    response);
            })
            .RequireAuthorization();
    }
}
