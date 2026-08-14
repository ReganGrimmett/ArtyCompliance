namespace Arty.Application.Artifacts;

public static class ArtifactLifecycleStates
{
    public const string Pending =
        "Pending";

    public const string InReview =
        "In Review";

    public const string ChangesRequested =
        "Changes Requested";

    public const string Approved =
        "Approved";

    public const string Rejected =
        "Rejected";

    public const string Finalized =
        "Finalized";

    public const string Archived =
        "Archived";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Pending,
                InReview,
                ChangesRequested,
                Approved,
                Rejected,
                Finalized,
                Archived
            },
            StringComparer.Ordinal);
}

public static class ArtifactVersionLifecycleStates
{
    public const string Draft =
        "Draft";

    public const string Finalized =
        "Finalized";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Draft,
                Finalized
            },
            StringComparer.Ordinal);
}

public static class ArtifactFreshnessStates
{
    public const string Unknown =
        "Unknown";

    public const string Fresh =
        "Fresh";

    public const string Stale =
        "Stale";

    public const string Expired =
        "Expired";
}

public static class ArtifactBindingTypes
{
    public const string AssessmentEvidence =
        "AssessmentEvidence";

    public const string RequirementSatisfaction =
        "RequirementSatisfaction";
}

public sealed record ArtifactFreshnessWindow(
    DateTime? EvidenceObservedAtUtc,
    DateTime? FreshUntilUtc,
    DateTime? ExpiresAtUtc);

public sealed record ArtifactFreshnessValidationError(
    string Code,
    string Message);

public static class ArtifactFreshnessEvaluator
{
    public static IReadOnlyList<
        ArtifactFreshnessValidationError>
        Validate(
            ArtifactFreshnessWindow window)
    {
        ArgumentNullException.ThrowIfNull(
            window);

        var errors =
            new List<
                ArtifactFreshnessValidationError>();

        if (
            window.EvidenceObservedAtUtc.HasValue &&
            window.FreshUntilUtc.HasValue &&
            window.FreshUntilUtc.Value <
                window.EvidenceObservedAtUtc.Value)
        {
            errors.Add(
                new ArtifactFreshnessValidationError(
                    "artifact.freshness.fresh_until_before_observed",
                    "Fresh-until time cannot precede the evidence observation time."));
        }

        if (
            window.EvidenceObservedAtUtc.HasValue &&
            window.ExpiresAtUtc.HasValue &&
            window.ExpiresAtUtc.Value <
                window.EvidenceObservedAtUtc.Value)
        {
            errors.Add(
                new ArtifactFreshnessValidationError(
                    "artifact.freshness.expiration_before_observed",
                    "Expiration time cannot precede the evidence observation time."));
        }

        if (
            window.FreshUntilUtc.HasValue &&
            window.ExpiresAtUtc.HasValue &&
            window.ExpiresAtUtc.Value <
                window.FreshUntilUtc.Value)
        {
            errors.Add(
                new ArtifactFreshnessValidationError(
                    "artifact.freshness.expiration_before_fresh_until",
                    "Expiration time cannot precede the fresh-until time."));
        }

        return errors;
    }

    public static string Evaluate(
        ArtifactFreshnessWindow window,
        DateTime asOfUtc)
    {
        ArgumentNullException.ThrowIfNull(
            window);

        var errors =
            Validate(
                window);

        if (errors.Count > 0)
        {
            throw new ArgumentException(
                "Artifact freshness window is invalid.",
                nameof(window));
        }

        if (
            window.ExpiresAtUtc.HasValue &&
            asOfUtc >=
                window.ExpiresAtUtc.Value)
        {
            return ArtifactFreshnessStates.Expired;
        }

        if (
            window.FreshUntilUtc.HasValue &&
            asOfUtc >=
                window.FreshUntilUtc.Value)
        {
            return ArtifactFreshnessStates.Stale;
        }

        if (
            window.EvidenceObservedAtUtc.HasValue ||
            window.FreshUntilUtc.HasValue ||
            window.ExpiresAtUtc.HasValue)
        {
            return ArtifactFreshnessStates.Fresh;
        }

        return ArtifactFreshnessStates.Unknown;
    }
}

public static class ArtifactLifecycleStateMachine
{
    public static bool CanTransition(
        string currentState,
        string targetState)
    {
        if (
            !ArtifactLifecycleStates.All.Contains(
                currentState) ||
            !ArtifactLifecycleStates.All.Contains(
                targetState))
        {
            return false;
        }

        if (string.Equals(
                currentState,
                targetState,
                StringComparison.Ordinal))
        {
            return true;
        }

        return currentState switch
        {
            ArtifactLifecycleStates.Pending =>
                targetState ==
                    ArtifactLifecycleStates.InReview,

            ArtifactLifecycleStates.InReview =>
                targetState ==
                    ArtifactLifecycleStates.ChangesRequested ||
                targetState ==
                    ArtifactLifecycleStates.Approved ||
                targetState ==
                    ArtifactLifecycleStates.Rejected,

            ArtifactLifecycleStates.ChangesRequested =>
                targetState ==
                    ArtifactLifecycleStates.Pending ||
                targetState ==
                    ArtifactLifecycleStates.InReview,

            ArtifactLifecycleStates.Rejected =>
                targetState ==
                    ArtifactLifecycleStates.Pending ||
                targetState ==
                    ArtifactLifecycleStates.InReview,

            ArtifactLifecycleStates.Approved =>
                targetState ==
                    ArtifactLifecycleStates.Finalized,

            ArtifactLifecycleStates.Finalized =>
                false,

            ArtifactLifecycleStates.Archived =>
                false,

            _ =>
                false
        };
    }
}