using System.Text.RegularExpressions;

namespace Arty.Api.Tests;

public sealed class
    AssessmentObjectiveOperationalMigrationContractTests
{
    [Fact]
    public void
        Migration_BackfillsOnlyDeterministicLegacyObjectiveState()
    {
        var source =
            ReadMigration();

        Assert.Contains(
            "assessment_execution_node_states AS legacy",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "legacy.\"ImplementationStatement\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "legacy.\"TrendingDetermination\" = 'TrendingMet'",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "legacy.\"TrendingDetermination\" = 'TrendingNotMet'",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "'Met', 'NotMet', 'NotApplicable'",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ELSE NULL",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Migration_DoesNotAdoptAmbiguousLegacyObjectiveFields()
    {
        var source =
            ReadMigration();

        var forbiddenLegacyReferences =
            new[]
            {
                "legacy.\"AssessmentNotes\"",
                "legacy.\"OrganizationFacingNotes\"",
                "legacy.\"AssessorNotes\"",
                "legacy.\"AssessmentMethodsJson\"",
                "legacy.\"AssignedAssessorUserId\"",
                "legacy.\"DueDateUtc\""
            };

        foreach (
            var forbidden
            in forbiddenLegacyReferences)
        {
            Assert.DoesNotContain(
                forbidden,
                source,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void
        Migration_DoesNotInferPreparationOrC3PaoEvidenceStatuses()
    {
        var source =
            ReadMigration();

        Assert.DoesNotMatch(
            new Regex(
                @"(?is)INSERT\s+INTO\s+assessment_objective_preparation_statuses"),
            source);

        Assert.DoesNotMatch(
            new Regex(
                @"(?is)INSERT\s+INTO\s+assessment_objective_c3pao_evidence_statuses"),
            source);
    }

    [Fact]
    public void
        Migration_UsesLegacyIdentityAndConcurrencyWithoutGeneratingAmbiguousValues()
    {
        var source =
            ReadMigration();

        Assert.Contains(
            "legacy.\"Id\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "legacy.\"ConcurrencyToken\"",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "gen_random_uuid",
            source,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "uuid_generate",
            source,
            StringComparison.OrdinalIgnoreCase);
    }

    private static string
        ReadMigration()
    {
        var root =
            FindRepositoryRoot();

        var path =
            Path.Combine(
                root,
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Migrations",
                "20260829134845_Step234D1SObjectiveOperationalState.cs");

        return File.ReadAllText(
            path);
    }

    private static string
        FindRepositoryRoot()
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (
                File.Exists(
                    Path.Combine(
                        directory.FullName,
                        "ArtyCompliance.sln")))
            {
                return directory.FullName;
            }

            directory =
                directory.Parent;
        }

        throw new DirectoryNotFoundException(
            "ArtyCompliance repository root could not be resolved.");
    }
}