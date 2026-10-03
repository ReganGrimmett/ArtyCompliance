using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
using Xunit;
using static Arty.Application.Tests.Artimation.ArtimationSchedulingTestSupport;

namespace Arty.Application.Tests.Artimation;

public sealed class ArtimationHumanReviewContinuationSchedulerTests
{
    [Fact]
    public void Matching_continue_resumes_after_the_exact_exhausted_frame()
    {
        var model = ModelWithNext();
        var history = FailUntilReview(model);
        var suspended = Decide(model, history);
        var continuation = Continue(Assert.Single(suspended.Reviews), 3, 30);

        var resumed = DecideWithReview(model, history, new[] { continuation }, now: 31);

        Assert.Equal(ArtimationScheduleStates.Ready, resumed.State);
        Assert.Equal("after", Assert.Single(resumed.Actions).NodeId);
        Assert.Equal("acceptance.review_continued", resumed.ReasonCode);
        Assert.Empty(resumed.Reviews);
    }

    [Fact]
    public void Continue_does_not_promote_failed_candidate_output_or_method_provenance()
    {
        var model = Model(new[]
        {
            "{\"id\":\"root\",\"type\":\"attempt-group\",\"attempts\":[\"a\",\"b\"]," +
                NonemptyAccept +
                ",\"onExhausted\":\"ManualReview\",\"outputMap\":{\"normalized\":\"outputs.last.result\"}}",
            Action("a"), Action("b")
        }, outputs:
            """[{"name":"data","type":"json","source":"outputs.normalized"},{"name":"method","type":"string","source":"outputs.root.method"}]""");
        var history = FailUntilReview(model);
        var suspended = Decide(model, history);
        var continuation = Continue(Assert.Single(suspended.Reviews), 3, 4);

        var error = Assert.Throws<ArtimationValidationException>(() =>
            DecideWithReview(model, history, new[] { continuation }, now: 5));

        Assert.Equal(
            "artimation.schedule.reference.missing",
            error.Code);
    }

    [Fact]
    public void Continue_with_a_changed_cause_is_rejected()
    {
        var model = ModelWithNext();
        var history = FailUntilReview(model);
        var review = Assert.Single(Decide(model, history).Reviews);
        var continuation = Continue(review, 3, 4) with
        {
            CauseFingerprint = new string('0', 64)
        };

        var error = Assert.Throws<ArtimationValidationException>(() =>
            DecideWithReview(model, history, new[] { continuation }, now: 5));

        Assert.Equal("artimation.schedule.review.history.mismatch", error.Code);
    }

    [Fact]
    public void Duplicate_continue_for_the_same_frame_is_rejected()
    {
        var model = ModelWithNext();
        var history = FailUntilReview(model);
        var continuation = Continue(Assert.Single(Decide(model, history).Reviews), 3, 4);

        var duplicate = continuation with
        {
            RequestId = Guid.NewGuid(),
            RequestedAtUtc = continuation.DecidedAtUtc,
            DecidedAtUtc = continuation.DecidedAtUtc.AddSeconds(1)
        };

        var error = Assert.Throws<ArtimationValidationException>(() =>
            DecideWithReview(
                model,
                history,
                new[] { continuation, duplicate },
                5));

        Assert.Equal(
            "artimation.schedule.review.history.duplicate",
            error.Code);
    }

    [Fact]
    public void Unreachable_continue_history_is_rejected()
    {
        var model = Model(new[] { Action("root") });
        var continuation = new ArtimationScheduleReviewContinuation(
            Guid.NewGuid(), "ghost", "r/n99", new string('a', 64),
            Canonical(Start.AddSeconds(1)), Canonical(Start.AddSeconds(2)));

        var error = Assert.Throws<ArtimationValidationException>(() =>
            DecideWithReview(model, Array.Empty<ArtimationScheduleObservation>(), new[] { continuation }, 3));

        Assert.Equal("artimation.schedule.review.history.unreachable", error.Code);
    }

    [Fact]
    public void Human_wait_is_excluded_from_the_global_execution_deadline()
    {
        var model = ModelWithNext(new ArtimationSchedulingLimits(MaximumExecutionSeconds: 5));
        var history = FailUntilReview(model);
        var review = Assert.Single(Decide(model, history, now: 3).Reviews);
        var continuation = Continue(review, 3, 100);

        var resumed = DecideWithReview(model, history, new[] { continuation }, now: 101);
        var next = Assert.Single(resumed.Actions);

        Assert.Equal("after", next.NodeId);
        Assert.Equal(Start.AddSeconds(102), next.NotAfterUtc);
    }

    [Fact]
    public void Extended_execution_deadline_still_fails_closed_after_active_time_expires()
    {
        var model = ModelWithNext(new ArtimationSchedulingLimits(MaximumExecutionSeconds: 5));
        var history = FailUntilReview(model);
        var review = Assert.Single(Decide(model, history, now: 3).Reviews);
        var continuation = Continue(review, 3, 100);

        var result = DecideWithReview(model, history, new[] { continuation }, now: 102);

        Assert.Equal(ArtimationScheduleStates.Failed, result.State);
        Assert.Equal("execution.timeout", result.ReasonCode);
        Assert.Empty(result.Actions);
    }

    [Fact]
    public void A_review_requested_after_the_then_effective_deadline_is_rejected()
    {
        var model = ModelWithNext(new ArtimationSchedulingLimits(MaximumExecutionSeconds: 5));
        var history = FailUntilReview(model);
        var review = Assert.Single(Decide(model, history, now: 3).Reviews);
        var continuation = Continue(review, 5, 10);

        var error = Assert.Throws<ArtimationValidationException>(() =>
            DecideWithReview(model, history, new[] { continuation }, now: 11));

        Assert.Equal("artimation.schedule.review.history.invalid", error.Code);
    }

    private static ArtimationSchedulingModel ModelWithNext(
        ArtimationSchedulingLimits? limits = null) =>
        Model(new[]
        {
            "{\"id\":\"root\",\"type\":\"attempt-group\",\"attempts\":[\"a\",\"b\"]," +
                NonemptyAccept +
                ",\"onExhausted\":\"ManualReview\",\"next\":[\"after\"]}",
            Action("a"), Action("b"), Action("after")
        }, limits: limits);

    private static ArtimationScheduleObservation[] FailUntilReview(
        ArtimationSchedulingModel model)
    {
        var history = new List<ArtimationScheduleObservation>();
        for (var pass = 1; pass <= 8; pass++)
        {
            var decision = Decide(model, history.ToArray(), now: pass);
            if (decision.State == ArtimationScheduleStates.ReviewRequired)
                return history.ToArray();
            var action = Assert.Single(decision.Actions);
            history.Add(Complete(action, succeeded: false, at: pass));
        }
        throw new InvalidOperationException("Synthetic workflow did not reach human review.");
    }

    private static ArtimationScheduleReviewContinuation Continue(
        ArtimationScheduledReview review,
        int requestedAt,
        int decidedAt) =>
        new(
            Guid.NewGuid(),
            review.NodeId,
            review.FramePath,
            review.CauseFingerprint,
            Canonical(Start.AddSeconds(requestedAt)),
            Canonical(Start.AddSeconds(decidedAt)));

    private static ArtimationScheduleDecision DecideWithReview(
        ArtimationSchedulingModel model,
        IReadOnlyList<ArtimationScheduleObservation> observations,
        IReadOnlyList<ArtimationScheduleReviewContinuation> continuations,
        int now) =>
        ArtimationWorkflowScheduler.PlanNext(
            model,
            "{}",
            observations,
            continuations,
            Start,
            Start.AddSeconds(now));

    private static DateTime Canonical(DateTime value) =>
        ArtimationHumanReviewRules.NormalizeTimestamp(value);
}