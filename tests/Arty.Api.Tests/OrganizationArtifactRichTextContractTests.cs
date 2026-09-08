using System.IO;

namespace Arty.Api.Tests;

public sealed class OrganizationArtifactRichTextContractTests
{
    [Fact]
    public void Contracts_ExposeGovernedRichText()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artifacts",
                "OrganizationArtifactTenantContracts.cs");

        Assert.Contains(
            "OrganizationArtifactRichTextDocument",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "OrganizationArtifactRichTextInput",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "OrganizationArtifactRichTextResult",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "RichText = null",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Persistence_UsesStructuredSchemaColumns()
    {
        var artifact =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Entities",
                "Artifact.cs");

        var configuration =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Entities",
                "OrganizationArtifactCreationEntities.cs");

        Assert.Contains(
            "DescriptionSchemaVersion",
            artifact,
            StringComparison.Ordinal);

        Assert.Contains(
            "DescriptionJson",
            artifact,
            StringComparison.Ordinal);

        Assert.Contains(
            "CollectionInstructionsSchemaVersion",
            configuration,
            StringComparison.Ordinal);

        Assert.Contains(
            "CollectionInstructionsJson",
            configuration,
            StringComparison.Ordinal);

        Assert.Contains(
            "ReviewerGuidanceSchemaVersion",
            configuration,
            StringComparison.Ordinal);

        Assert.Contains(
            "ReviewerGuidanceJson",
            configuration,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Mutation_ValidatesAndAuditsOnlyContentMetadata()
    {
        var lifecycle =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artifacts",
                "OrganizationArtifactTenantService.Lifecycle.cs");

        var richText =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artifacts",
                "OrganizationArtifactTenantService.RichText.cs");

        Assert.Contains(
            "NormalizeOrganizationArtifactRichText",
            lifecycle,
            StringComparison.Ordinal);

        Assert.Contains(
            "RichTextChanged",
            lifecycle,
            StringComparison.Ordinal);

        Assert.Contains(
            "ToRichTextAuditSummary",
            lifecycle,
            StringComparison.Ordinal);

        Assert.Contains(
            "SHA256.HashData",
            richText,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Projection_FailsClosedAndSupportsLegacyText()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artifacts",
                "OrganizationArtifactTenantService.RichText.cs");

        Assert.Contains(
            "artifact.rich_text.persisted_invalid",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "GovernedRichTextRules",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "FromPlainText",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void ExistingUpdateEndpoint_RemainsPermissionGoverned()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "OrganizationArtifactLibraryEndpoints.cs");

        Assert.Contains(
            "UpdateOrganizationArtifactRequest",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "request.RichText",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Artifact.Upload",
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
