using System.Text.RegularExpressions;
using Xunit;

namespace Arty.Api.Tests;

public sealed class
    OrganizationArtifactCreationEndpointContractTests
{
    [Fact]
    public void
        CreateBoundaryAcceptsCanonicalCreationRelationships()
    {
        var source =
            Read();

        Assert.Contains(
            "OrganizationArtifactObjectiveMappingInput",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "OrganizationArtifactConfigurationInput",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "OrganizationArtifactAssessmentAssociationInput",
            source,
            StringComparison.Ordinal);

        Assert.Matches(
            new Regex(
                @"request\.ObjectiveMappings\s*,\s*request\.Configuration\s*,\s*request\.AssessmentAssociations",
                RegexOptions.Singleline),
            source);
    }

    [Fact]
    public void
        CreateRemainsTargetScopedAndArtifactUploadProtected()
    {
        var source =
            Read();

        Assert.Contains(
            ".EnforceTargetOrganizationBoundary()",
            source,
            StringComparison.Ordinal);

        Assert.Matches(
            new Regex(
                @"MapPost\(\s*""""\s*,\s*CreateAsync\s*\).*?ArtyPermissions\.Artifact\.Upload",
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
