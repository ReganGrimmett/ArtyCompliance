namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsChangeReviewRemediationCreationEndpointContractTests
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
                "ComplianceOperationsChangeReviewRemediationCreationService.cs"));

    [Fact]
    public void
        Create_route_preserves_target_boundary_and_decline_permission()
    {
        Assert.Contains(
            "/{changeReviewId:guid}/decline/create-remediation",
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
        Existing_decline_route_remains_available_for_link_existing()
    {
        Assert.Contains(
            "/{changeReviewId:guid}/decline",
            EndpointSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "DeclineComplianceChangeReviewRequest",
            EndpointSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "LinkedWorkId",
            EndpointSource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Creation_uses_revalidated_security_context()
    {
        Assert.Contains(
            "CreateRemediationAndDeclineAsync(",
            EndpointSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "verifiedSecurity",
            EndpointSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "new WorkManagementTenantService(",
            EndpointSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "new FindingTenantService(",
            EndpointSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "new PoamTenantService(",
            EndpointSource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Creation_service_reuses_all_three_canonical_domains()
    {
        Assert.Contains(
            "CreateWorkItemAsync(",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "CreateAssessmentFindingRequest(",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "CreatePlanAsync(",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "CreateItemAsync(",
            ServiceSource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Creation_and_decline_are_one_governed_operation()
    {
        Assert.Contains(
            "BeginTransactionAsync(",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "DeclineComplianceChangeReviewCommand(",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "CommitAsync(",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "RollbackAsync(",
            ServiceSource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Assessment_scoped_remediation_never_synthesizes_assessments()
    {
        Assert.Contains(
            "requires an existing Assessment",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "new Assessment",
            ServiceSource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Request_contract_supports_exactly_the_three_canonical_outputs()
    {
        Assert.Contains(
            "ComplianceChangeReviewTaskRemediationCreateRequest",
            EndpointSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceChangeReviewFindingRemediationCreateRequest",
            EndpointSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceChangeReviewPoamRemediationCreateRequest",
            EndpointSource,
            StringComparison.Ordinal);
    }

    private static string FindRepositoryRoot()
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
            "Could not locate the Arty repository root.");
    }
}