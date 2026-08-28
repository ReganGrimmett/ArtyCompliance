namespace Arty.Application.Assessments;

public sealed record AssessmentWorkspacePrimaryActionAvailabilitySnapshot(
    bool CanStartAssessment,
    bool CanSendToQa,
    bool CanCloseAssessment);

public static class AssessmentWorkspacePrimaryActionAvailability
{
    public static AssessmentWorkspacePrimaryActionAvailabilitySnapshot
        Resolve(
            string? assessmentStatus,
            string? workflowState,
            bool isFinalized,
            bool scoringComplete,
            IReadOnlyCollection<string>? availableTransitions)
    {
        if (isFinalized)
        {
            return new(
                false,
                false,
                false);
        }

        var canStartAssessment =
            string.Equals(
                assessmentStatus,
                AssessmentStatuses.Scheduled,
                StringComparison.OrdinalIgnoreCase) &&
            string.Equals(
                workflowState,
                AssessmentWorkflowStates.Approved,
                StringComparison.Ordinal);

        var canSendToQa =
            ContainsTransition(
                availableTransitions,
                AssessmentWorkflowStates.UnderReview);

        var canCloseAssessment =
            string.Equals(
                assessmentStatus,
                AssessmentStatuses.InProgress,
                StringComparison.OrdinalIgnoreCase) &&
            string.Equals(
                workflowState,
                AssessmentWorkflowStates.Approved,
                StringComparison.Ordinal) &&
            scoringComplete;

        return new(
            canStartAssessment,
            canSendToQa,
            canCloseAssessment);
    }

    private static bool ContainsTransition(
        IReadOnlyCollection<string>? transitions,
        string expected)
    {
        if (transitions is null)
        {
            return false;
        }

        foreach (var transition in transitions)
        {
            if (string.Equals(
                    transition,
                    expected,
                    StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
}
