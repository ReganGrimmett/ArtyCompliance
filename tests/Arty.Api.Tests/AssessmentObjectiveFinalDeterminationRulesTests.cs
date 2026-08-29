using Arty.Application.AssessmentExecution;
using Arty.Application.Frameworks;

namespace Arty.Api.Tests;

public sealed class
    AssessmentObjectiveFinalDeterminationRulesTests
{
    [Theory]
    [InlineData(null, "NotSet")]
    [InlineData("", "NotSet")]
    [InlineData("NotSet", "NotSet")]
    [InlineData("notset", "NotSet")]
    [InlineData("Met", "Met")]
    [InlineData("NotMet", "NotMet")]
    [InlineData("NotApplicable", "NotApplicable")]
    public void Normalize_UsesCanonicalDomainValues(
        string? input,
        string expected)
    {
        Assert.Equal(
            expected,
            AssessmentObjectiveFinalDeterminationRules
                .Normalize(
                    input));
    }

    [Fact]
    public void NotSet_MapsToNeedsEvidenceWithoutPersistingAFalseDetermination()
    {
        Assert.Equal(
            FrameworkDeterminations
                .NeedsEvidence,
            AssessmentObjectiveFinalDeterminationRules
                .ToEvaluationState(
                    "NotSet"));

        Assert.Equal(
            "NotSet",
            AssessmentObjectiveFinalDeterminationRules
                .FromPersistence(
                    null));
    }

    [Theory]
    [InlineData("Met", "Met")]
    [InlineData("NotMet", "NotMet")]
    [InlineData("NotApplicable", "NotApplicable")]
    public void SubstantiveValues_RoundTrip(
        string value,
        string expected)
    {
        var persistence =
            AssessmentObjectiveFinalDeterminationRules
                .ToEvaluationState(
                    value);

        Assert.Equal(
            expected,
            AssessmentObjectiveFinalDeterminationRules
                .FromPersistence(
                    persistence));
    }

    [Fact]
    public void UnknownValue_FailsClosed()
    {
        Assert.Throws<
            ArgumentOutOfRangeException>(
                () =>
                    AssessmentObjectiveFinalDeterminationRules
                        .Normalize(
                            "TrendingMet"));
    }
}