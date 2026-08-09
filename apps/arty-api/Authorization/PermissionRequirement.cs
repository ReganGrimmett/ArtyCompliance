using Microsoft.AspNetCore.Authorization;

namespace Arty.Api.Authorization;

public class PermissionRequirement : IAuthorizationRequirement
{
    public string Permission { get; }


    public PermissionRequirement(
        string permission)
    {
        Permission = permission;
    }
}