namespace Arty.Api.Tests;

public sealed class
    OrganizationArtifactPublicationEndpointContractTests
{
    [Fact]
    public void
        OrganizationLibrary_RequiresPublishBeforeReviewDisposition()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "OrganizationArtifactLibraryWorkflowEndpoints.cs");

        Assert.Contains(
            "\"/{artifactId:guid}/publish\"",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "\"/{artifactId:guid}/review\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"/{artifactId:guid}/revisions\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"/{artifactId:guid}/history\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "OrganizationArtifactPublicationReviewRequest",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "request.RevisionId",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        PublicationAndGovernancePermissions_AreSeparated()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "OrganizationArtifactLibraryWorkflowEndpoints.cs");

        var publishIndex =
            source.IndexOf(
                "\"/{artifactId:guid}/publish\"",
                StringComparison.Ordinal);

        var uploadPermissionIndex =
            source.IndexOf(
                "ArtyPermissions.Artifact.Upload",
                publishIndex,
                StringComparison.Ordinal);

        var approveIndex =
            source.IndexOf(
                "\"/{artifactId:guid}/approve\"",
                StringComparison.Ordinal);

        var governancePermissionIndex =
            source.IndexOf(
                ".GovernanceManage",
                approveIndex,
                StringComparison.Ordinal);

        Assert.True(
            publishIndex >= 0);

        Assert.True(
            uploadPermissionIndex >
                publishIndex);

        Assert.True(
            approveIndex >= 0);

        Assert.True(
            governancePermissionIndex >
                approveIndex);
    }

    private static string ReadRepositoryFile(
        params string[] segments)
    {
        var root =
            FindRepositoryRoot();

        return File.ReadAllText(
            Path.Combine(
                new[]
                {
                    root
                }
                .Concat(
                    segments)
                .ToArray()));
    }

    private static string FindRepositoryRoot()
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
                        "tests"))
            )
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
