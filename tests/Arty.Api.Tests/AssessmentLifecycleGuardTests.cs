using Arty.Api.Data.Tenant.Assessments;
using Arty.Api.Data.Tenant.Entities;

namespace Arty.Api.Tests.Assessments;

public sealed class AssessmentLifecycleGuardTests
{
    [Fact]
    public void ExecutionRequiresReadyStateAndQaCompletion()
    {
        Assert.True(
            AssessmentLifecycleGuards.CanBeginExecution(
                AssessmentLifecycleStatuses.ReadyForExecution,
                true));
    }


    [Fact]
    public void ExecutionWithoutQaCompletionIsRejected()
    {
        Assert.False(
            AssessmentLifecycleGuards.CanBeginExecution(
                AssessmentLifecycleStatuses.ReadyForExecution,
                false));
    }


    [Fact]
    public void ClosedAssessmentRequiresClosureState()
    {
        Assert.True(
            AssessmentLifecycleGuards.CanClose(
                AssessmentLifecycleStatuses.Closure));

        Assert.False(
            AssessmentLifecycleGuards.CanClose(
                AssessmentLifecycleStatuses.Execution));
    }
}
