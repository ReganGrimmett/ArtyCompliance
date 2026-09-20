namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsChangeReviewRemediationCandidateEndpointContractTests
{
    private static readonly string Root =
        FindRepositoryRoot();

    private static readonly string EndpointSource =
        File.ReadAllText(
            Path.Combine(
                Root,
                "apps",
                "arty-api",
                "Endpoints",
                "ComplianceOperationsChangeReviewEndpoints.cs"));

    private static readonly string ServiceSource =
        File.ReadAllText(
            Path.Combine(
                Root,
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsChangeReviewRemediationCandidateReadService.cs"));

    [Fact]
    public void
        Candidate_route_uses_canonical_change_review_target_boundary()
    {
        Assert.Contains(
            "/{changeReviewId:guid}/remediation-candidates",
            EndpointSource,
            StringComparison.Ordinal);

        Assert.Contains(
            ".EnforceTargetOrganizationBoundary()",
            EndpointSource,
            StringComparison.Ordinal);

        Assert.Contains(
            ".ChangeReviews.Decline",
            EndpointSource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Candidate_projection_reuses_subject_and_domain_authority()
    {
        Assert.Contains(
            ".CanAccessSubject(",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "P.ChangeReviews.Decline",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Work.View",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Finding.View",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Poam.View",
            ServiceSource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Candidate_projection_matches_decline_terminal_rules()
    {
        Assert.Contains(
            "WorkItemStatuses.Complete",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "WorkItemStatuses.Cancelled",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "FindingLifecycleStates.Closed",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "PoamItemStates.Closed",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "!plan.IsArchived",
            ServiceSource,
            StringComparison.Ordinal);
    }

    private static string
        FindRepositoryRoot()
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "apps")) &&
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "tests")))
            {
                return directory.FullName;
            }

            directory =
                directory.Parent;
        }

        throw new DirectoryNotFoundException(
            "Repository root was not found.");
    }
}