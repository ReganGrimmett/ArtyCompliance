using Arty.Application.WorkManagement;

namespace Arty.Api.Tests.WorkManagement;

public sealed class WorkManagementRulesTests
{
    [Fact]
    public void Backlog_CanMoveToReady()
    {
        Assert.True(
            WorkItemLifecycleRules.CanTransition(
                WorkItemStatuses.Backlog,
                WorkItemStatuses.Ready));
    }

    [Fact]
    public void InProgress_CanComplete()
    {
        Assert.True(
            WorkItemLifecycleRules.CanTransition(
                WorkItemStatuses.InProgress,
                WorkItemStatuses.Complete));
    }

    [Fact]
    public void Complete_CanReopen()
    {
        Assert.True(
            WorkItemLifecycleRules.CanTransition(
                WorkItemStatuses.Complete,
                WorkItemStatuses.InProgress));
    }

    [Fact]
    public void SameState_IsRejected()
    {
        Assert.False(
            WorkItemLifecycleRules.CanTransition(
                WorkItemStatuses.Ready,
                WorkItemStatuses.Ready));
    }

    [Fact]
    public void Backlog_CannotCompleteDirectly()
    {
        Assert.False(
            WorkItemLifecycleRules.CanTransition(
                WorkItemStatuses.Backlog,
                WorkItemStatuses.Complete));
    }
}