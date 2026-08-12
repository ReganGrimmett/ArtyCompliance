using Arty.Application.Security;
using Microsoft.AspNetCore.Authorization;

namespace Arty.Api.Authorization;

public static class PermissionAuthorizationExtensions
{
    public static RouteHandlerBuilder RequirePermission(
        this RouteHandlerBuilder builder,
        string permission)
    {
        if (!ArtyPermissions.IsDefined(permission))
        {
            throw new InvalidOperationException(
                $"Unknown Arty permission '{permission}'.");
        }

        return builder.RequireAuthorization(
            new AuthorizeAttribute
            {
                Policy = permission
            });
    }
}
