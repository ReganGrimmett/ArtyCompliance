using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
using Arty.Application.Security;
using Arty.Domain.Security;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Services.Artimation;

/// <summary>
/// Reusable service-side authorization for human review. Call with a freshly
/// resolved canonical security context, not values from a request body.
/// Runtime eligibility, entitlement, Assessment lifecycle and connection checks
/// remain mandatory in the future mutation service; this is not admission.
/// </summary>
public static class ArtimationHumanReviewAuthority
{
    // STEP241D5EC_REVIEW_AUTHORITY
    // STEP241D5EF_CURRENT_VIEW_SCOPE
    public static ArtimationActorContext RequireViewScope(
        ActiveSecurityContext? current,
        Guid targetOrganizationId)
    {
        if (current is null || targetOrganizationId == Guid.Empty ||
            current.TargetOrganizationId != targetOrganizationId ||
            current.AccessPath == AccessPath.ExternalGrant ||
            !ArtimationPermissionCatalog.IsGranted(
                current.Permissions,
                P.HumanReview.View))
            throw Denied();

        return ArtimationRequestActorResolver.Require(
            current,
            targetOrganizationId);
    }

    public static ArtimationActorContext Require(
        ActiveSecurityContext? current,
        Guid targetOrganizationId,
        Guid? assessmentId,
        string permission)
    {
        var actor =
            RequireViewScope(
                current,
                targetOrganizationId);

        if (assessmentId == Guid.Empty ||
            (current!.AssessmentId.HasValue && current.AssessmentId != assessmentId))
            throw Denied();

        if (permission is not (P.HumanReview.View or P.HumanReview.Continue or
            P.HumanReview.Reject or P.Runs.Cancel) ||
            !ArtimationPermissionCatalog.IsGranted(current.Permissions, permission))
            throw Denied();

        return actor;
    }

    public static string PermissionForDecision(string decision) =>
        ArtimationHumanReviewRules.RequireDecision(decision) switch
        {
            ArtimationHumanReviewDecisionKinds.Continue => P.HumanReview.Continue,
            ArtimationHumanReviewDecisionKinds.Reject => P.HumanReview.Reject,
            _ => P.Runs.Cancel
        };

    private static UnauthorizedAccessException Denied() =>
        new("The active Actor/Target context is not authorized for this human-review operation.");
}
