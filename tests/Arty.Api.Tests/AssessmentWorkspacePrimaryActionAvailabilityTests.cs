using Arty.Application.Assessments;
using Xunit;

namespace Arty.Api.Tests;

public sealed class AssessmentWorkspacePrimaryActionAvailabilityTests
{
    [Fact]
    public void Approved_scheduled_assessment_can_start()
    {
        var result =
            AssessmentWorkspacePrimaryActionAvailability.Resolve(
                AssessmentStatuses.Scheduled,
                AssessmentWorkflowStates.Approved,
                false,
                false,
                Array.Empty<string>());

        Assert.True(
            result.CanStartAssessment);

        Assert.False(
            result.CanCloseAssessment);
    }

    [Fact]
    public void Under_review_transition_enables_send_to_qa()
    {
        var result =
            AssessmentWorkspacePrimaryActionAvailability.Resolve(
                AssessmentStatuses.InProgress,
                AssessmentWorkflowStates.InProgress,
                false,
                false,
                new[]
                {
                    AssessmentWorkflowStates.UnderReview
                });

        Assert.True(
            result.CanSendToQa);
    }

    [Fact]
    public void Completed_scoring_allows_close_candidate_during_execution()
    {
        var result =
            AssessmentWorkspacePrimaryActionAvailability.Resolve(
                AssessmentStatuses.InProgress,
                AssessmentWorkflowStates.Approved,
                false,
                true,
                Array.Empty<string>());

        Assert.True(
            result.CanCloseAssessment);
    }

    [Fact]
    public void Finalized_assessment_disables_all_primary_mutation_actions()
    {
        var result =
            AssessmentWorkspacePrimaryActionAvailability.Resolve(
                AssessmentStatuses.InProgress,
                AssessmentWorkflowStates.Approved,
                true,
                true,
                new[]
                {
                    AssessmentWorkflowStates.UnderReview
                });

        Assert.False(
            result.CanStartAssessment);

        Assert.False(
            result.CanSendToQa);

        Assert.False(
            result.CanCloseAssessment);
    }
}
