using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Security;
using Arty.Domain.Security;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationHumanReviewAuthorityTests
{
    private static ActiveSecurityContext Context(params string[] permissions)
    {
        var organization = Guid.NewGuid();
        return new(Guid.NewGuid(), organization, organization, null,
            AccessPath.DirectMember, null, null, permissions.ToHashSet(StringComparer.Ordinal));
    }
    private static string[] ContinuePermissions() => new[]
    {
        P.HumanReview.Continue, P.HumanReview.View, P.Runs.View, P.Collection.Collect
    };

    [Fact]
    public void Continue_requires_every_canonical_prerequisite()
    {
        var permissions = ContinuePermissions();
        var allowed = Context(permissions);
        var actor = ArtimationHumanReviewAuthority.Require(allowed, allowed.TargetOrganizationId,
            null, P.HumanReview.Continue);
        Assert.Equal(allowed.UserId, actor.UserId);
        Assert.Equal(allowed.ActorOrganizationId, actor.ActorOrganizationId);
        Assert.Equal(allowed.TargetOrganizationId, actor.TargetOrganizationId);
        foreach (var missing in permissions)
        {
            var current = Context(permissions.Where(value => value != missing).ToArray());
            Assert.Throws<UnauthorizedAccessException>(() => ArtimationHumanReviewAuthority.Require(
                current, current.TargetOrganizationId, null, P.HumanReview.Continue));
        }
    }

    [Fact]
    public void Legacy_operator_and_runner_administration_do_not_imply_review_authority()
    {
        var current = Context(P.View, P.Execute, P.Manage, P.Cancel, P.Runner.Admin,
            P.Collection.Collect, P.Runs.View, P.Runs.Retry, P.Runs.Rerun);
        Assert.Throws<UnauthorizedAccessException>(() => ArtimationHumanReviewAuthority.Require(
            current, current.TargetOrganizationId, null, P.HumanReview.Continue));
    }

    [Fact]
    public void Reject_does_not_require_or_grant_collection()
    {
        var current = Context(P.HumanReview.View, P.HumanReview.Reject, P.Runs.View);
        Assert.NotNull(ArtimationHumanReviewAuthority.Require(current, current.TargetOrganizationId,
            null, P.HumanReview.Reject));
        Assert.Throws<UnauthorizedAccessException>(() => ArtimationHumanReviewAuthority.Require(
            current, current.TargetOrganizationId, null, P.HumanReview.Continue));
    }

    [Fact]
    public void Cancel_uses_existing_cancel_authority_and_review_visibility()
    {
        var current = Context(P.HumanReview.View, P.Runs.View, P.Runs.Cancel);
        Assert.NotNull(ArtimationHumanReviewAuthority.Require(current, current.TargetOrganizationId,
            null, P.Runs.Cancel));
        Assert.Equal(P.Runs.Cancel, ArtimationHumanReviewAuthority.PermissionForDecision("Cancel"));
        var withoutView = Context(P.Runs.View, P.Runs.Cancel);
        Assert.Throws<UnauthorizedAccessException>(() => ArtimationHumanReviewAuthority.Require(
            withoutView, withoutView.TargetOrganizationId, null, P.Runs.Cancel));
    }

    [Fact]
    public void Missing_actor_wrong_target_and_external_grant_are_denied()
    {
        var current = Context(ContinuePermissions());
        Assert.Throws<UnauthorizedAccessException>(() => ArtimationHumanReviewAuthority.Require(
            null, current.TargetOrganizationId, null, P.HumanReview.Continue));
        Assert.Throws<UnauthorizedAccessException>(() => ArtimationHumanReviewAuthority.Require(
            current, Guid.NewGuid(), null, P.HumanReview.Continue));
        foreach (var invalid in new[]
        {
            current with { UserId = Guid.Empty },
            current with { ActorOrganizationId = null },
            current with { ActorOrganizationId = Guid.Empty },
            current with { AccessPath = AccessPath.ExternalGrant, AccessGrantId = Guid.NewGuid() }
        })
            Assert.Throws<UnauthorizedAccessException>(() => ArtimationHumanReviewAuthority.Require(
                invalid, current.TargetOrganizationId, null, P.HumanReview.Continue));
    }

    [Fact]
    public void Assessment_scoped_context_cannot_review_another_or_unscoped_execution()
    {
        var assessment = Guid.NewGuid();
        var current = Context(ContinuePermissions()) with { AssessmentId = assessment };
        Assert.NotNull(ArtimationHumanReviewAuthority.Require(current, current.TargetOrganizationId,
            assessment, P.HumanReview.Continue));
        Assert.Throws<UnauthorizedAccessException>(() => ArtimationHumanReviewAuthority.Require(
            current, current.TargetOrganizationId, Guid.NewGuid(), P.HumanReview.Continue));
        Assert.Throws<UnauthorizedAccessException>(() => ArtimationHumanReviewAuthority.Require(
            current, current.TargetOrganizationId, null, P.HumanReview.Continue));
    }

    [Fact]
    public void Permission_keys_are_exact_and_unknown_operations_are_denied()
    {
        var current = Context(ContinuePermissions());
        Assert.Throws<UnauthorizedAccessException>(() => ArtimationHumanReviewAuthority.Require(
            current, current.TargetOrganizationId, null, P.HumanReview.Continue.ToUpperInvariant()));
        Assert.Throws<UnauthorizedAccessException>(() => ArtimationHumanReviewAuthority.Require(
            current, current.TargetOrganizationId, null, P.Runs.Retry));
        var wildcard = Context("*", "artimation.*");
        Assert.Throws<UnauthorizedAccessException>(() => ArtimationHumanReviewAuthority.Require(
            wildcard, wildcard.TargetOrganizationId, null, P.HumanReview.Continue));
    }

    [Fact]
    public void Reviewer_bundle_is_metadata_and_existing_bundles_do_not_gain_review_permissions()
    {
        var reviewer = ArtimationPermissionCatalog.FindBundle("human-reviewer");
        Assert.NotNull(reviewer);
        Assert.Contains(P.HumanReview.Continue, reviewer!.Permissions);
        Assert.Contains(P.HumanReview.Reject, reviewer.Permissions);
        Assert.DoesNotContain(P.Runner.Admin, reviewer.Permissions);
        Assert.DoesNotContain(P.Runs.Cancel, reviewer.Permissions);
        foreach (var bundle in ArtimationPermissionCatalog.Bundles.Where(value => value.StableKey != "human-reviewer"))
            Assert.DoesNotContain(bundle.Permissions, value => value.StartsWith("artimation.human-review.", StringComparison.Ordinal));
    }
}
