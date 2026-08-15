namespace Arty.Application.WorkManagement;

public static class WorkItemStatuses
{
    public const string Backlog =
        "Backlog";

    public const string Ready =
        "Ready";

    public const string InProgress =
        "InProgress";

    public const string Blocked =
        "Blocked";

    public const string Complete =
        "Complete";

    public const string Cancelled =
        "Cancelled";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Backlog,
                Ready,
                InProgress,
                Blocked,
                Complete,
                Cancelled
            },
            StringComparer.Ordinal);
}

public static class WorkItemPriorities
{
    public const string Low =
        "Low";

    public const string Normal =
        "Normal";

    public const string High =
        "High";

    public const string Critical =
        "Critical";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Low,
                Normal,
                High,
                Critical
            },
            StringComparer.Ordinal);
}

public static class WorkItemLinkTypes
{
    public const string Assessment =
        "Assessment";

    public const string AssessmentNode =
        "AssessmentNode";

    public const string Finding =
        "Finding";

    public const string PoamPlan =
        "PoamPlan";

    public const string PoamItem =
        "PoamItem";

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

    public const string CalendarItem =
        "CalendarItem";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Assessment,
                AssessmentNode,
                Finding,
                PoamPlan,
                PoamItem,
                Artifact,
                ArtifactVersion,
                ManagedDocument,
                ManagedDocumentVersion,
                Technology,
                CalendarItem
            },
            StringComparer.Ordinal);
}

public static class WorkAssignmentKinds
{
    public const string Owner =
        "Owner";

    public const string Contributor =
        "Contributor";

    public const string Reviewer =
        "Reviewer";

    public const string Approver =
        "Approver";

    public const string Observer =
        "Observer";
}

public static class WorkItemLifecycleRules
{
    public static bool CanTransition(
        string fromState,
        string toState)
    {
        if (string.Equals(
                fromState,
                toState,
                StringComparison.Ordinal))
        {
            return false;
        }

        return fromState switch
        {
            WorkItemStatuses.Backlog =>
                toState is
                    WorkItemStatuses.Ready or
                    WorkItemStatuses.Cancelled,

            WorkItemStatuses.Ready =>
                toState is
                    WorkItemStatuses.Backlog or
                    WorkItemStatuses.InProgress or
                    WorkItemStatuses.Cancelled,

            WorkItemStatuses.InProgress =>
                toState is
                    WorkItemStatuses.Blocked or
                    WorkItemStatuses.Ready or
                    WorkItemStatuses.Complete or
                    WorkItemStatuses.Cancelled,

            WorkItemStatuses.Blocked =>
                toState is
                    WorkItemStatuses.InProgress or
                    WorkItemStatuses.Cancelled,

            WorkItemStatuses.Complete =>
                toState ==
                    WorkItemStatuses.InProgress,

            WorkItemStatuses.Cancelled =>
                toState ==
                    WorkItemStatuses.Backlog,

            _ => false
        };
    }
}