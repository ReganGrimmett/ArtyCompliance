namespace Arty.Application.Assurance;

public static class AssuranceReviewStates
{
    public const string Open =
        "Open";

    public const string InReview =
        "InReview";

    public const string ChangesRequested =
        "ChangesRequested";

    public const string Completed =
        "Completed";

    public const string Cancelled =
        "Cancelled";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Open,
                InReview,
                ChangesRequested,
                Completed,
                Cancelled
            },
            StringComparer.Ordinal);

    public static IReadOnlySet<string> Terminal { get; } =
        new HashSet<string>(
            new[]
            {
                Completed,
                Cancelled
            },
            StringComparer.Ordinal);
}

public static class AssuranceObservationStates
{
    public const string Open =
        "Open";

    public const string Acknowledged =
        "Acknowledged";

    public const string Resolved =
        "Resolved";

    public const string Withdrawn =
        "Withdrawn";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Open,
                Acknowledged,
                Resolved,
                Withdrawn
            },
            StringComparer.Ordinal);

    public static IReadOnlySet<string> Terminal { get; } =
        new HashSet<string>(
            new[]
            {
                Resolved,
                Withdrawn
            },
            StringComparer.Ordinal);
}

public static class AssuranceTargetTypes
{
    public const string Assessment =
        "Assessment";

    public const string AssessmentNode =
        "AssessmentNode";

    public const string ArtifactVersion =
        "ArtifactVersion";

    public const string ManagedDocumentVersion =
        "ManagedDocumentVersion";

    public const string ManagedDocumentRevision =
        "ManagedDocumentRevision";

    public const string SspRevision =
        "SspRevision";

    public const string Finding =
        "Finding";

    public const string Poam =
        "Poam";

    public static IReadOnlySet<string> Allowed { get; } =
        new HashSet<string>(
            new[]
            {
                Assessment,
                AssessmentNode,
                ArtifactVersion,
                ManagedDocumentVersion,
                ManagedDocumentRevision,
                SspRevision,
                Finding,
                Poam
            },
            StringComparer.Ordinal);
}

public static class AssuranceRules
{
    public static bool CanTransitionReview(
        string fromState,
        string toState) =>
        (fromState, toState) switch
        {
            (
                AssuranceReviewStates.Open,
                AssuranceReviewStates.InReview
            ) => true,

            (
                AssuranceReviewStates.Open,
                AssuranceReviewStates.Cancelled
            ) => true,

            (
                AssuranceReviewStates.InReview,
                AssuranceReviewStates.ChangesRequested
            ) => true,

            (
                AssuranceReviewStates.InReview,
                AssuranceReviewStates.Completed
            ) => true,

            (
                AssuranceReviewStates.InReview,
                AssuranceReviewStates.Cancelled
            ) => true,

            (
                AssuranceReviewStates.ChangesRequested,
                AssuranceReviewStates.InReview
            ) => true,

            (
                AssuranceReviewStates.ChangesRequested,
                AssuranceReviewStates.Completed
            ) => true,

            (
                AssuranceReviewStates.ChangesRequested,
                AssuranceReviewStates.Cancelled
            ) => true,

            _ => false
        };

    public static bool CanTransitionObservation(
        string fromState,
        string toState) =>
        (fromState, toState) switch
        {
            (
                AssuranceObservationStates.Open,
                AssuranceObservationStates.Acknowledged
            ) => true,

            (
                AssuranceObservationStates.Open,
                AssuranceObservationStates.Resolved
            ) => true,

            (
                AssuranceObservationStates.Open,
                AssuranceObservationStates.Withdrawn
            ) => true,

            (
                AssuranceObservationStates.Acknowledged,
                AssuranceObservationStates.Resolved
            ) => true,

            (
                AssuranceObservationStates.Acknowledged,
                AssuranceObservationStates.Withdrawn
            ) => true,

            _ => false
        };

    public static bool IsBlockingObservation(
        string state) =>
        string.Equals(
            state,
            AssuranceObservationStates.Open,
            StringComparison.Ordinal) ||
        string.Equals(
            state,
            AssuranceObservationStates.Acknowledged,
            StringComparison.Ordinal);
}