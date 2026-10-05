using Arty.Application.Artimation;
using Arty.Application.Security;
using Arty.Domain.Security;

namespace Arty.Api.Services.Artimation;

public static class ArtimationWorkspaceAuthority
{
    public static ArtimationActorContext Require(ActiveSecurityContext? current, Guid target, string permission)
    {
        if (current is null || target == Guid.Empty || current.TargetOrganizationId != target ||
            current.UserId == Guid.Empty || current.AssessmentId == Guid.Empty ||
            current.AccessPath is not (AccessPath.DirectMember or AccessPath.ProviderDelegated) ||
            !ArtimationPermissionCatalog.IsGranted(current.Permissions, permission) ||
            (current.AssessmentId.HasValue && !current.HasPermission(ArtyPermissions.Assessment.View)))
            throw new UnauthorizedAccessException("Workspace access requires the current authorized Target and effective capability.");
        return ArtimationRequestActorResolver.Require(current, target);
    }
}
