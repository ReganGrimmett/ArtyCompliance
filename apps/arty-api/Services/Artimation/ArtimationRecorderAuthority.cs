using Arty.Application.Artimation;
using Arty.Application.Security;

namespace Arty.Api.Services.Artimation;

public static class ArtimationRecorderAuthority
{
    public static ArtimationActorContext RequireOwner(ActiveSecurityContext? current,
        Guid organizationId, string permission, bool requireRuntimePermission)
    {
        try
        {
            var owner = ArtimationScriptAuthority.RequireOwner(current, organizationId, permission);
            if (requireRuntimePermission && !ArtimationPermissionCatalog.IsGranted(
                owner.Current.Permissions, ArtyPermissions.Artimation.Validation.Test))
                throw new UnauthorizedAccessException();
            return owner.Actor;
        }
        catch (UnauthorizedAccessException)
        {
            throw new UnauthorizedAccessException("Recording requires the authorized direct Recipe-owner context and requested permissions.");
        }
    }
}