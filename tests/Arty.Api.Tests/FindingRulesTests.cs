using Arty.Application.Findings;

namespace Arty.Api.Tests.Findings;

public sealed class FindingRulesTests
{
    [Fact]
    public void LifecycleStates_AreSeparateFromOfficialDeterminations()
    {
        Assert.DoesNotContain(
            "MET",
            FindingLifecycleStates.All);

        Assert.DoesNotContain(
            "NOT MET",
            FindingLifecycleStates.All);

        Assert.DoesNotContain(
            "N/A",
            FindingLifecycleStates.All);
    }

    [Fact]
    public void ClosedFinding_CanOnlyReopenToOpen()
    {
        Assert.True(
            FindingRules.CanTransition(
                FindingLifecycleStates.Closed,
                FindingLifecycleStates.Open));

        Assert.False(
            FindingRules.CanTransition(
                FindingLifecycleStates.Closed,
                FindingLifecycleStates.Resolved));

        Assert.False(
            FindingRules.CanTransition(
                FindingLifecycleStates.Closed,
                FindingLifecycleStates.UnderReview));
    }

    [Fact]
    public void ResolvedFinding_CanReopenOrClose()
    {
        Assert.True(
            FindingRules.CanTransition(
                FindingLifecycleStates.Resolved,
                FindingLifecycleStates.Open));

        Assert.True(
            FindingRules.CanTransition(
                FindingLifecycleStates.Resolved,
                FindingLifecycleStates.Closed));

        Assert.False(
            FindingRules.CanTransition(
                FindingLifecycleStates.Resolved,
                FindingLifecycleStates.UnderReview));
    }
}