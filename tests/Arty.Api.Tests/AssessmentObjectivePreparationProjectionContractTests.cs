using System;
using System.IO;
using System.Linq;
using Arty.Application.AssessmentExecution;
using Xunit;

namespace Arty.Api.Tests;

public sealed class
    AssessmentObjectivePreparationProjectionContractTests
{
    [Theory]
    [InlineData(null, "NeedsEvidence")]
    [InlineData("NotSet", "NeedsEvidence")]
    [InlineData("Met", "Met")]
    [InlineData("NotMet", "NotMet")]
    [InlineData("NotApplicable", "NotApplicable")]
    public void
        PreliminaryScoring_MapsTrendingToEvaluationState(
            string? trending,
            string expected)
    {
        Assert.Equal(
            expected,
            AssessmentObjectivePreliminaryScoringRules
                .ToEvaluationState(
                    trending));
    }

    [Fact]
    public void
        ProjectionBoundary_UsesCanonicalPreparationAndTrending()
    {
        var contracts =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentExecutionContracts.cs");

        var projection =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentExecutionPreparationProjectionTenantService.cs");

        var operational =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentExecutionObjectiveOperationalTenantService.cs");

        Assert.Contains(
            "PreparationStatuses",
            contracts,
            StringComparison.Ordinal);

        Assert.Contains(
            "AssessmentObjectivePreparationRollupRules",
            projection,
            StringComparison.Ordinal);

        Assert.Contains(
            "AssessmentObjectivePreliminaryScoringRules",
            projection,
            StringComparison.Ordinal);

        Assert.Contains(
            "FrameworkScoringEngine",
            projection,
            StringComparison.Ordinal);

        Assert.Contains(
            "RollUpPreparationEvaluation",
            projection,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "AdvanceAssessment(",
            projection,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "AddAssessmentRevision(",
            projection,
            StringComparison.Ordinal);

        Assert.Contains(
            "RecalculatePreparationProjectionAsync",
            operational,
            StringComparison.Ordinal);

        Assert.Contains(
            "PreparationUpdated",
            operational,
            StringComparison.Ordinal);

        Assert.Contains(
            "TrendingUpdated",
            operational,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        PreliminaryProjection_DoesNotWriteFormalDeterminationState()
    {
        var projection =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentExecutionPreparationProjectionTenantService.cs");

        Assert.DoesNotContain(
            ".Determination =",
            projection,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            ".WorkflowState =",
            projection,
            StringComparison.Ordinal);

        Assert.Contains(
            "node.Determination",
            projection,
            StringComparison.Ordinal);

        Assert.Contains(
            "string.IsNullOrWhiteSpace",
            projection,
            StringComparison.Ordinal);
    }

    private static string
        ReadRepositoryFile(
            params string[] pathParts)
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (
            directory is not null
        )
        {
            var candidate =
                Path.Combine(
                    new[]
                    {
                        directory.FullName
                    }
                    .Concat(
                        pathParts)
                    .ToArray());

            if (
                File.Exists(
                    candidate)
            )
            {
                return File.ReadAllText(
                    candidate);
            }

            directory =
                directory.Parent;
        }

        throw new FileNotFoundException(
            $"Repository file was not found: {string.Join(Path.DirectorySeparatorChar, pathParts)}");
    }
}