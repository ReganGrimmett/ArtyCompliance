using Arty.Application.Frameworks;

namespace Arty.Application.AssessmentExecution;

public static class AssessmentExecutionActions
{
    public const string NarrativeUpdated =
        "NarrativeUpdated";

    public const string DeterminationUpdated =
        "DeterminationUpdated";

    public const string RollupUpdated =
        "RollupUpdated";
}

public sealed record AssessmentExecutionPersistence(
    string? Determination,
    string WorkflowState);

public static class AssessmentExecutionRules
{
    public static string ResolveWorkflowState(
        string? determination,
        string? implementationStatement)
    {
        if (FrameworkRules
                .IsKnownSubstantiveDetermination(
                    determination))
        {
            return FrameworkWorkflowStates
                .Determined;
        }

        return string.IsNullOrWhiteSpace(
                implementationStatement)
            ? FrameworkWorkflowStates
                .NeedsEvidence
            : FrameworkWorkflowStates
                .ReadyForDetermination;
    }

    public static AssessmentExecutionPersistence
        ToPersistence(
            string evaluationState,
            string? implementationStatement)
    {
        if (!FrameworkRules.IsKnownDetermination(
                evaluationState))
        {
            throw new ArgumentOutOfRangeException(
                nameof(evaluationState),
                evaluationState,
                "Unknown assessment evaluation state.");
        }

        if (string.Equals(
                evaluationState,
                FrameworkDeterminations
                    .NeedsEvidence,
                StringComparison.Ordinal))
        {
            return new(
                null,
                ResolveWorkflowState(
                    null,
                    implementationStatement));
        }

        var persistence =
            FrameworkRules.ToPersistence(
                evaluationState);

        return new(
            persistence.Determination,
            persistence.WorkflowState);
    }
}