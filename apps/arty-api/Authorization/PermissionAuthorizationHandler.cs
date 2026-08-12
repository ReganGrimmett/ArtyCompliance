using System.Security.Claims;
using Arty.Application.Auditing;
using Arty.Application.Security;
using Microsoft.AspNetCore.Authorization;

namespace Arty.Api.Authorization;

public sealed class PermissionAuthorizationHandler
    : AuthorizationHandler<PermissionRequirement>
{
    private readonly ICurrentSecurityContext
        _securityContext;

    private readonly ISecurityAuditWriter?
        _auditWriter;

    public PermissionAuthorizationHandler(
        ICurrentSecurityContext securityContext,
        ISecurityAuditWriter? auditWriter = null)
    {
        _securityContext =
            securityContext;

        _auditWriter =
            auditWriter;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        if (!ArtyPermissions.IsDefined(
                requirement.Permission))
        {
            await AuditDeniedAsync(
                context,
                requirement.Permission,
                current: null,
                reason:
                    "Authorization requested an undefined permission.");

            return;
        }

        var current =
            await _securityContext.GetCurrentAsync();

        if (current is null)
        {
            await AuditDeniedAsync(
                context,
                requirement.Permission,
                current: null,
                reason:
                    "Active security context was unavailable.");

            return;
        }

        if (!current.HasPermission(
                requirement.Permission))
        {
            await AuditDeniedAsync(
                context,
                requirement.Permission,
                current,
                reason:
                    "Active security context does not grant the required permission.");

            return;
        }

        context.Succeed(
            requirement);
    }

    private async Task AuditDeniedAsync(
        AuthorizationHandlerContext authorizationContext,
        string permission,
        ActiveSecurityContext? current,
        string reason)
    {
        if (_auditWriter is null)
        {
            return;
        }

        var principalUserId =
            authorizationContext.User
                .FindFirst(
                    ClaimTypes.NameIdentifier)?.Value
            ?? authorizationContext.User
                .FindFirst("sub")?.Value;

        await _auditWriter.WriteAsync(
            new SecurityAuditWriteRequest(
                EventType:
                    SecurityAuditEventTypes
                        .PermissionDenied,

                Outcome:
                    SecurityAuditOutcomes
                        .Denied,

                UserId:
                    current?.UserId.ToString()
                    ?? principalUserId,

                TargetOrganizationId:
                    current?.TargetOrganizationId,

                ActorOrganizationId:
                    current?.ActorOrganizationId,

                AccessPath:
                    current?.AccessPath.ToString(),

                Designation:
                    current?.Designation?.ToString(),

                AccessGrantId:
                    current?.AccessGrantId,

                Permission:
                    permission,

                Reason:
                    reason));
    }
}
