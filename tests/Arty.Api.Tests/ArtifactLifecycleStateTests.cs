using Arty.Application.Artifacts;

namespace Arty.Api.Tests;

public sealed class ArtifactLifecycleStateTests
{
    [Fact]
    public void Pending_CanEnterReview()
    {
        Assert.True(
            ArtifactLifecycleStateMachine.CanTransition(
                ArtifactLifecycleStates.Pending,
                ArtifactLifecycleStates.InReview));
    }

    [Fact]
    public void Pending_CannotApproveDirectly()
    {
        Assert.False(
            ArtifactLifecycleStateMachine.CanTransition(
                ArtifactLifecycleStates.Pending,
                ArtifactLifecycleStates.Approved));
    }

    [Fact]
    public void Review_CanApproveRejectOrRequestChanges()
    {
        Assert.True(
            ArtifactLifecycleStateMachine.CanTransition(
                ArtifactLifecycleStates.InReview,
                ArtifactLifecycleStates.Approved));

        Assert.True(
            ArtifactLifecycleStateMachine.CanTransition(
                ArtifactLifecycleStates.InReview,
                ArtifactLifecycleStates.Rejected));

        Assert.True(
            ArtifactLifecycleStateMachine.CanTransition(
                ArtifactLifecycleStates.InReview,
                ArtifactLifecycleStates.ChangesRequested));
    }

    [Fact]
    public void Finalized_IsTerminalInStateMachine()
    {
        Assert.False(
            ArtifactLifecycleStateMachine.CanTransition(
                ArtifactLifecycleStates.Finalized,
                ArtifactLifecycleStates.Pending));
    }

    [Fact]
    public void Freshness_WithoutDates_IsUnknown()
    {
        var result =
            ArtifactFreshnessEvaluator.Evaluate(
                new ArtifactFreshnessWindow(
                    null,
                    null,
                    null),
                DateTime.UtcNow);

        Assert.Equal(
            ArtifactFreshnessStates.Unknown,
            result);
    }

    [Fact]
    public void Freshness_TransitionsFromFreshToStaleToExpired()
    {
        var now =
            DateTime.UtcNow;

        var window =
            new ArtifactFreshnessWindow(
                now.AddDays(-10),
                now.AddDays(-2),
                now.AddDays(2));

        Assert.Equal(
            ArtifactFreshnessStates.Fresh,
            ArtifactFreshnessEvaluator.Evaluate(
                window,
                now.AddDays(-3)));

        Assert.Equal(
            ArtifactFreshnessStates.Stale,
            ArtifactFreshnessEvaluator.Evaluate(
                window,
                now));

        Assert.Equal(
            ArtifactFreshnessStates.Expired,
            ArtifactFreshnessEvaluator.Evaluate(
                window,
                now.AddDays(3)));
    }

    [Fact]
    public void ExpirationBeforeFreshUntil_IsRejected()
    {
        var now =
            DateTime.UtcNow;

        var errors =
            ArtifactFreshnessEvaluator.Validate(
                new ArtifactFreshnessWindow(
                    now,
                    now.AddDays(10),
                    now.AddDays(5)));

        Assert.Contains(
            errors,
            x =>
                x.Code ==
                "artifact.freshness.expiration_before_fresh_until");
    }
}