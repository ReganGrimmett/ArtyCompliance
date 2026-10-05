using Arty.Application.Artimation;
using Arty.Application.Security;
using Arty.Domain.Security;

namespace Arty.Api.Services.Artimation;

public static class ArtimationRecipeWorkspaceAuthority
{
    public static ArtimationActorContext RequireOwner(ActiveSecurityContext? current, Guid owner, string permission)
    {
        if (current is null || owner == Guid.Empty || current.UserId == Guid.Empty || current.TargetOrganizationId != owner ||
            current.ActorOrganizationId != owner || current.AccessPath != AccessPath.DirectMember || current.AccessGrantId.HasValue ||
            !ArtimationPermissionCatalog.IsGranted(current.Permissions, permission))
            throw new UnauthorizedAccessException("Recipe authoring requires the authorized direct owner workspace and effective permission.");
        return ArtimationRequestActorResolver.Require(current, owner);
    }
}
