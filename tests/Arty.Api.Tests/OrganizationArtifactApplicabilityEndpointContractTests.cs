using System.Text.RegularExpressions;
using Xunit;

namespace Arty.Api.Tests;

public sealed class
    OrganizationArtifactApplicabilityEndpointContractTests
{
    [Fact]
    public void
        LibraryExposesReplaceApplicabilityMutation()
    {
        var source =
            Read();

        Assert.Contains(
            "/{artifactId:guid}/applicability",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ReplaceApplicabilityAsync",
            source,
            StringComparison.Ordinal);

        Assert.Matches(
            new Regex(
                @"ReplaceOrganizationArtifactApplicabilityRequest\s+request",
                RegexOptions.Singleline),
            source);

        Assert.Contains(
            "ArtyPermissions.Artifact.Upload",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        ListAcceptsRepeatedApplicabilityQueryValues()
    {
        var source =
            Read();

        Assert.Matches(
            new Regex(
                @"string\[\]\?\s+applicability",
                RegexOptions.Singleline),
            source);

        Assert.Matches(
            new Regex(
                @"sortDirection\s*,\s*applicability",
                RegexOptions.Singleline),
            source);
    }

    private static string Read()
    {
        DirectoryInfo? directory =
            new(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            var path =
                Path.Combine(
                    directory.FullName,
                    "apps",
                    "arty-api",
                    "Endpoints",
                    "OrganizationArtifactLibraryEndpoints.cs");

            if (File.Exists(path))
            {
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
