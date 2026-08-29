namespace Arty.Application.AssessmentExecution;

public static class
    AssessmentObjectiveOperationalStatusValues
{
    public const string Complete =
        "Complete";

    public const string NeedsDocumentation =
        "NeedsDocumentation";

    public const string NeedsTechnicalUpdate =
        "NeedsTechnicalUpdate";

    public const string NeedsArtifact =
        "NeedsArtifact";

    public const string NeedMoreInformation =
        "NeedMoreInformation";

    public static IReadOnlyList<string>
        Ordered { get; } =
        new[]
        {
            Complete,
            NeedsDocumentation,
            NeedsTechnicalUpdate,
            NeedsArtifact,
            NeedMoreInformation
        };

    public static IReadOnlySet<string>
        All { get; } =
        new HashSet<string>(
            Ordered,
            StringComparer.Ordinal);
}

public static class
    AssessmentObjectiveOperationalTrendingValues
{
    public const string Met =
        "Met";

    public const string NotMet =
        "NotMet";

    public const string NotApplicable =
        "NotApplicable";

    public static IReadOnlyList<string>
        Ordered { get; } =
        new[]
        {
            Met,
            NotMet,
            NotApplicable
        };

    public static IReadOnlySet<string>
        All { get; } =
        new HashSet<string>(
            Ordered,
            StringComparer.Ordinal);
}

public static class
    AssessmentObjectiveOperationalEventTypes
{
    public const string Created =
        "ObjectiveOperationalStateCreated";

    public const string PreparationUpdated =
        "ObjectivePreparationUpdated";

    public const string TrendingUpdated =
        "ObjectiveTrendingUpdated";

    public const string ImplementationStatementUpdated =
        "ObjectiveImplementationStatementUpdated";

    public const string SummaryNotesUpdated =
        "ObjectiveSummaryNotesUpdated";

    public const string C3PaoEvidenceStatusUpdated =
        "ObjectiveC3PaoEvidenceStatusUpdated";

    public const string FinalDeterminationUpdated =
        "ObjectiveFinalDeterminationUpdated";

    public const string C3PaoAssessmentNotesUpdated =
        "ObjectiveC3PaoAssessmentNotesUpdated";
}

public static class
    AssessmentObjectiveOperationalRules
{
    public static IReadOnlyList<string>
        NormalizeStatusSelection(
            IEnumerable<string>? values)
    {
        if (values is null)
        {
            return Array.Empty<string>();
        }

        var normalized =
            new HashSet<string>(
                StringComparer.Ordinal);

        foreach (var raw in values)
        {
            if (
                string.IsNullOrWhiteSpace(
                    raw))
            {
                continue;
            }

            var canonical =
                ResolveStatus(
                    raw);

            normalized.Add(
                canonical);
        }

        if (
            normalized.Contains(
                AssessmentObjectiveOperationalStatusValues
                    .Complete) &&
            normalized.Count >
                1)
        {
            throw new ArgumentException(
                "Complete cannot be combined with outstanding Objective status values.",
                nameof(values));
        }

        return
            AssessmentObjectiveOperationalStatusValues
                .Ordered
                .Where(
                    normalized.Contains)
                .ToArray();
    }

    public static string?
        NormalizeTrendingDetermination(
            string? value)
    {
        if (
            string.IsNullOrWhiteSpace(
                value))
        {
            return null;
        }

        var normalized =
            value.Trim();

        foreach (
            var allowed
            in AssessmentObjectiveOperationalTrendingValues
                .Ordered)
        {
            if (
                string.Equals(
                    allowed,
                    normalized,
                    StringComparison.OrdinalIgnoreCase))
            {
                return allowed;
            }
        }

        throw new ArgumentOutOfRangeException(
            nameof(value),
            value,
            "Unknown Objective trending determination.");
    }

    public static bool StatusSelectionsEqual(
        IEnumerable<string>? left,
        IEnumerable<string>? right)
    {
        var normalizedLeft =
            NormalizeStatusSelection(
                left);

        var normalizedRight =
            NormalizeStatusSelection(
                right);

        return normalizedLeft.SequenceEqual(
            normalizedRight,
            StringComparer.Ordinal);
    }

    private static string ResolveStatus(
        string value)
    {
        var normalized =
            value.Trim();

        foreach (
            var allowed
            in AssessmentObjectiveOperationalStatusValues
                .Ordered)
        {
            if (
                string.Equals(
                    allowed,
                    normalized,
                    StringComparison.OrdinalIgnoreCase))
            {
                return allowed;
            }
        }

        throw new ArgumentOutOfRangeException(
            nameof(value),
            value,
            "Unknown Objective preparation/evidence status.");
    }
}