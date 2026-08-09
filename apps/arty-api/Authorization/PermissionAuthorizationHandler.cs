using Arty.Application.Security;
using Microsoft.AspNetCore.Authorization;

namespace Arty.Api.Authorization;

public sealed class PermissionAuthorizationHandler
    : AuthorizationHandler<PermissionRequirement>
{
    private readonly ICurrentSecurityContext _securityContext;

    public PermissionAuthorizationHandler(
        ICurrentSecurityContext securityContext)
    {
        _securityContext = securityContext;
    }

    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        var current = _securityContext.Current;

        if (current?.HasPermission(requirement.Permission) == true)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
