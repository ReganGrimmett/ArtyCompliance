using Microsoft.AspNetCore.Authorization;

namespace Arty.Api.Authorization;

public static class PermissionAuthorizationExtensions
{
    public static RouteHandlerBuilder RequirePermission(
        this RouteHandlerBuilder builder,
        string permission)
    {
        return builder.RequireAuthorization(
            new AuthorizeAttribute
            {
                Policy = permission
            });
    }
}