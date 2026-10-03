using System.Text.RegularExpressions;
using Xunit;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationSemanticPublicationWiringTests
{
    [Fact]
    public void Draft_and_publish_use_strict_publication_compiler()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artimation",
                "ArtimationRecipeTenantService.cs");

        Assert.Equal(
            2,
            Regex.Matches(
                source,
                @"ArtimationWorkflowCompiler\s*\.\s*CompileForPublication\s*\(\s*normalized\.SchemaVersion",
                RegexOptions.Singleline)
                .Count);
    }

    [Fact]
    public void Historical_recipe_resolution_keeps_compatibility_compiler()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artimation",
                "ArtimationRecipeTenantService.cs");

        Assert.Matches(
            @"ArtimationWorkflowCompiler\s*\.\s*Compile\s*\(\s*version\.SchemaVersion",
            source);
    }

    [Fact]
    public void Valid_graph_publication_fixture_pins_catalog_action_version()
    {
        var source =
            ReadRepositoryFile(
                "tests",
                "Arty.Api.Tests",
                "Artimation",
                "ArtimationCompiledPlanPublicationTests.cs");

        Assert.Contains(
            "\"actionType\": \"windows.system-info\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"actionVersion\": 1",
            source,
            StringComparison.Ordinal);
    }

    private static string ReadRepositoryFile(
        params string[] relativePath)
    {
        var current =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (current is not null)
        {
            var candidate =
                Path.Combine(
                    new[]
                    {
                        current.FullName
                    }
                    .Concat(relativePath)
                    .ToArray());

            if (File.Exists(candidate))
            {
                return File.ReadAllText(
                    candidate);
            }

            current =
                current.Parent;
        }

        throw new InvalidOperationException(
            "Repository root could not be resolved.");
    }
}