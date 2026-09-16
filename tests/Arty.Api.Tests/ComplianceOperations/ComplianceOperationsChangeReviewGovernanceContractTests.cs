namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsChangeReviewGovernanceContractTests
{
    private static readonly string EndpointSource =
        ReadRepositoryFile(
            "apps",
            "arty-api",
            "Endpoints",
            "ComplianceOperationsChangeReviewEndpoints.cs");

    private static readonly string ServiceSource =
        ReadRepositoryFile(
            "apps",
            "arty-api",
            "Data",
            "Tenant",
            "ComplianceOperations",
            "ComplianceOperationsChangeReviewLifecycleService.cs");

    [Fact]
    public void Bulk_route_uses_bulk_approve_permission()
    {
        Assert.Contains(
            "\"/bulk-approve\"",
            EndpointSource,
            StringComparison.Ordinal);

        Assert.Contains(
            ".ChangeReviews.BulkApprove",
            EndpointSource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Remediation_route_retains_decline_authority()
    {
        Assert.Contains(
            "\"/{changeReviewId:guid}/remediation\"",
            EndpointSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "AssociateRemediationAsync",
            EndpointSource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Support_case_route_uses_manage_support_case_permission()
    {
        Assert.Contains(
            "\"/{changeReviewId:guid}/support-case\"",
            EndpointSource,
            StringComparison.Ordinal);

        Assert.Contains(
            ".ChangeReviews.ManageSupportCase",
            EndpointSource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Authorized_executor_supports_governance_result_types()
    {
        Assert.Contains(
            "ExecuteAuthorizedAsync<TResult>",
            EndpointSource,
            StringComparison.Ordinal);

        Assert.Matches(
            @"Task\s*<\s*TResult\s*>\s*>",
            EndpointSource);
    }

    [Fact]
    public void Remediation_linkage_requires_canonical_domain_view_permissions()
    {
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

        Assert.Contains(
            "change-review.linked-work.permission-denied",
            ServiceSource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Bulk_approval_is_item_isolated()
    {
        Assert.Contains(
            "BulkApproveAsync",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceOperationsChangeReviewLifecycleException",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "db.ChangeTracker.Clear()",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "MaximumBulkApprovalItems",
            ServiceSource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Support_case_reuses_existing_change_review_fields_and_audit()
    {
        Assert.Contains(
            "SupportCaseReference",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "SupportCaseUrl",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            ".SupportCaseAssociated",
            ServiceSource,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "ServiceNowClient",
            ServiceSource,
            StringComparison.Ordinal);
    }

    private static string ReadRepositoryFile(
        params string[] segments)
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (
            directory is not null &&
            (
                !Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "apps")) ||
                !Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "tests"))
            ))
        {
            directory =
                directory.Parent;
        }

        if (directory is null)
        {
            throw new DirectoryNotFoundException(
                "ArtyCompliance repository root was not found.");
        }

        var parts =
            new[]
            {
                directory.FullName
            }
            .Concat(
                segments)
            .ToArray();

        return File.ReadAllText(
            Path.Combine(
                parts));
    }
}