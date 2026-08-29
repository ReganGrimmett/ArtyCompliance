using Arty.Domain.Security;

namespace Arty.Application.AssessmentExecution;

public static class
    AssessmentObjectiveTrendingDeterminations
{
    public const string NeedsEvidence =
        "NeedsEvidence";

    public const string TrendingMet =
        "TrendingMet";

    public const string TrendingNotMet =
        "TrendingNotMet";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                NeedsEvidence,
                TrendingMet,
                TrendingNotMet
            },
            StringComparer.Ordinal);
}

public static class
    AssessmentObjectiveWorkspaceActions
{
    public const string WorkspaceUpdated =
        "ObjectiveWorkspaceUpdated";

    public const string AssessorNotesUpdated =
        "ObjectiveAssessorNotesUpdated";
}

public static class
    AssessmentObjectiveWorkspaceRules
{
    public const int MaximumAssessmentMethodCount =
        12;

    public const int MaximumAssessmentMethodLength =
        100;

    public static bool
        TryNormalizeAssessmentMethods(
            IEnumerable<string>? methods,
            out IReadOnlyList<string> normalized,
            out string? error)
    {
        var result =
            new List<string>();

        var seen =
            new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);

        foreach (
            var value in
            methods ??
            Array.Empty<string>())
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            var candidate =
                value.Trim();

            if (
                candidate.Length >
                MaximumAssessmentMethodLength)
            {
                normalized =
                    Array.Empty<string>();

                error =
                    $"Assessment methods cannot exceed {MaximumAssessmentMethodLength} characters.";

                return false;
            }

            if (!seen.Add(candidate))
            {
                continue;
            }

            result.Add(candidate);

            if (
                result.Count >
                MaximumAssessmentMethodCount)
            {
                normalized =
                    Array.Empty<string>();

                error =
                    $"No more than {MaximumAssessmentMethodCount} assessment methods may be selected for one Objective.";

                return false;
            }
        }

        normalized =
            result.ToArray();

        error = null;

        return true;
    }

    public static string?
        NormalizeTrendingDetermination(
            string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized =
            value.Trim();

        foreach (
            var allowed in
            AssessmentObjectiveTrendingDeterminations
                .All)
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

    public static bool
        CanAccessProviderInternalNotes(
            AccessPath accessPath,
            Guid? actorOrganizationId,
            Guid targetOrganizationId) =>
        accessPath ==
            AccessPath.ProviderDelegated &&
        actorOrganizationId.HasValue &&
        actorOrganizationId.Value !=
            Guid.Empty &&
        actorOrganizationId.Value !=
            targetOrganizationId;
}