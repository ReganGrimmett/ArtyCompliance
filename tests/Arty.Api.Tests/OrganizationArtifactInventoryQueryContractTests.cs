using System.Text.RegularExpressions;

namespace Arty.Api.Tests;

public sealed class OrganizationArtifactInventoryQueryContractTests
{
    [Fact]
    public void Query_Exposes_Server_Filtering_And_Sorting()
    {
        var source = Read(
            "apps",
            "arty-api",
            "Data",
            "Tenant",
            "Artifacts",
            "OrganizationArtifactTenantContracts.cs");

        Assert.Contains("string? Status = null", source);
        Assert.Contains("string? Framework = null", source);
        Assert.Contains("string? SortField = null", source);
        Assert.Contains("string? SortDirection = null", source);
    }

    [Fact]
    public void Result_Exposes_Framework_And_Objective_Count()
    {
        var source = Read(
            "apps",
            "arty-api",
            "Data",
            "Tenant",
            "Artifacts",
            "OrganizationArtifactTenantContracts.cs");

        Assert.Contains("Guid? FrameworkId = null", source);
        Assert.Contains("string? FrameworkName = null", source);
        Assert.Contains("int ObjectiveMappingCount = 0", source);
    }

    [Fact]
    public void Endpoint_Forwards_Server_Query_State()
    {
        var source = Read(
            "apps",
            "arty-api",
            "Endpoints",
            "OrganizationArtifactLibraryEndpoints.cs");

        Assert.Contains("assessmentUsage", source);
        Assert.Contains("updatedWithinDays", source);
        Assert.Contains("sortField", source);
        Assert.Contains("sortDirection", source);
    }

    [Fact]
    public void Query_Filters_Before_Counting()
    {
        var source = Read(
            "apps",
            "arty-api",
            "Data",
            "Tenant",
            "Artifacts",
            "OrganizationArtifactTenantService.cs");

        var filter =
            source.IndexOf(
                "if (statusFilter is not null)",
                StringComparison.Ordinal);

        var count =
            source.IndexOf(
                "var totalCount =",
                filter,
                StringComparison.Ordinal);

        Assert.True(filter >= 0);
        Assert.True(count > filter);
    }

    [Fact]
    public void Query_Supports_Canonical_Sort_Fields()
    {
        var source = Read(
            "apps",
            "arty-api",
            "Data",
            "Tenant",
            "Artifacts",
            "OrganizationArtifactTenantService.cs");

        foreach (
            var field
            in new[]
            {
                "\"artifacttype\"",
                "\"framework\"",
                "\"objectivemappingcount\"",
                "\"assessmentusecount\"",
                "\"collectionmethod\"",
                "\"lastupdated\"",
                "\"status\""
            })
        {
            Assert.Contains(field, source);
        }
    }

    [Fact]
    public void Query_Orders_Before_Pagination()
    {
        var source = Read(
            "apps",
            "arty-api",
            "Data",
            "Tenant",
            "Artifacts",
            "OrganizationArtifactTenantService.cs");

        var order =
            source.IndexOf(
                "var orderedQuery =",
                StringComparison.Ordinal);

        var skip =
            source.IndexOf(
                ".Skip(",
                order,
                StringComparison.Ordinal);

        var take =
            source.IndexOf(
                ".Take(",
                skip,
                StringComparison.Ordinal);

        Assert.True(order >= 0);
        Assert.True(skip > order);
        Assert.True(take > skip);
    }

    [Fact]
    public void Objective_Projection_Is_Assessable_And_Stable()
    {
        var source = Read(
            "apps",
            "arty-api",
            "Data",
            "Tenant",
            "Artifacts",
            "OrganizationArtifactTenantService.cs");

        Assert.Contains("mapping.LogicalNodeId", source);
        Assert.Contains("node.LogicalNodeId", source);
        Assert.Contains("node.IsAssessable", source);
        Assert.Contains("FrameworkNodeTypes.Objective", source);
        Assert.Contains("FrameworkNodeTypes.SubObjective", source);
    }

    [Fact]
    public void Sorting_Uses_Deterministic_Artifact_Tie_Breaker()
    {
        var source = Read(
            "apps",
            "arty-api",
            "Data",
            "Tenant",
            "Artifacts",
            "OrganizationArtifactTenantService.cs");

        var matches =
            Regex.Matches(
                source,
                @"ThenBy\(\s*value\s*=>\s*value\.Artifact\.Id\)");

        Assert.True(matches.Count >= 8);
    }

    private static string Read(
        params string[] segments)
    {
        DirectoryInfo? directory =
            new(AppContext.BaseDirectory);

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
                        "tests"))
            )
            {
                var path =
                    segments.Aggregate(
                        directory.FullName,
                        Path.Combine);

                return File.ReadAllText(path);
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "Repository root could not be located.");
    }
}