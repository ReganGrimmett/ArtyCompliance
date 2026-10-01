using System;
using System.IO;
using System.Linq;
using Xunit;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsServiceAccountsSoftwareInteractiveInventoryContractTests
{
    [Fact]
    public void
        Service_account_cards_use_canonical_server_backed_filters()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsServiceAccountsReadService.cs");

        foreach (
            var token in
            new[]
            {
                "bool IncludeInactive = false,",
                "bool PrivilegedOnly = false,",
                "bool PendingReviewOnly = false,",
                "bool InactiveOnly = false);",
                "normalized.InactiveOnly",
                "normalized.PrivilegedOnly",
                "normalized.PendingReviewOnly"
            })
        {
            Assert.Contains(
                token,
                source,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void
        Service_account_rows_expose_permission_bounded_pending_review_state()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsServiceAccountsReadService.cs");

        foreach (
            var token in
            new[]
            {
                "int? PendingReviewCount,",
                "Dictionary<Guid, int>? pendingReviewCounts",
                "canViewChanges",
                "ComplianceOperationsChangeReviewStatuses",
                ".Pending",
                "pendingReviewCount"
            })
        {
            Assert.Contains(
                token,
                source,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void
        Software_cards_use_canonical_summary_and_filter_authority()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsSoftwareReadService.cs");

        foreach (
            var token in
            new[]
            {
                "int TotalProducts,",
                "int AuthorizedProducts,",
                "int UnauthorizedProducts,",
                "int TotalInstallations,",
                "int PublisherCount,",
                "int? PendingReviewProducts);",
                "GovernanceStatuses",
                "InstalledOnly",
                "PendingReviewOnly"
            })
        {
            Assert.Contains(
                token,
                source,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void
        Inventory_endpoints_expose_service_account_inactive_filter_without_new_navigation()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ComplianceOperationsInventoryReadEndpoints.cs");

        Assert.Contains(
            "bool? inactiveOnly,",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "InactiveOnly:",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "/inventory/service-accounts",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "/inventory/software",
            source,
            StringComparison.Ordinal);
    }

    private static string ReadRepoFile(
        params string[] segments)
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            var path =
                Path.Combine(
                    new[]
                    {
                        directory.FullName
                    }
                    .Concat(
                        segments)
                    .ToArray());

            if (File.Exists(path))
            {
                return File.ReadAllText(
                    path);
            }

            directory =
                directory.Parent;
        }

        throw new FileNotFoundException(
            "Repository file could not be located.");
    }
}