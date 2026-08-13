namespace Arty.Application.Frameworks;

public sealed record FrameworkScoreRule(
    Guid NodeId,
    decimal MetDelta,
    decimal NotMetDelta,
    decimal NeedsEvidenceDelta,
    decimal NotApplicableDelta,
    bool IsRequiredForCompletion);

public sealed record FrameworkDeterminationValue(
    Guid NodeId,
    string Determination);

public sealed record FrameworkScoreResult(
    decimal Score,
    decimal MaximumScore,
    bool IsComplete,
    int RequiredCount,
    int ResolvedRequiredCount,
    IReadOnlyDictionary<Guid, decimal> Contributions);

public static class FrameworkScoringEngine
{
    public static FrameworkScoreResult Calculate(
        decimal initialScore,
        bool allowNegativeScores,
        decimal? minimumScore,
        decimal? maximumScore,
        IEnumerable<FrameworkScoreRule> rules,
        IEnumerable<FrameworkDeterminationValue>
            determinations)
    {
        var determinationMap =
            determinations
                .GroupBy(x => x.NodeId)
                .ToDictionary(
                    x => x.Key,
                    x => x.Last().Determination);

        var contributions =
            new Dictionary<Guid, decimal>();

        var score =
            initialScore;

        var requiredCount =
            0;

        var resolvedRequiredCount =
            0;

        foreach (var rule in rules)
        {
            var determination =
                determinationMap.TryGetValue(
                    rule.NodeId,
                    out var value)
                    ? value
                    : FrameworkDeterminations.NeedsEvidence;

            var delta =
                determination switch
                {
                    FrameworkDeterminations.Met =>
                        rule.MetDelta,

                    FrameworkDeterminations.NotMet =>
                        rule.NotMetDelta,

                    FrameworkDeterminations.NotApplicable =>
                        rule.NotApplicableDelta,

                    _ =>
                        rule.NeedsEvidenceDelta
                };

            contributions[rule.NodeId] =
                delta;

            score +=
                delta;

            if (rule.IsRequiredForCompletion)
            {
                requiredCount++;

                if (!string.Equals(
                        determination,
                        FrameworkDeterminations.NeedsEvidence,
                        StringComparison.Ordinal))
                {
                    resolvedRequiredCount++;
                }
            }
        }

        if (minimumScore.HasValue)
        {
            score =
                Math.Max(
                    minimumScore.Value,
                    score);
        }
        else if (!allowNegativeScores)
        {
            score =
                Math.Max(
                    0m,
                    score);
        }

        if (maximumScore.HasValue)
        {
            score =
                Math.Min(
                    maximumScore.Value,
                    score);
        }

        var effectiveMaximumScore =
            maximumScore ??
            initialScore;

        return new FrameworkScoreResult(
            score,
            effectiveMaximumScore,
            requiredCount ==
                resolvedRequiredCount,
            requiredCount,
            resolvedRequiredCount,
            contributions);
    }
}