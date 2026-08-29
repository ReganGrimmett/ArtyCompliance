using Arty.Application.Frameworks;

namespace Arty.Application.AssessmentExecution;

public static class
    AssessmentObjectiveFinalDeterminationValues
{
    public const string NotSet =
        "NotSet";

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
            NotSet,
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
    AssessmentObjectiveFinalDeterminationRules
{
    public static string Normalize(
        string? value)
    {
        if (
            string.IsNullOrWhiteSpace(
                value))
        {
            return
                AssessmentObjectiveFinalDeterminationValues
                    .NotSet;
        }

        var normalized =
            value.Trim();

        foreach (
            var allowed
            in AssessmentObjectiveFinalDeterminationValues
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
            "Unknown Objective final determination.");
    }

    public static string ToEvaluationState(
        string? finalDetermination)
    {
        var normalized =
            Normalize(
                finalDetermination);

        return normalized switch
        {
            AssessmentObjectiveFinalDeterminationValues
                .NotSet =>
                FrameworkDeterminations
                    .NeedsEvidence,

            AssessmentObjectiveFinalDeterminationValues
                .Met =>
                FrameworkDeterminations
                    .Met,

            AssessmentObjectiveFinalDeterminationValues
                .NotMet =>
                FrameworkDeterminations
                    .NotMet,

            AssessmentObjectiveFinalDeterminationValues
                .NotApplicable =>
                FrameworkDeterminations
                    .NotApplicable,

            _ =>
                throw new InvalidOperationException(
                    "Normalized final determination was not recognized.")
        };
    }

    public static string FromPersistence(
        string? determination)
    {
        if (
            string.IsNullOrWhiteSpace(
                determination) ||
            string.Equals(
                determination,
                FrameworkDeterminations
                    .NeedsEvidence,
                StringComparison.Ordinal))
        {
            return
                AssessmentObjectiveFinalDeterminationValues
                    .NotSet;
        }

        return determination switch
        {
            FrameworkDeterminations.Met =>
                AssessmentObjectiveFinalDeterminationValues
                    .Met,

            FrameworkDeterminations.NotMet =>
                AssessmentObjectiveFinalDeterminationValues
                    .NotMet,

            FrameworkDeterminations.NotApplicable =>
                AssessmentObjectiveFinalDeterminationValues
                    .NotApplicable,

            _ =>
                throw new InvalidOperationException(
                    $"Persisted Objective determination '{determination}' is not recognized.")
        };
    }
}