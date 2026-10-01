using System;
using System.IO;
using System.Linq;
using Xunit;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsPrivilegedAccessInteractiveInventoryContractTests
{
    [Fact]
    public void
        Privileged_summary_exposes_exact_mockup_card_authority()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsPrivilegedAccessReadService.cs");

        foreach (
            var token in
            new[]
            {
                "int DistinctPrivilegedUsers,",
                "int DirectPrivilegedUsers,",
                "int GroupBasedPrivilegedUsers,",
                "int TotalAssignments,",
                "int ActiveAssignments,",
                "int EligibleAssignments,",
                "int PimAssignments,",
                "int? PendingReviewAssignments);"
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
        Distinct_user_path_counts_are_not_assignment_counts()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsPrivilegedAccessReadService.cs");

        Assert.Contains(
            "var directUsers =",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "var groupBasedUsers =",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".Select(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "value.ComplianceUserId",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".Distinct()",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Privileged_card_filters_use_existing_canonical_query_authority()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsPrivilegedAccessReadService.cs");

        foreach (
            var token in
            new[]
            {
                "string? AssignmentStates = null,",
                "string? AssignmentPaths = null,",
                "bool PimOnly = false,",
                "bool PendingReviewOnly = false,",
                "normalized.AssignmentStates",
                "normalized.AssignmentPaths",
                "normalized.PimOnly",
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
        Review_and_group_presentation_remain_permission_bounded()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsPrivilegedAccessReadService.cs");

        foreach (
            var token in
            new[]
            {
                "canViewGroups",
                "canViewChanges",
                "GroupDetailsVisible",
                "PendingReviewCount",
                "P.Groups.View",
                "P.ChangeReviews.View"
            })
        {
            Assert.Contains(
                token,
                source,
                StringComparison.Ordinal);
        }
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