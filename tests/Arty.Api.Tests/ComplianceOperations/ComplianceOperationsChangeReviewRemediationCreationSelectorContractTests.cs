using Xunit;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsChangeReviewRemediationCreationSelectorContractTests
{
    private static readonly string ServiceSource =
        Read(
            "apps",
            "arty-api",
            "Services",
            "ComplianceOperations",
            "ComplianceOperationsChangeReviewRemediationCreationSelectorService.cs");

    private static readonly string EndpointSource =
        Read(
            "apps",
            "arty-api",
            "Endpoints",
            "ComplianceOperationsChangeReviewEndpoints.cs");

    [Fact]
    public void
        Creation_options_route_is_change_review_scoped_and_decline_protected()
    {
        Assert.Contains(
            "/{changeReviewId:guid}/remediation-creation-options",
            EndpointSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "ListRemediationCreationOptionsAsync",
            EndpointSource,
            StringComparison.Ordinal);

        Assert.Contains(
            ".ChangeReviews.Decline",
            EndpointSource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Selector_reuses_canonical_change_review_target_subject_and_pending_authority()
    {
        Assert.Contains(
            "ComplianceOperationsTargetPolicy",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "CanAccessSubject",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "P.ChangeReviews.Decline",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceOperationsChangeReviewStatuses",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            ".Pending",
            ServiceSource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Assessment_options_are_non_finalized_canonical_assessments()
    {
        Assert.Contains(
            ".Set<Assessment>()",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "!value.IsFinalized",
            ServiceSource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        User_options_use_active_control_plane_memberships()
    {
        Assert.Contains(
            ".OrganizationMemberships",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "value.Organization.IsActive",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "value.User.IsActive",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "AccessPath.ProviderDelegated",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "current.ActorOrganizationId",
            ServiceSource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Resource_role_options_use_non_archived_canonical_work_roles()
    {
        Assert.Contains(
            ".Set<ResourceRoleDefinition>()",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "!value.IsArchived",
            ServiceSource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Direct_create_endpoint_validates_user_assignment_before_mutation()
    {
        Assert.Contains(
            "STEP240OBR34EEBB1_ASSIGNMENT_AUTHORITY",
            EndpointSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "RequireAssignableUserAsync",
            EndpointSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "request.Task?",
            EndpointSource,
            StringComparison.Ordinal);

        Assert.Contains(
            ".OwnerUserId",
            EndpointSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "request.Poam?",
            EndpointSource,
            StringComparison.Ordinal);

        Assert.Contains(
            ".ResponsibleUserId",
            EndpointSource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        User_assignment_validation_fails_closed_on_unknown_membership()
    {
        Assert.Contains(
            "change-review.remediation.assignment-user-denied",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "AnyAsync",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "Guid.Empty",
            ServiceSource,
            StringComparison.Ordinal);
    }

    private static string Read(
        params string[] parts)
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (
            directory is not null &&
            !Directory.Exists(
                Path.Combine(
                    directory.FullName,
                    "apps")))
        {
            directory =
                directory.Parent;
        }

        Assert.NotNull(
            directory);

        return File.ReadAllText(
            Path.Combine(
                new[]
                {
                    directory!.FullName
                }
                .Concat(
                    parts)
                .ToArray()));
    }
}