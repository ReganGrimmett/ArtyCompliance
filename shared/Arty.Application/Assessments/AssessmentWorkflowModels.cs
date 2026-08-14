namespace Arty.Application.Assessments;

public static class AssessmentWorkflowStates
{
    public const string Draft =
        "Draft";

    public const string InProgress =
        "InProgress";

    public const string UnderReview =
        "UnderReview";

    public const string Approved =
        "Approved";

    public const string Rejected =
        "Rejected";

    public const string Archived =
        "Archived";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Draft,
                InProgress,
                UnderReview,
                Approved,
                Rejected,
                Archived
            },
            StringComparer.Ordinal);
}

public static class AssessmentWorkflowTransitionTypes
{
    public const string Transition =
        "Transition";

    public const string Approve =
        "Approve";

    public const string Reject =
        "Reject";

    public const string Reopen =
        "Reopen";

    public const string Archive =
        "Archive";

    public const string Restore =
        "Restore";

    public const string LegacyFinalize =
        "LegacyFinalize";

    public const string LegacyReopen =
        "LegacyReopen";
}

public static class AssessmentWorkflowStateMachine
{
    private static readonly IReadOnlyDictionary<
        string,
        IReadOnlySet<string>>
        Allowed =
            new Dictionary<
                string,
                IReadOnlySet<string>>(
                StringComparer.Ordinal)
            {
                [AssessmentWorkflowStates.Draft] =
                    Set(
                        AssessmentWorkflowStates.InProgress),

                [AssessmentWorkflowStates.InProgress] =
                    Set(
                        AssessmentWorkflowStates.UnderReview),

                [AssessmentWorkflowStates.UnderReview] =
                    Set(
                        AssessmentWorkflowStates.InProgress,
                        AssessmentWorkflowStates.Approved,
                        AssessmentWorkflowStates.Rejected),

                [AssessmentWorkflowStates.Rejected] =
                    Set(
                        AssessmentWorkflowStates.InProgress,
                        AssessmentWorkflowStates.UnderReview),

                [AssessmentWorkflowStates.Approved] =
                    Set(),

                [AssessmentWorkflowStates.Archived] =
                    Set()
            };

    public static bool IsKnown(
        string? state)
    {
        return
            !string.IsNullOrWhiteSpace(state) &&
            AssessmentWorkflowStates.All.Contains(state);
    }

    public static bool CanTransition(
        string currentState,
        string targetState)
    {
        if (
            !IsKnown(currentState) ||
            !IsKnown(targetState))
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

        return
            Allowed.TryGetValue(
                currentState,
                out var targets) &&
            targets.Contains(targetState);
    }

    public static IReadOnlyList<string>
        GetAllowedTransitions(
            string currentState)
    {
        if (!IsKnown(currentState))
        {
            return Array.Empty<string>();
        }

        return Allowed[currentState]
            .OrderBy(
                x => x,
                StringComparer.Ordinal)
            .ToArray();
    }

    private static IReadOnlySet<string> Set(
        params string[] states)
    {
        return new HashSet<string>(
            states,
            StringComparer.Ordinal);
    }
}