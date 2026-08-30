using Arty.Application.AssessmentExecution;

namespace Arty.Api.Tests;

public sealed class
    AssessmentObjectiveOperationalRulesTests
{
    [Fact]
    public void PreparationStatuses_AcceptCanonicalIncompleteCombination()
    {
        var result =
            AssessmentObjectiveOperationalRules
                .NormalizeStatusSelection(
                    new[]
                    {
                        "NeedsArtifact",
                        "NeedsDocumentation",
                        "NeedsArtifact"
                    });

        Assert.Equal(
            new[]
            {
                AssessmentObjectiveOperationalStatusValues
                    .NeedsDocumentation,
                AssessmentObjectiveOperationalStatusValues
                    .NeedsArtifact
            },
            result);
    }

    [Fact]
    public void PreparationStatuses_CompleteIsMutuallyExclusive()
    {
        var exception =
            Assert.Throws<ArgumentException>(
                () =>
                    AssessmentObjectiveOperationalRules
                        .NormalizeStatusSelection(
                            new[]
                            {
                                "Complete",
                                "NeedsArtifact"
                            }));

        Assert.Contains(
            "Complete cannot be combined",
            exception.Message,
            StringComparison.Ordinal);
    }

    [Fact]
    public void PreparationStatuses_NormalizeCaseToCanonicalValues()
    {
        var result =
            AssessmentObjectiveOperationalRules
                .NormalizeStatusSelection(
                    new[]
                    {
                        "needsdocumentation",
                        "NEEDMOREINFORMATION"
                    });

        Assert.Equal(
            new[]
            {
                "NeedsDocumentation",
                "NeedMoreInformation"
            },
            result);
    }

    [Fact]
    public void PreparationStatuses_RejectUnknownValues()
    {
        Assert.Throws<
            ArgumentOutOfRangeException>(
            () =>
                AssessmentObjectiveOperationalRules
                    .NormalizeStatusSelection(
                        new[]
                        {
                            "NeedsEvidence"
                        }));
    }

    [Theory]
    [InlineData("Met", "Met")]
    [InlineData("met", "Met")]
    [InlineData("NotMet", "NotMet")]
    [InlineData("notmet", "NotMet")]
    [InlineData(
        "NotApplicable",
        "NotApplicable")]
    public void TrendingDetermination_NormalizesCanonicalDomain(
        string input,
        string expected)
    {
        Assert.Equal(
            expected,
            AssessmentObjectiveOperationalRules
                .NormalizeTrendingDetermination(
                    input));
    }

    [Theory]
    [InlineData("TrendingMet")]
    [InlineData("TrendingNotMet")]
    [InlineData("NeedsEvidence")]
    public void TrendingDetermination_RejectsLegacyDomainValues(
        string input)
    {
        Assert.Throws<
            ArgumentOutOfRangeException>(
            () =>
                AssessmentObjectiveOperationalRules
                    .NormalizeTrendingDetermination(
                        input));
    }

    [Fact]
    public void TrendingDetermination_AllowsUnset()
    {
        Assert.Equal(
            AssessmentObjectiveOperationalTrendingValues
                .NotSet,
            AssessmentObjectiveOperationalRules
                .NormalizeTrendingDetermination(
                    null));

        Assert.Equal(
            AssessmentObjectiveOperationalTrendingValues
                .NotSet,
            AssessmentObjectiveOperationalRules
                .NormalizeTrendingDetermination(
                    " "));
    }

    [Fact]
    public void StatusSelectionsEqual_IsOrderAndCaseInsensitiveAfterNormalization()
    {
        Assert.True(
            AssessmentObjectiveOperationalRules
                .StatusSelectionsEqual(
                    new[]
                    {
                        "NeedsArtifact",
                        "NeedsDocumentation"
                    },
                    new[]
                    {
                        "needsdocumentation",
                        "needsartifact"
                    }));
    }
}