using Arty.Application.Assessments;

namespace Arty.Api.Tests;

public sealed class AssessmentWorkflowStateMachineTests
{
    [Theory]
    [InlineData("Draft", "InProgress", true)]
    [InlineData("Draft", "Approved", false)]
    [InlineData("InProgress", "UnderReview", true)]
    [InlineData("InProgress", "Approved", false)]
    [InlineData("UnderReview", "Approved", true)]
    [InlineData("UnderReview", "Rejected", true)]
    [InlineData("Rejected", "InProgress", true)]
    [InlineData("Approved", "InProgress", false)]
    public void TransitionRules_AreDeterministic(
        string fromState,
        string toState,
        bool expected)
    {
        Assert.Equal(
            expected,
            AssessmentWorkflowStateMachine
                .CanTransition(
                    fromState,
                    toState));
    }

    [Fact]
    public void UnknownState_FailsClosed()
    {
        Assert.False(
            AssessmentWorkflowStateMachine
                .CanTransition(
                    "Unknown",
                    AssessmentWorkflowStates.InProgress));
    }

    [Fact]
    public void Approved_HasNoGenericTransitions()
    {
        Assert.Empty(
            AssessmentWorkflowStateMachine
                .GetAllowedTransitions(
                    AssessmentWorkflowStates.Approved));
    }
}