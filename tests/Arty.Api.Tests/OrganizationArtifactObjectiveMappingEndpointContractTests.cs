using System.Text.RegularExpressions;
using Xunit;

namespace Arty.Api.Tests;

public sealed class
    OrganizationArtifactObjectiveMappingEndpointContractTests
{
    [Fact]
    public void
        MappingMutationsRemainInsideTargetScopedArtifactLibrary()
    {
        var source =
            ReadEndpoint();

        Assert.Contains(
            "/api/organizations/{organizationId:guid}/artifacts/library",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".EnforceTargetOrganizationBoundary()",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        MappingMutationRoutesRequireArtifactUploadPermission()
    {
        var source =
            ReadEndpoint();

        foreach (
            var handler
            in new[]
            {
                "AddObjectiveMappingsAsync",
                "UpdateObjectiveMappingRationaleAsync",
                "RemoveObjectiveMappingAsync"
            })
        {
            Assert.Matches(
                new Regex(
                    $@"Map(?:Post|Put)\(.*?{handler}\).*?ArtyPermissions\.Artifact\.Upload",
                    RegexOptions.Singleline),
                source);
        }
    }

    [Fact]
    public void
        MappingMutationRequestsRequireArtifactConcurrency()
    {
        var source =
            ReadEndpoint();

        foreach (
            var request
            in new[]
            {
                "AddOrganizationArtifactObjectiveMappingsRequest",
                "UpdateOrganizationArtifactObjectiveMappingRationaleRequest",
                "RemoveOrganizationArtifactObjectiveMappingRequest"
            })
        {
            var match =
                Regex.Match(
                    source,
                    $@"{request}\(.*?\);",
                    RegexOptions.Singleline);

            Assert.True(
                match.Success);

            Assert.Contains(
                "ExpectedConcurrencyToken",
                match.Value,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void
        MappingMutationDoesNotUseAssessmentScopedActorResolution()
    {
        var source =
            ReadEndpoint();

        var start =
            source.IndexOf(
                "AddObjectiveMappingsAsync(",
                StringComparison.Ordinal);

        var end =
            source.IndexOf(
                "LinkToAssessmentAsync(",
                start,
                StringComparison.Ordinal);

        Assert.True(
            start >= 0);

        Assert.True(
            end > start);

        var mappingHandlers =
            source[
                start..end];

        Assert.Contains(
            "allowAssessmentScope:",
            mappingHandlers,
            StringComparison.Ordinal);

        Assert.Contains(
            "false",
            mappingHandlers,
            StringComparison.Ordinal);
    }

    private static string
        ReadEndpoint()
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
