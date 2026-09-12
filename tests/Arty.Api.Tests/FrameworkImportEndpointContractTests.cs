using System.Text.RegularExpressions;

namespace Arty.Api.Tests;

public sealed class FrameworkImportEndpointContractTests
{
    [Fact]
    public void ImportRoute_RequiresFrameworkManage()
    {
        var registration =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "FrameworksEndpoints.cs");

        var import =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "FrameworksEndpoints.Import.cs");

        Assert.Contains(
            "MapFrameworkImportEndpoints(",
            registration);

        Assert.Contains(
            "\"/import\"",
            import);

        Assert.Contains(
            "ArtyPermissions.Framework.Manage",
            import);
    }

    [Fact]
    public void ImportContract_CarriesCompleteDraftDefinition()
    {
        var contracts =
            ReadRepositoryFile(
                "shared",
                "Arty.Contracts",
                "Frameworks",
                "FrameworkContracts.cs");

        Assert.Contains(
            "ImportFrameworkRequest(",
            contracts);

        Assert.Contains(
            "IReadOnlyList<FrameworkNodeInput>? Nodes",
            contracts);

        Assert.Contains(
            "FrameworkScoringProfileInput? ScoringProfile",
            contracts);
    }

    [Fact]
    public void ImportLifecycle_IsOrganizationOwnedDraftOnly()
    {
        var source =
            ImportSource();

        Assert.Matches(
            @"FrameworkLayers\s*\.OrganizationConfiguration",
            source);

        Assert.Contains(
            "current.ActorOrganizationId ??",
            source);

        Assert.Contains(
            "FrameworkVersionStatuses.Draft",
            source);
    }

    [Fact]
    public void ImportLifecycle_ValidatesBeforePersistence()
    {
        var source =
            ImportSource();

        Assert.Contains(
            "ValidateFrameworkMetadata(",
            source);

        Assert.Contains(
            "ValidateDefinitionRequest(",
            source);

        Assert.Contains(
            "A framework with this code already exists.",
            source);

        var validationIndex =
            source.IndexOf(
                "ValidateDefinitionRequest(",
                StringComparison.Ordinal);

        var saveIndex =
            source.IndexOf(
                "SaveChangesAsync(",
                StringComparison.Ordinal);

        Assert.True(
            validationIndex >= 0 &&
            saveIndex > validationIndex);
    }

    [Fact]
    public void ImportLifecycle_IsAuditedAndUsesOneAtomicSave()
    {
        var source =
            ImportSource();

        Assert.Contains(
            "\"framework.imported\"",
            source);

        Assert.Contains(
            "BuildVersionContent(",
            source);

        Assert.Single(
            Regex.Matches(
                    source,
                    "SaveChangesAsync\\(")
                .Cast<Match>());
    }

    private static string ImportSource() =>
        ReadRepositoryFile(
            "apps",
            "arty-api",
            "Endpoints",
            "FrameworksEndpoints.Import.cs");

    private static string ReadRepositoryFile(
        params string[] parts)
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            var solution =
                Path.Combine(
                    directory.FullName,
                    "ArtyCompliance.sln");

            if (File.Exists(
                    solution))
            {
                return File.ReadAllText(
                    Path.Combine(
                        new[]
                        {
                            directory.FullName
                        }
                        .Concat(parts)
                        .ToArray()));
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "Repository root could not be resolved.");
    }
}