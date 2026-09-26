using Xunit;

namespace Arty.Api.Tests;

public sealed class
    FindingsPoamWorkspaceReadEndpointContractTests
{
    private static readonly string Source =
        File.ReadAllText(
            RepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "FindingsPoamWorkspaceReadEndpoints.cs"));

    [Fact]
    public void UsesCanonicalTargetScopedReadRoutes()
    {
        Assert.Contains(
            "/api/organizations/{organizationId:guid}/findings/summary",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "/api/organizations/{organizationId:guid}/poam/summary",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "/api/organizations/{organizationId:guid}/poam/inventory",
            Source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void KeepsFindingAndPoamPermissionsSeparate()
    {
        Assert.Contains(
            "ArtyPermissions.Finding.View",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Poam.View",
            Source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void ReauthorizesAgainstActiveTargetOrganization()
    {
        Assert.Contains(
            "ICurrentSecurityContext",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "current.TargetOrganizationId !=",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "organizationId",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "Results.Forbid()",
            Source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void ReadsCanonicalFindingAndPoamEntities()
    {
        Assert.Contains(
            "Set<AssessmentFinding>()",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "Set<AssessmentPoamPlan>()",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "Set<AssessmentPoamItem>()",
            Source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void DoesNotIntroduceParallelPersistence()
    {
        Assert.DoesNotContain(
            "Add(",
            Source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "SaveChanges",
            Source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void SupportsServerSidePoamSearchFilteringSortingAndPaging()
    {
        foreach (
            var marker
            in new[]
            {
                "normalizedSearch",
                "normalizedStatus",
                "normalizedPurpose",
                "overdueOnly",
                "normalizedSort",
                "sortDirection",
                "ValidatePagination"
            })
        {
            Assert.Contains(
                marker,
                Source,
                StringComparison.Ordinal);
        }
    }

    private static string RepositoryFile(
        params string[] segments)
    {
        var current =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (current is not null)
        {
            if (
                Directory.Exists(
                    Path.Combine(
                        current.FullName,
                        "apps")) &&
                Directory.Exists(
                    Path.Combine(
                        current.FullName,
                        "tests")))
            {
                return Path.Combine(
                    new[]
                    {
                        current.FullName
                    }
                    .Concat(
                        segments)
                    .ToArray());
            }

            current =
                current.Parent;
        }

        throw new InvalidOperationException(
            "Repository root could not be resolved.");
    }
}
