namespace Arty.Api.Tests;

public sealed class
    OrganizationArtifactRichTextEditLeaseContractTests
{
    [Fact]
    public void
        StructuredRichTextMutation_RequiresOwnedActiveArtifactNarrativeLease()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "OrganizationArtifactLibraryEndpoints.cs");

        Assert.Contains(
            "GovernedRichTextEditLeaseTenantService",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "RequireOwnedActiveAsync(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "GovernedRichTextEditLeaseResourceTypes",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".ArtifactNarrative",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "request.EditLeaseToken",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "request.EditLeaseClientInstanceId",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        LeaseValidation_IsScopedOnlyToStructuredRichTextSubmission()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "OrganizationArtifactLibraryEndpoints.cs");

        Assert.Contains(
            "if (request.RichText is not null)",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        LeaseFailures_ReturnCanonicalLeaseErrorShape()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "OrganizationArtifactLibraryEndpoints.cs");

        Assert.Contains(
            "GovernedRichTextEditLeaseTenantException",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "exception.Code",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "exception.Lease",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "exception.StatusCode",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        UpdateRequest_SeparatesLeaseCredentialsFromRichTextPayload()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "OrganizationArtifactLibraryEndpoints.cs");

        Assert.Contains(
            "OrganizationArtifactRichTextInput?",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "Guid? EditLeaseToken",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "string? EditLeaseClientInstanceId",
            source,
            StringComparison.Ordinal);
    }

    private static string ReadRepositoryFile(
        params string[] segments)
    {
        DirectoryInfo? directory =
            new(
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
                        "tests"))
            )
            {
                var path =
                    segments.Aggregate(
                        directory.FullName,
                        Path.Combine);

                return File.ReadAllText(
                    path);
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "Repository root could not be located.");
    }
}
