using Arty.Application.Readiness;

namespace Arty.Api.Tests.Readiness;

public sealed class ReadinessRulesTests
{
    [Fact]
    public void FullyHealthyAssessment_IsReady()
    {
        var result =
            AssessmentReadinessCalculator.Calculate(
                new AssessmentReadinessInput(
                    110,
                    110,
                    110,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0));

        Assert.Equal(
            100m,
            result.OverallPercent);

        Assert.Equal(
            ReadinessStatusKeys.Ready,
            result.StatusKey);
    }

    [Fact]
    public void UndeterminedAssessment_IsNotFullyReady()
    {
        var result =
            AssessmentReadinessCalculator.Calculate(
                new AssessmentReadinessInput(
                    110,
                    55,
                    55,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0));

        Assert.True(
            result.OverallPercent <
            100m);
    }

    [Fact]
    public void NotMetDeterminationsReduceHealth()
    {
        var result =
            AssessmentReadinessCalculator.Calculate(
                new AssessmentReadinessInput(
                    10,
                    10,
                    5,
                    5,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0));

        Assert.Equal(
            50m,
            result.DeterminationHealthPercent);
    }

    [Fact]
    public void OpenFindingsReduceFindingHealth()
    {
        var result =
            AssessmentReadinessCalculator.Calculate(
                new AssessmentReadinessInput(
                    10,
                    10,
                    10,
                    0,
                    0,
                    3,
                    0,
                    1,
                    0,
                    0,
                    0));

        Assert.Equal(
            25m,
            result.FindingHealthPercent);
    }

    [Fact]
    public void OverduePoamItemsReducePoamHealth()
    {
        var result =
            AssessmentReadinessCalculator.Calculate(
                new AssessmentReadinessInput(
                    10,
                    10,
                    10,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    4,
                    2));

        Assert.Equal(
            50m,
            result.PoamHealthPercent);
    }

    [Fact]
    public void NegativeCounters_AreRejected()
    {
        Assert.Throws<
            ArgumentOutOfRangeException>(
            () =>
                AssessmentReadinessCalculator.Calculate(
                    new AssessmentReadinessInput(
                        -1,
                        0,
                        0,
                        0,
                        0,
                        0,
                        0,
                        0,
                        0,
                        0,
                        0)));
    }

    [Fact]
    public void OverduePoamCannotExceedActivePoam()
    {
        Assert.Throws<
            ArgumentException>(
            () =>
                AssessmentReadinessCalculator.Calculate(
                    new AssessmentReadinessInput(
                        1,
                        1,
                        1,
                        0,
                        0,
                        0,
                        0,
                        0,
                        0,
                        1,
                        2)));
    }
}