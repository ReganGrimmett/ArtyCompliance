namespace Arty.Application.Readiness;

public static class ReadinessStatusKeys
{
    public const string NotCalculated =
        "NotCalculated";

    public const string Critical =
        "Critical";

    public const string AtRisk =
        "AtRisk";

    public const string Progressing =
        "Progressing";

    public const string Ready =
        "Ready";
}

public static class ReadinessPolicyProfiles
{
    public const string DefaultV1 =
        "ARTY-READINESS-V1";
}

public sealed record AssessmentReadinessInput(
    int TotalAssessmentNodes,
    int DeterminedAssessmentNodes,
    int MetAssessmentNodes,
    int NotMetAssessmentNodes,
    int NaAssessmentNodes,
    int OpenFindings,
    int UnderReviewFindings,
    int ResolvedFindings,
    int ClosedFindings,
    int ActivePoamItems,
    int OverduePoamItems);

public sealed record AssessmentReadinessResult(
    decimal CompletionPercent,
    decimal DeterminationHealthPercent,
    decimal FindingHealthPercent,
    decimal PoamHealthPercent,
    decimal OverallPercent,
    string StatusKey);

public static class AssessmentReadinessCalculator
{
    public static AssessmentReadinessResult Calculate(
        AssessmentReadinessInput input)
    {
        Validate(input);

        var completion =
            Percent(
                input.DeterminedAssessmentNodes,
                input.TotalAssessmentNodes);

        var determinationDenominator =
            input.MetAssessmentNodes +
            input.NotMetAssessmentNodes;

        var determinationHealth =
            determinationDenominator == 0
                ? 100m
                : Percent(
                    input.MetAssessmentNodes,
                    determinationDenominator);

        var activeFindingCount =
            input.OpenFindings +
            input.UnderReviewFindings;

        var totalFindingCount =
            activeFindingCount +
            input.ResolvedFindings +
            input.ClosedFindings;

        var findingHealth =
            totalFindingCount == 0
                ? 100m
                : Percent(
                    input.ResolvedFindings +
                    input.ClosedFindings,
                    totalFindingCount);

        var poamHealth =
            input.ActivePoamItems == 0
                ? 100m
                : Clamp(
                    100m -
                    Percent(
                        input.OverduePoamItems,
                        input.ActivePoamItems));

        /*
         * Readiness is an Arty operational indicator,
         * not an official CMMC score.
         *
         * Completion is intentionally weighted most
         * heavily because undetermined objectives make
         * an assessment operationally incomplete.
         */
        var overall =
            Round(
                completion * 0.40m +
                determinationHealth * 0.30m +
                findingHealth * 0.20m +
                poamHealth * 0.10m);

        return new(
            Round(completion),
            Round(determinationHealth),
            Round(findingHealth),
            Round(poamHealth),
            overall,
            GetStatus(overall));
    }

    private static string GetStatus(
        decimal value) =>
        value switch
        {
            >= 90m =>
                ReadinessStatusKeys.Ready,

            >= 75m =>
                ReadinessStatusKeys.Progressing,

            >= 50m =>
                ReadinessStatusKeys.AtRisk,

            _ =>
                ReadinessStatusKeys.Critical
        };

    private static decimal Percent(
        int numerator,
        int denominator)
    {
        if (denominator <= 0)
        {
            return 0m;
        }

        return Clamp(
            (decimal)numerator /
            denominator *
            100m);
    }

    private static decimal Clamp(
        decimal value) =>
        Math.Max(
            0m,
            Math.Min(
                100m,
                value));

    private static decimal Round(
        decimal value) =>
        Math.Round(
            Clamp(value),
            2,
            MidpointRounding.AwayFromZero);

    private static void Validate(
        AssessmentReadinessInput input)
    {
        var values =
            new[]
            {
                input.TotalAssessmentNodes,
                input.DeterminedAssessmentNodes,
                input.MetAssessmentNodes,
                input.NotMetAssessmentNodes,
                input.NaAssessmentNodes,
                input.OpenFindings,
                input.UnderReviewFindings,
                input.ResolvedFindings,
                input.ClosedFindings,
                input.ActivePoamItems,
                input.OverduePoamItems
            };

        if (values.Any(x => x < 0))
        {
            throw new ArgumentOutOfRangeException(
                nameof(input),
                "Readiness counters cannot be negative.");
        }

        if (input.DeterminedAssessmentNodes >
            input.TotalAssessmentNodes)
        {
            throw new ArgumentException(
                "Determined assessment nodes cannot exceed total assessment nodes.",
                nameof(input));
        }

        if (input.MetAssessmentNodes +
                input.NotMetAssessmentNodes +
                input.NaAssessmentNodes >
            input.DeterminedAssessmentNodes)
        {
            throw new ArgumentException(
                "Determination counters cannot exceed determined assessment nodes.",
                nameof(input));
        }

        if (input.OverduePoamItems >
            input.ActivePoamItems)
        {
            throw new ArgumentException(
                "Overdue POA&M items cannot exceed active POA&M items.",
                nameof(input));
        }
    }
}