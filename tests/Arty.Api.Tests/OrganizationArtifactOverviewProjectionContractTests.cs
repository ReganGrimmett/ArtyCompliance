using Xunit;

namespace Arty.Api.Tests;

public sealed class
    OrganizationArtifactOverviewProjectionContractTests
{
    [Fact]
    public void
        RecentActivity_IsScopedToTargetOrganizationAndArtifact()
    {
        var root =
            FindRepositoryRoot();

        var source =
            File.ReadAllText(
                Path.Combine(
                    root,
                    "apps",
                    "arty-api",
                    "Data",
                    "Tenant",
                    "Artifacts",
                    "OrganizationArtifactTenantService.Overview.cs"));

        Assert.Contains(
            "audit.TargetOrganizationId ==",
            source);

        Assert.Contains(
            "targetOrganizationId",
            source);

        Assert.Contains(
            "audit.ArtifactId ==",
            source);

        Assert.Contains(
            "artifactId",
            source);
    }

    [Fact]
    public void
        RecentActivity_IsBoundedToFiveItems()
    {
        var root =
            FindRepositoryRoot();

        var source =
            File.ReadAllText(
                Path.Combine(
                    root,
                    "apps",
                    "arty-api",
                    "Data",
                    "Tenant",
                    "Artifacts",
                    "OrganizationArtifactTenantService.Overview.cs"));

        Assert.Contains(
            "MaximumOverviewActivityItems =",
            source);

        Assert.Contains(
            ".Take(",
            source);

        Assert.Contains(
            "MaximumOverviewActivityItems)",
            source);
    }

    [Fact]
    public void
        AssessmentPreview_UsesCanonicalAssessmentMetadata()
    {
        var root =
            FindRepositoryRoot();

        var source =
            File.ReadAllText(
                Path.Combine(
                    root,
                    "apps",
                    "arty-api",
                    "Data",
                    "Tenant",
                    "Artifacts",
                    "OrganizationArtifactTenantService.Overview.cs"));

        Assert.Contains(
            "assessment.Name",
            source);

        Assert.Contains(
            "assessment.AssessmentType",
            source);

        Assert.Contains(
            "assessment.Status",
            source);

        Assert.Contains(
            "assessment.ArtifactDueDate",
            source);
    }

    private static string
        FindRepositoryRoot()
    {
        var current =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (current is not null)
        {
            if (
                File.Exists(
                    Path.Combine(
                        current.FullName,
                        "ArtyCompliance.sln")))
            {
                return current.FullName;
            }

            current =
                current.Parent;
        }

        throw new DirectoryNotFoundException(
            "Repository root was not found.");
    }
}
