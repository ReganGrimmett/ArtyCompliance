using System.Text.RegularExpressions;
using Xunit;

namespace Arty.Api.Tests;

public sealed class
    OrganizationArtifactCreationEndpointContractTests
{
    [Fact]
    public void
        CreateBoundaryAcceptsArtifactIdentityMappingsAndCreationConfiguration()
    {
        var source =
            ReadEndpoint();

        Assert.Contains(
            "OrganizationArtifactObjectiveMappingInput",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "OrganizationArtifactConfigurationInput",
            source,
            StringComparison.Ordinal);

        Assert.Matches(
            new Regex(
                @"request\.ObjectiveMappings\s*,\s*request\.Configuration\s*,\s*request\.AuthenticationSourceId\s*\)",
                RegexOptions.Singleline),
            source);

        Assert.DoesNotContain(
            "request.AssessmentAssociations",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        CreateRemainsTargetScopedAndArtifactUploadProtected()
    {
        var source =
            ReadEndpoint();

        Assert.Contains(
            ".EnforceTargetOrganizationBoundary()",
            source,
            StringComparison.Ordinal);

        Assert.Matches(
            new Regex(
                @"MapPost\(\s*""""\s*,\s*CreateAsync\s*\).*?ArtyPermissions\.Artifact\.Upload",
                RegexOptions.Singleline),
            source);

        Assert.Contains(
            "request.AuthenticationSourceId.HasValue",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Artimation.Connection.View",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        CreateContractOwnsOptionalAuthenticationSourceButNotRecipeOrScheduleBinding()
    {
        var source =
            ReadContracts();

        Assert.DoesNotContain(
            "OrganizationArtifactAssessmentAssociationInput",
            source,
            StringComparison.Ordinal);

        var configuration =
            Regex.Match(
                source,
                @"OrganizationArtifactConfigurationInput\(.*?\);",
                RegexOptions.Singleline);

        Assert.True(
            configuration.Success);

        Assert.DoesNotContain(
            "ArtimationDefinitionId",
            configuration.Value,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "ArtimationVersionId",
            configuration.Value,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "IntegrationConnectionId",
            configuration.Value,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "ScheduleExpression",
            configuration.Value,
            StringComparison.Ordinal);

        Assert.Contains(
            "AuthenticationSourceId",
            source,
            StringComparison.Ordinal);
    }

    private static string ReadEndpoint()
    {
        return ReadRepositoryFile(
            "apps",
            "arty-api",
            "Endpoints",
            "OrganizationArtifactLibraryEndpoints.cs");
    }

    private static string ReadContracts()
    {
        return ReadRepositoryFile(
            "apps",
            "arty-api",
            "Data",
            "Tenant",
            "Artifacts",
            "OrganizationArtifactTenantContracts.cs");
    }

    private static string ReadRepositoryFile(
        params string[] parts)
    {
        DirectoryInfo? directory =
            new(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            var path =
                parts.Aggregate(
                    directory.FullName,
                    Path.Combine);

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
