using System.IO;
using System.Text.RegularExpressions;

namespace Arty.Api.Tests;

public sealed class
    GovernedRichTextReferencePersistenceContractTests
{
    [Fact]
    public void
        Validator_ExtractsAndServerResolvesEveryReference()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "RichText",
                "GovernedRichTextReferencePersistenceValidator.cs");

        Assert.Matches(
            new Regex(
                @"GovernedRichTextRules\s*\.\s*ExtractReferences\s*\(",
                RegexOptions.Singleline),
            source);

        Assert.Matches(
            new Regex(
                @"_referenceService\s*\.\s*ResolveAsync\s*\(",
                RegexOptions.Singleline),
            source);

        foreach (
            var property
            in new[]
            {
                "TargetObjectType",
                "TargetObjectId",
                "TargetVersionId",
                "TargetSectionId",
                "DisplayLabel"
            })
        {
            Assert.Matches(
                new Regex(
                    property +
                    @"\s*:\s*reference\s*\.\s*" +
                    property,
                    RegexOptions.Singleline),
                source);
        }

        Assert.Matches(
            new Regex(
                @"CurrentAssessmentId\s*:\s*currentAssessmentId",
                RegexOptions.Singleline),
            source);
    }

    [Fact]
    public void
        ArtifactNarratives_AreResolvedBeforeCanonicalUpdate()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "OrganizationArtifactLibraryEndpoints.cs");

        foreach (
            var field
            in new[]
            {
                "Description",
                "CollectionInstructions",
                "ReviewerGuidance"
            })
        {
            Assert.Matches(
                new Regex(
                    @"request\s*\.\s*RichText\s*\?\s*\.\s*" +
                    field +
                    @"\s*\?\s*\.\s*SchemaVersion",
                    RegexOptions.Singleline),
                source);

            Assert.Matches(
                new Regex(
                    @"request\s*\.\s*RichText\s*\?\s*\.\s*" +
                    field +
                    @"\s*\?\s*\.\s*ContentJson",
                    RegexOptions.Singleline),
                source);
        }

        Assert.Matches(
            new Regex(
                @"currentAssessmentId\s*:\s*null",
                RegexOptions.Singleline),
            source);

        Assert.True(
            Regex.Matches(
                source,
                @"referenceValidator\s*\.\s*ValidateAsync\s*\(",
                RegexOptions.Singleline)
                .Count >= 3);

        var validationIndex =
            source.IndexOf(
                ".ValidateAsync(",
                StringComparison.Ordinal);

        var updateIndex =
            source.IndexOf(
                "service.UpdateAsync(",
                StringComparison.Ordinal);

        Assert.True(
            validationIndex >= 0 &&
            updateIndex > validationIndex,
            "Artifact references must be authorized before the canonical Artifact update executes.");
    }

    [Fact]
    public void
        ObjectiveNarratives_AreResolvedInExactAssessmentScope()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "AssessmentExecutionObjectiveOperationalEndpoints.cs");

        foreach (
            var field
            in new[]
            {
                "ImplementationStatement",
                "SummaryNotes",
                "C3PaoAssessmentNotes"
            })
        {
            Assert.Matches(
                new Regex(
                    @"request\s*\.\s*" +
                    field +
                    @"\s*\?\s*\.\s*SchemaVersion",
                    RegexOptions.Singleline),
                source);

            Assert.Matches(
                new Regex(
                    @"request\s*\.\s*" +
                    field +
                    @"\s*\?\s*\.\s*ContentJson",
                    RegexOptions.Singleline),
                source);
        }

        Assert.True(
            Regex.Matches(
                source,
                @"referenceValidator\s*\.\s*ValidateAsync\s*\(",
                RegexOptions.Singleline)
                .Count >= 3);

        Assert.True(
            Regex.Matches(
                source,
                @"assessmentId\s*,",
                RegexOptions.Singleline)
                .Count >= 3);

        Assert.Contains(
            "GovernedRichTextReferenceTenantException",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        TemporaryUnresolvedReferenceGuards_AreRetired()
    {
        var artifact =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artifacts",
                "OrganizationArtifactTenantService.RichText.cs");

        var objective =
            ReadRepositoryFile(
                "shared",
                "Arty.Application",
                "AssessmentExecution",
                "AssessmentObjectiveRichTextRules.cs");

        Assert.DoesNotContain(
            "artifact.rich_text.reference_resolution_required",
            artifact,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "Objective rich-text does not yet accept unresolved Arty references.",
            objective,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        ObjectiveGovernedImages_RemainFailClosed()
    {
        var objective =
            ReadRepositoryFile(
                "shared",
                "Arty.Application",
                "AssessmentExecution",
                "AssessmentObjectiveRichTextRules.cs");

        Assert.Contains(
            "ContainsImageNodes",
            objective,
            StringComparison.Ordinal);

        Assert.Contains(
            "Objective rich-text does not support governed image assets.",
            objective,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        PersistenceValidator_IsScopedWithReferenceResolver()
    {
        var program =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Program.cs");

        Assert.Contains(
            "GovernedRichTextReferenceTenantService",
            program,
            StringComparison.Ordinal);

        Assert.Contains(
            "GovernedRichTextReferencePersistenceValidator",
            program,
            StringComparison.Ordinal);

        Assert.Contains(
            "AddScoped",
            program,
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
