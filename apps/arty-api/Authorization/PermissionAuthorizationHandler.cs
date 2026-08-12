using Arty.Application.Security;
using Microsoft.AspNetCore.Authorization;

namespace Arty.Api.Authorization;

public sealed class PermissionAuthorizationHandler
    : AuthorizationHandler<PermissionRequirement>
{
    private readonly ICurrentSecurityContext
        _securityContext;

    public PermissionAuthorizationHandler(
        ICurrentSecurityContext securityContext)
    {
        _securityContext =
            securityContext;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        if (
            !ArtyPermissions.IsDefined(
                requirement.Permission)
        )
        {
            return;
        }

        var current =
            await _securityContext
                .GetCurrentAsync();

        if (
            current?.HasPermission(
                requirement.Permission) ==
            true
        )
        {
            context.Succeed(
                requirement);
        }
    }
}
