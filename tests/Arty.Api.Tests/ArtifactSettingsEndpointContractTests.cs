using System.Text.RegularExpressions;
using Xunit;

namespace Arty.Api.Tests;

public sealed class ArtifactSettingsEndpointContractTests
{
    [Fact]
    public void
        ArtifactTypePublicCreate_DoesNotAcceptScopeOrStableKey()
    {
        var source =
            Read(
                "apps",
                "arty-api",
                "Endpoints",
                "ArtifactTypeEndpoints.cs");

        Assert.Matches(
            new Regex(
                @"public\s+sealed\s+record\s+CreateArtifactTypeRequest\s*\(\s*string\s+Name,\s*string\?\s+Description\s*\);",
                RegexOptions.Singleline),
            source);

        Assert.DoesNotMatch(
            new Regex(
                @"CreateArtifactTypeRequest\s*\([^)]*\bScope\b",
                RegexOptions.Singleline),
            source);

        Assert.DoesNotMatch(
            new Regex(
                @"CreateArtifactTypeRequest\s*\([^)]*\bStableKey\b",
                RegexOptions.Singleline),
            source);
    }

    [Fact]
    public void
        ApplicabilityConfiguration_IsTargetScopedAndPermissionProtected()
    {
        var source =
            Read(
                "apps",
                "arty-api",
                "Endpoints",
                "ArtifactApplicabilityConfigurationEndpoints.cs");

        Assert.Contains(
            "/api/organizations/{organizationId:guid}/artifacts/settings/applicability",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".EnforceTargetOrganizationBoundary()",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Artifact",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "GovernanceManage",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "DefinitionSchemaActorContextFactory",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        ApplicabilityPublicCreate_DoesNotAcceptStableKey()
    {
        var source =
            Read(
                "apps",
                "arty-api",
                "Endpoints",
                "ArtifactApplicabilityConfigurationEndpoints.cs");

        Assert.Matches(
            new Regex(
                @"CreateArtifactApplicabilityDefinitionRequest\s*\(\s*string\s+Name,\s*string\?\s+Description,\s*string\s+SelectionMode,\s*int\s+DisplayOrder\s*\);",
                RegexOptions.Singleline),
            source);

        Assert.DoesNotMatch(
            new Regex(
                @"CreateArtifactApplicabilityDefinitionRequest\s*\([^)]*\bStableKey\b",
                RegexOptions.Singleline),
            source);

        Assert.Matches(
            new Regex(
                @"CreateArtifactApplicabilityValueRequest\s*\(\s*string\s+Name,\s*string\?\s+Description,\s*int\s+DisplayOrder\s*\);",
                RegexOptions.Singleline),
            source);

        Assert.DoesNotMatch(
            new Regex(
                @"CreateArtifactApplicabilityValueRequest\s*\([^)]*\bStableKey\b",
                RegexOptions.Singleline),
            source);
    }

    private static string Read(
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
                        "tests")))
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
