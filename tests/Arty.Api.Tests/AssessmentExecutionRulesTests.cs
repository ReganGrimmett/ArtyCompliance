using Arty.Application.AssessmentExecution;
using Arty.Application.Frameworks;

namespace Arty.Api.Tests;

public sealed class AssessmentExecutionRulesTests
{
    [Fact]
    public void NoDeterminationAndNoNarrative_NeedsEvidence()
    {
        var result =
            AssessmentExecutionRules
                .ResolveWorkflowState(
                    null,
                    null);

        Assert.Equal(
            FrameworkWorkflowStates.NeedsEvidence,
            result);
    }

    [Fact]
    public void NarrativeWithoutDetermination_IsReady()
    {
        var result =
            AssessmentExecutionRules
                .ResolveWorkflowState(
                    null,
                    "Implemented through centralized identity controls.");

        Assert.Equal(
            FrameworkWorkflowStates
                .ReadyForDetermination,
            result);
    }

    [Fact]
    public void SubstantiveDetermination_IsDetermined()
    {
        var result =
            AssessmentExecutionRules
                .ResolveWorkflowState(
                    FrameworkDeterminations.Met,
                    null);

        Assert.Equal(
            FrameworkWorkflowStates.Determined,
            result);
    }

    [Fact]
    public void NeedsEvidenceWithNarrative_PreservesWorkflowReadiness()
    {
        var result =
            AssessmentExecutionRules.ToPersistence(
                FrameworkDeterminations.NeedsEvidence,
                "Implementation narrative");

        Assert.Null(result.Determination);

        Assert.Equal(
            FrameworkWorkflowStates
                .ReadyForDetermination,
            result.WorkflowState);
    }

    [Fact]
    public void UnknownDetermination_IsRejected()
    {
        Assert.Throws<
            ArgumentOutOfRangeException>(
            () =>
                AssessmentExecutionRules
                    .ToPersistence(
                        "Unknown",
                        null));
    }
}