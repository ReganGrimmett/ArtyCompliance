using Arty.Application.AssessmentExecution;
using Arty.Application.Assessments;

namespace Arty.Api.Tests;

public sealed class
    AssessmentObjectiveOperationalLifecycleRulesTests
{
    [Theory]
    [InlineData("Draft", "Draft")]
    [InlineData("Scheduled", "Draft")]
    [InlineData("In Progress", "InProgress")]
    [InlineData("Delayed", "InProgress")]
    [InlineData("At Risk", "Rejected")]
    public void
        Preparation_IsEditableInSupportedMutableStates(
            string status,
            string workflowState)
    {
        Assert.True(
            AssessmentObjectiveOperationalLifecycleRules
                .CanEditPreparation(
                    false,
                    status,
                    workflowState));
    }

    [Fact]
    public void
        Preparation_IsReadOnlyWhenFinalized()
    {
        Assert.False(
            AssessmentObjectiveOperationalLifecycleRules
                .CanEditPreparation(
                    true,
                    "In Progress",
                    "InProgress"));
    }

    [Theory]
    [InlineData("In Progress", "InProgress")]
    [InlineData("Delayed", "UnderReview")]
    [InlineData("At Risk", "Rejected")]
    public void
        OfficialAssessment_AllowsFormalEvaluationInEligibleLifecycle(
            string status,
            string workflowState)
    {
        Assert.True(
            AssessmentObjectiveOperationalLifecycleRules
                .CanPerformFormalC3PaoEvaluation(
                    false,
                    status,
                    workflowState,
                    AssessmentTypes.Official,
                    true));
    }

    [Theory]
    [InlineData("Gap")]
    [InlineData("Mock")]
    [InlineData("Self-Assessment")]
    [InlineData("")]
    [InlineData("Unknown")]
    [InlineData("official")]
    public void
        NonOfficialAssessmentType_FailsClosedForFormalEvaluation(
            string assessmentType)
    {
        Assert.False(
            AssessmentObjectiveOperationalLifecycleRules
                .CanPerformFormalC3PaoEvaluation(
                    false,
                    "In Progress",
                    "InProgress",
                    assessmentType,
                    true));
    }

    [Fact]
    public void
        NullAssessmentType_FailsClosedForFormalEvaluation()
    {
        Assert.False(
            AssessmentObjectiveOperationalLifecycleRules
                .CanPerformFormalC3PaoEvaluation(
                    false,
                    "In Progress",
                    "InProgress",
                    null,
                    true));
    }

    [Fact]
    public void
        MissingC3Pao_FailsClosedForFormalEvaluation()
    {
        Assert.False(
            AssessmentObjectiveOperationalLifecycleRules
                .CanPerformFormalC3PaoEvaluation(
                    false,
                    "In Progress",
                    "InProgress",
                    AssessmentTypes.Official,
                    false));
    }

    [Fact]
    public void
        FinalizedAssessment_FailsClosedForFormalEvaluation()
    {
        Assert.False(
            AssessmentObjectiveOperationalLifecycleRules
                .CanPerformFormalC3PaoEvaluation(
                    true,
                    "In Progress",
                    "InProgress",
                    AssessmentTypes.Official,
                    true));
    }

    [Theory]
    [InlineData("Draft", "InProgress")]
    [InlineData("Scheduled", "InProgress")]
    [InlineData("In Progress", "Draft")]
    [InlineData("Completed", "UnderReview")]
    public void
        IneligibleLifecycle_FailsClosedForFormalEvaluation(
            string status,
            string workflowState)
    {
        Assert.False(
            AssessmentObjectiveOperationalLifecycleRules
                .CanPerformFormalC3PaoEvaluation(
                    false,
                    status,
                    workflowState,
                    AssessmentTypes.Official,
                    true));
    }
}