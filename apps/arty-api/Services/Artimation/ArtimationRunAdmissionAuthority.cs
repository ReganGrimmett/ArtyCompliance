using Arty.Application.Artimation;
using Arty.Application.Security;
using Arty.Domain.Security;

namespace Arty.Api.Services.Artimation;

public static class ArtimationRunAdmissionAuthority
{
    public static ArtimationActorContext Require(ActiveSecurityContext? current,
        Guid targetOrganizationId, Guid? assessmentId, bool requiresScript = false)
    {
        if (current is null || targetOrganizationId == Guid.Empty || current.UserId == Guid.Empty ||
            current.TargetOrganizationId != targetOrganizationId || !current.ActorOrganizationId.HasValue ||
            current.ActorOrganizationId == Guid.Empty || assessmentId == Guid.Empty ||
            (current.AssessmentId.HasValue && current.AssessmentId != assessmentId) ||
            (current.AccessPath == AccessPath.DirectMember &&
                (current.ActorOrganizationId != targetOrganizationId || current.AccessGrantId.HasValue)) ||
            (current.AccessPath == AccessPath.ProviderDelegated &&
                (current.ActorOrganizationId == targetOrganizationId || !current.AccessGrantId.HasValue ||
                 current.AccessGrantId == Guid.Empty)) ||
            current.AccessPath is not (AccessPath.DirectMember or AccessPath.ProviderDelegated) ||
            !ArtimationPermissionCatalog.IsGranted(current.Permissions, ArtyPermissions.Artimation.Collection.Collect) ||
            !ArtimationPermissionCatalog.IsGranted(current.Permissions, ArtyPermissions.Artimation.Automation.View) ||
            !ArtimationPermissionCatalog.IsGranted(current.Permissions, ArtyPermissions.Artimation.Connection.View) ||
            !current.HasPermission(ArtyPermissions.Artifact.View) ||
            (assessmentId.HasValue && !current.HasPermission(ArtyPermissions.Assessment.View)) ||
            (requiresScript && !ArtimationPermissionCatalog.IsGranted(current.Permissions, ArtyPermissions.Artimation.Script.Execute)))
            throw new UnauthorizedAccessException("Manual Artimation admission requires the authorized Actor and Target context and collection permissions.");
        return ArtimationRequestActorResolver.Require(current, targetOrganizationId);
    }
}