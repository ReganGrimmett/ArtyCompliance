using Arty.Application.Assessments;

namespace Arty.Application.AssessmentExecution;

public static class AssessmentObjectiveOperationalLifecycleRules
{
    private static readonly IReadOnlySet<string>
        PreparationStatuses =
            new HashSet<string>(
                new[]
                {
                    "Draft",
                    "Scheduled",
                    "In Progress",
                    "Delayed",
                    "At Risk"
                },
                StringComparer.OrdinalIgnoreCase);

    private static readonly IReadOnlySet<string>
        PreparationWorkflowStates =
            new HashSet<string>(
                new[]
                {
                    "Draft",
                    "InProgress",
                    "Rejected"
                },
                StringComparer.OrdinalIgnoreCase);

    private static readonly IReadOnlySet<string>
        FormalStatuses =
            new HashSet<string>(
                new[]
                {
                    "In Progress",
                    "Delayed",
                    "At Risk"
                },
                StringComparer.OrdinalIgnoreCase);

    private static readonly IReadOnlySet<string>
        FormalWorkflowStates =
            new HashSet<string>(
                new[]
                {
                    "InProgress",
                    "UnderReview",
                    "Rejected"
                },
                StringComparer.OrdinalIgnoreCase);

    public static bool CanEditPreparation(
        bool isFinalized,
        string? assessmentStatus,
        string? assessmentWorkflowState) =>
        !isFinalized &&
        !string.IsNullOrWhiteSpace(
            assessmentStatus) &&
        !string.IsNullOrWhiteSpace(
            assessmentWorkflowState) &&
        PreparationStatuses.Contains(
            assessmentStatus) &&
        PreparationWorkflowStates.Contains(
            assessmentWorkflowState);

    public static bool IsFormalC3PaoAssessmentType(
        string? assessmentType) =>
        string.Equals(
            assessmentType,
            AssessmentTypes.Official,
            StringComparison.Ordinal);

    public static bool CanPerformFormalC3PaoEvaluation(
        bool isFinalized,
        string? assessmentStatus,
        string? assessmentWorkflowState,
        string? assessmentType,
        bool hasC3Pao) =>
        !isFinalized &&
        hasC3Pao &&
        IsFormalC3PaoAssessmentType(
            assessmentType) &&
        !string.IsNullOrWhiteSpace(
            assessmentStatus) &&
        !string.IsNullOrWhiteSpace(
            assessmentWorkflowState) &&
        FormalStatuses.Contains(
            assessmentStatus) &&
        FormalWorkflowStates.Contains(
            assessmentWorkflowState);
}