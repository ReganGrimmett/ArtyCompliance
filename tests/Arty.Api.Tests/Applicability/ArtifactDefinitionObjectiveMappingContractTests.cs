using System.Text.RegularExpressions;

namespace Arty.Api.Tests.Applicability;

public sealed class
    ArtifactDefinitionObjectiveMappingContractTests
{
    [Fact]
    public void
        PublicationValidation_AllowsOnlyObjectiveAndSubObjectiveNodeTypes()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artifacts",
                "ArtifactApplicabilityTenantService.cs");

        var method =
            Slice(
                source,
                "private async Task ValidateObjectiveMappingsAsync(",
                "    private static void ValidateApplicabilityShape");

        Assert.Contains(
            "FrameworkNodeTypes.Objective",
            method,
            StringComparison.Ordinal);

        Assert.Contains(
            "FrameworkNodeTypes.SubObjective",
            method,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "FrameworkNodeTypes.Control",
            method,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "FrameworkNodeTypes.Requirement",
            method,
            StringComparison.Ordinal);

        Assert.Contains(
            "!node.IsAssessable",
            method,
            StringComparison.Ordinal);

        Assert.Contains(
            "artifact_applicability.objective_required",
            method,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        PublicationValidation_RequiresAtLeastOneExactObjectiveMapping()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artifacts",
                "ArtifactApplicabilityTenantService.cs");

        Assert.Contains(
            "Artifact Definitions must map directly to at least one framework Objective or SubObjective.",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtifactDefinitionMappingScopes.Node",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "mapping.LogicalNodeId.Value == Guid.Empty",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        AssessmentMaterialization_ResolvesOnlyObjectiveAndSubObjectiveNodes()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artifacts",
                "ArtifactApplicabilityTenantService.Materialization.cs");

        Assert.Matches(
            new Regex(
                @"x\.CanonicalType\s*==\s*FrameworkNodeTypes\.Objective\s*\|\|\s*x\.CanonicalType\s*==\s*FrameworkNodeTypes\.SubObjective",
                RegexOptions.CultureInvariant),
            source);

        Assert.DoesNotMatch(
            new Regex(
                @"x\.CanonicalType\s*==\s*FrameworkNodeTypes\.Control\s*\|\|\s*x\.CanonicalType\s*==\s*FrameworkNodeTypes\.Requirement",
                RegexOptions.CultureInvariant),
            source);

        Assert.Contains(
            "x.IsAssessable",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        AssessmentMaterialization_PreservesStableLogicalIdentityAndFailsClosed()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artifacts",
                "ArtifactApplicabilityTenantService.Materialization.cs");

        Assert.Contains(
            "ArtifactDefinitionMappingScopes.Node",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "x.LogicalNodeId.HasValue",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".GroupBy(x => x.LogicalNodeId)",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".Where(x => x.Count() == 1)",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "invalidMapping",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "Objective/SubObjective is invalid",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        AssessmentBinding_RetainsLegacyPersistenceIdentityWithObjectiveSnapshotSemantics()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Entities",
                "AssessmentArtifactRequirementControlBinding.cs");

        Assert.Contains(
            "Legacy type/table name retained for migration compatibility.",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "Objective/SubObjective",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AssessmentFrameworkNodeId",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "FrameworkVersionIdSnapshot",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "LogicalNodeIdSnapshot",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Artimation_ConsumesResolvedObjectiveSnapshotWithoutChangingFingerprintShape()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artimation",
                "ArtimationEvidenceMaterializationTenantService.cs");

        Assert.Contains(
            "AssessmentArtifactRequirementControlBinding",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "The Assessment requirement has no resolved Objective/SubObjective associations.",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "LogicalNodeIdSnapshot",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComputeMappingFingerprint",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        ArtifactDefinitionVersion_PersistsStableObjectiveLogicalNodeIdentity()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artifacts",
                "ArtifactDefinitionTenantService.cs");

        Assert.Matches(
            new Regex(
                @"LogicalNodeId\s*=\s*mapping\.LogicalNodeId",
                RegexOptions.CultureInvariant),
            source);

        Assert.Contains(
            "AssessmentArtifactRequirementControlBinding",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "LogicalNodeIdSnapshot",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "applicableObjectivesByVersion",
            source,
            StringComparison.Ordinal);
    }

    private static string Slice(
        string source,
        string startMarker,
        string endMarker)
    {
        var start =
            source.IndexOf(
                startMarker,
                StringComparison.Ordinal);

        if (start < 0)
        {
            throw new InvalidOperationException(
                $"Start marker was not found: {startMarker}");
        }

        var end =
            source.IndexOf(
                endMarker,
                start,
                StringComparison.Ordinal);

        if (end <= start)
        {
            throw new InvalidOperationException(
                $"End marker was not found after start marker: {endMarker}");
        }

        return source[
            start..
            end];
    }

    private static string ReadRepositoryFile(
        params string[] pathParts)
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
                    pathParts)
                .ToArray()));
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? current =
            new(
                AppContext.BaseDirectory);

        while (current is not null)
        {
            if (
                Directory.Exists(
                    Path.Combine(
                        current.FullName,
                        "apps",
                        "arty-api")) &&
                Directory.Exists(
                    Path.Combine(
                        current.FullName,
                        "tests",
                        "Arty.Api.Tests")))
            {
                return current.FullName;
            }

            current =
                current.Parent;
        }

        throw new InvalidOperationException(
            "Repository root could not be located.");
    }
}