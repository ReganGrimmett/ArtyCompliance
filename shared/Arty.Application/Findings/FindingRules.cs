namespace Arty.Application.Findings;

public static class FindingLifecycleStates
{
    public const string Open = "Open";

    public const string UnderReview = "UnderReview";

    public const string Resolved = "Resolved";

    public const string Closed = "Closed";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Open,
                UnderReview,
                Resolved,
                Closed
            },
            StringComparer.Ordinal);

    public static bool IsDefined(
        string? state) =>
        !string.IsNullOrWhiteSpace(state) &&
        All.Contains(state);
}

public static class FindingTypeKeys
{
    /*
     * Gap is the platform default. Additional
     * finding types remain configurable instead
     * of being encoded into the persistence model.
     */
    public const string Gap = "Gap";
}

public static class FindingLinkTypes
{
    public const string AssessmentNode =
        "AssessmentNode";

    public const string Artifact =
        "Artifact";

    public const string ArtifactVersion =
        "ArtifactVersion";

    public const string ManagedDocument =
        "ManagedDocument";

    public const string ManagedDocumentVersion =
        "ManagedDocumentVersion";

    public const string Technology =
        "Technology";

    public const string ExternalReference =
        "ExternalReference";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                AssessmentNode,
                Artifact,
                ArtifactVersion,
                ManagedDocument,
                ManagedDocumentVersion,
                Technology,
                ExternalReference
            },
            StringComparer.Ordinal);

    public static bool IsDefined(
        string? linkType) =>
        !string.IsNullOrWhiteSpace(linkType) &&
        All.Contains(linkType);
}

public static class FindingRelationshipTypes
{
    public const string Supports = "Supports";

    public const string Evidences = "Evidences";

    public const string Affects = "Affects";

    public const string RelatesTo = "RelatesTo";
}

public static class FindingRules
{
    public static bool CanTransition(
        string fromState,
        string toState)
    {
        if (!FindingLifecycleStates.IsDefined(
                fromState) ||
            !FindingLifecycleStates.IsDefined(
                toState) ||
            string.Equals(
                fromState,
                toState,
                StringComparison.Ordinal))
        {
            return false;
        }

        return fromState switch
        {
            FindingLifecycleStates.Open =>
                toState is
                    FindingLifecycleStates.UnderReview or
                    FindingLifecycleStates.Resolved,

            FindingLifecycleStates.UnderReview =>
                toState is
                    FindingLifecycleStates.Open or
                    FindingLifecycleStates.Resolved,

            FindingLifecycleStates.Resolved =>
                toState is
                    FindingLifecycleStates.Open or
                    FindingLifecycleStates.Closed,

            FindingLifecycleStates.Closed =>
                toState ==
                    FindingLifecycleStates.Open,

            _ => false
        };
    }

    public static bool IsContentMutable(
        string lifecycleState) =>
        !string.Equals(
            lifecycleState,
            FindingLifecycleStates.Closed,
            StringComparison.Ordinal);
}