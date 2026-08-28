using Arty.Application.Assessments;

namespace Arty.Api.Tests;

public sealed class AssessmentStartRuleTests
{
    [Fact]
    public void ScheduledApprovedAssessmentCanStart()
    {
        Assert.True(
            AssessmentRules.CanStartAssessment(
                AssessmentStatuses.Scheduled,
                AssessmentWorkflowStates.Approved,
                false));
    }

    [Fact]
    public void ScheduledAssessmentCannotStartBeforeApproval()
    {
        Assert.False(
            AssessmentRules.CanStartAssessment(
                AssessmentStatuses.Scheduled,
                AssessmentWorkflowStates.InProgress,
                false));
    }

    [Fact]
    public void FinalizedAssessmentCannotStart()
    {
        Assert.False(
            AssessmentRules.CanStartAssessment(
                AssessmentStatuses.Scheduled,
                AssessmentWorkflowStates.Approved,
                true));
    }

    [Fact]
    public void InProgressAssessmentCannotStartAgain()
    {
        Assert.False(
            AssessmentRules.CanStartAssessment(
                AssessmentStatuses.InProgress,
                AssessmentWorkflowStates.Approved,
                false));
    }
}