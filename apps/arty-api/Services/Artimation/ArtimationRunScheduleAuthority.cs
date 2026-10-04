using Arty.Application.Artimation;
using Arty.Application.Security;
using Arty.Domain.Security;

namespace Arty.Api.Services.Artimation;

public static class ArtimationRunScheduleAuthority
{
    public static ArtimationActorContext Require(ActiveSecurityContext? current, Guid targetOrganizationId,
        Guid? assessmentId, string operation, bool requiresScript = false)
    {
        var permission = operation switch
        {
            "Read" => ArtyPermissions.Artimation.Automation.View,
            "Create" or "Publish" or "Preview" or "Retire" => ArtyPermissions.Artimation.Schedule.Manage,
            "Pause" => ArtyPermissions.Artimation.Schedule.Pause,
            "Resume" => ArtyPermissions.Artimation.Schedule.Resume,
            _ => throw new UnauthorizedAccessException("The schedule operation is invalid.")
        };
        if (current is null || targetOrganizationId == Guid.Empty || current.UserId == Guid.Empty ||
            current.TargetOrganizationId != targetOrganizationId || !current.ActorOrganizationId.HasValue ||
            current.ActorOrganizationId == Guid.Empty || assessmentId == Guid.Empty ||
            (current.AssessmentId.HasValue && current.AssessmentId != assessmentId) ||
            current.AccessPath is not (AccessPath.DirectMember or AccessPath.ProviderDelegated) ||
            (current.AccessPath == AccessPath.DirectMember &&
                (current.ActorOrganizationId != targetOrganizationId || current.AccessGrantId.HasValue)) ||
            (current.AccessPath == AccessPath.ProviderDelegated &&
                (current.ActorOrganizationId == targetOrganizationId || !current.AccessGrantId.HasValue || current.AccessGrantId == Guid.Empty)) ||
            !ArtimationPermissionCatalog.IsGranted(current.Permissions, permission) ||
            (assessmentId.HasValue && !current.HasPermission(ArtyPermissions.Assessment.View)))
            throw new UnauthorizedAccessException("Schedule access requires the current authorized Actor, Target and scoped permission.");
        if (operation is "Create" or "Publish" or "Preview" or "Resume")
            return ArtimationRunAdmissionAuthority.Require(current, targetOrganizationId, assessmentId, requiresScript);
        return ArtimationRequestActorResolver.Require(current, targetOrganizationId);
    }
}