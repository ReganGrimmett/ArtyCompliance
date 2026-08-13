using Arty.Application.Frameworks;

namespace Arty.Api.Tests.Frameworks;

public sealed class FrameworkScoringEngineTests
{
    [Fact]
    public void AdditiveScoring_AppliesConfiguredDeductions()
    {
        var onePoint =
            Guid.NewGuid();

        var threePoint =
            Guid.NewGuid();

        var fivePoint =
            Guid.NewGuid();

        var result =
            FrameworkScoringEngine.Calculate(
                110m,
                true,
                null,
                110m,
                new[]
                {
                    Rule(onePoint, -1m),
                    Rule(threePoint, -3m),
                    Rule(fivePoint, -5m)
                },
                new[]
                {
                    Determination(
                        onePoint,
                        FrameworkDeterminations.NotMet),

                    Determination(
                        threePoint,
                        FrameworkDeterminations.NotMet),

                    Determination(
                        fivePoint,
                        FrameworkDeterminations.NotMet)
                });

        Assert.Equal(
            101m,
            result.Score);

        Assert.True(
            result.IsComplete);
    }

    [Fact]
    public void Scoring_AllowsNegativeResults()
    {
        var nodes =
            Enumerable.Range(0, 23)
                .Select(_ => Guid.NewGuid())
                .ToArray();

        var result =
            FrameworkScoringEngine.Calculate(
                110m,
                true,
                null,
                110m,
                nodes.Select(
                    x => Rule(x, -5m)),
                nodes.Select(
                    x =>
                        Determination(
                            x,
                            FrameworkDeterminations.NotMet)));

        Assert.Equal(
            -5m,
            result.Score);
    }

    [Fact]
    public void RequiredNeedsEvidence_IsIncomplete()
    {
        var node =
            Guid.NewGuid();

        var result =
            FrameworkScoringEngine.Calculate(
                110m,
                true,
                null,
                110m,
                new[]
                {
                    Rule(node, -5m)
                },
                new[]
                {
                    Determination(
                        node,
                        FrameworkDeterminations.NeedsEvidence)
                });

        Assert.False(
            result.IsComplete);

        Assert.Equal(
            0,
            result.ResolvedRequiredCount);
    }

    [Fact]
    public void NegativeScoresDisabled_UsesZeroFloor()
    {
        var node =
            Guid.NewGuid();

        var result =
            FrameworkScoringEngine.Calculate(
                1m,
                false,
                null,
                null,
                new[]
                {
                    Rule(node, -5m)
                },
                new[]
                {
                    Determination(
                        node,
                        FrameworkDeterminations.NotMet)
                });

        Assert.Equal(
            0m,
            result.Score);
    }

    [Fact]
    public void ExplicitMinimum_IsApplied()
    {
        var node =
            Guid.NewGuid();

        var result =
            FrameworkScoringEngine.Calculate(
                10m,
                true,
                -2m,
                10m,
                new[]
                {
                    Rule(node, -20m)
                },
                new[]
                {
                    Determination(
                        node,
                        FrameworkDeterminations.NotMet)
                });

        Assert.Equal(
            -2m,
            result.Score);
    }

    private static FrameworkScoreRule Rule(
        Guid nodeId,
        decimal notMetDelta) =>
        new(
            nodeId,
            0m,
            notMetDelta,
            0m,
            0m,
            true);

    private static FrameworkDeterminationValue
        Determination(
            Guid nodeId,
            string value) =>
        new(
            nodeId,
            value);
}