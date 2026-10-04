using Arty.Application.Artimation;
using Arty.Application.Security;

namespace Arty.Api.Services.Artimation;

public static class ArtimationConnectionAuthority
{
    public static ArtimationActorContext Require(ActiveSecurityContext? current,
        Guid targetOrganizationId, params string[] permissions)
    {
        if (current is null || current.AssessmentId.HasValue || current.AccessGrantId == Guid.Empty || permissions.Length == 0 ||
            permissions.Any(permission => !permission.StartsWith("artimation.connection.", StringComparison.Ordinal)) ||
            permissions.Any(permission => !ArtimationPermissionCatalog.IsGranted(current.Permissions, permission)))
            throw new UnauthorizedAccessException("Connection management requires an authorized Organization workspace.");
        // Connections belong to the immutable Target. Established Provider
        // delegation remains distinct from direct Recipe/Script owner authoring.
        return ArtimationRequestActorResolver.Require(current, targetOrganizationId);
    }
}
