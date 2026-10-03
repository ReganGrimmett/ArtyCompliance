using System.Text.Json;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
using Xunit;
using static Arty.Application.Tests.Artimation.ArtimationSchedulingTestSupport;

namespace Arty.Application.Tests.Artimation;

public sealed class ArtimationScheduledReviewTests
{
    [Fact]
    public void Exhausted_group_identifies_one_exact_leaf_frame()
    {
        var model = SingleModel();
        var result = Decide(model, FailAll(model));
        var review = Assert.Single(result.Reviews);
        Assert.Equal(ArtimationScheduleStates.ReviewRequired, result.State);
        Assert.Equal("root", review.NodeId);
        Assert.Equal("acceptance.review_required", review.ReasonCode);
        Assert.Matches("^[0-9a-f]{64}$", review.CauseFingerprint);
        Assert.Equal(0, result.ActiveInvocationCount);
        Assert.Empty(result.Actions);
        Assert.Equal("{}", result.OutputsJson);
    }

    [Fact]
    public void Normal_work_does_not_propose_a_review()
    {
        var result = Decide(SingleModel());
        Assert.Equal(ArtimationScheduleStates.Ready, result.State);
        Assert.Empty(result.Reviews);
        Assert.Equal(0, result.ActiveInvocationCount);
    }

    [Fact]
    public void Running_method_is_waiting_not_an_exhausted_review()
    {
        var model = SingleModel();
        var first = Complete(Assert.Single(Decide(model).Actions), succeeded: false);

        var firstCompletedAt =
            first.CompletedAtUtc ??
            throw new InvalidOperationException(
                "The first method must have a durable completion time.");

        var second = Running(
            Assert.Single(
                Decide(
                    model,
                    new[] { first })
                    .Actions)) with
        {
            /*
             * The second method cannot be admitted before the
             * preceding method reaches its durable completion.
             */
            StartedAtUtc = firstCompletedAt
        };

        var result = Decide(model, new[] { first, second });
        Assert.Equal(ArtimationScheduleStates.Waiting, result.State);
        Assert.Empty(result.Reviews);
        Assert.Equal(1, result.ActiveInvocationCount);
    }

    [Fact]
    public void Stop_policy_does_not_silently_become_manual_review()
    {
        var model = SingleModel(review: false);
        var result = Decide(model, FailAll(model));
        Assert.Equal(ArtimationScheduleStates.Failed, result.State);
        Assert.Equal("acceptance.exhausted", result.ReasonCode);
        Assert.Empty(result.Reviews);
    }

    [Fact]
    public void Accepted_method_never_emits_a_review_trigger()
    {
        var model = SingleModel();
        var accepted = Complete(
            Assert.Single(Decide(model).Actions), """{"result":[1,2]}""");
        var result = Decide(model, new[] { accepted });
        Assert.Equal(ArtimationScheduleStates.Succeeded, result.State);
        Assert.Empty(result.Reviews);
    }

    [Fact]
    public void Fallback_exhaustion_identifies_its_own_leaf()
    {
        var model = Model(new[]
        {
            "{\"id\":\"root\",\"type\":\"fallback\",\"primaryNode\":\"a\",\"fallbackNodes\":[\"b\"]," +
                NonemptyAccept + ",\"onExhausted\":\"ManualReview\"}",
            Action("a"), Action("b")
        });
        var result = Decide(model, FailAll(model));
        Assert.Equal("root", Assert.Single(result.Reviews).NodeId);
        Assert.Equal(ArtimationScheduleStates.ReviewRequired, result.State);
    }

    [Fact]
    public void Propagated_sequence_trace_does_not_create_duplicate_requests()
    {
        var model = Model(new[]
        {
            """{"id":"root","type":"sequence","children":["gate","after"]}""",
            Group("gate", "a", "b"),
            Action("a"), Action("b"), Action("after")
        });
        var result = Decide(model, FailAll(model));
        Assert.Equal("gate", Assert.Single(result.Reviews).NodeId);
        Assert.Empty(result.Actions);
        Assert.DoesNotContain(result.Nodes, value => value.NodeId == "after");
    }

    [Fact]
    public void Cause_does_not_change_merely_because_the_clock_advances()
    {
        var model = SingleModel();
        var history = FailAll(model);
        Assert.Equal(
            Assert.Single(Decide(model, history.ToArray(), now: 10).Reviews),
            Assert.Single(Decide(model, history.ToArray(), now: 20).Reviews));
    }

    [Fact]
    public void Cause_is_independent_of_journal_enumeration_order()
    {
        var model = SingleModel();
        var history = FailAll(model);
        Assert.Equal(
            Assert.Single(Decide(model, history.ToArray()).Reviews),
            Assert.Single(Decide(model, history.Reverse().ToArray()).Reviews));
    }

    [Fact]
    public void A_changed_committed_failure_changes_the_cause()
    {
        var model = SingleModel();
        var original = FailAll(model);
        var changed = original.ToArray();
        var last = changed[^1];
        const string code = "test.changed_failure";
        changed[^1] = last with
        {
            FailureCode = code,
            OutcomeFingerprint = ArtimationInvocationRules.OutcomeFingerprint(
                false, "{}", code, last.FailureMessage)
        };
        Assert.NotEqual(
            Assert.Single(Decide(model, original).Reviews).CauseFingerprint,
            Assert.Single(Decide(model, changed).Reviews).CauseFingerprint);
    }

    [Fact]
    public void Cause_uses_canonical_microsecond_precision()
    {
        var model = SingleModel();
        var history = FailAll(model);
        var canonical = history.ToArray();
        canonical[^1] = canonical[^1] with
        {
            CompletedAtUtc = ArtimationHumanReviewRules.NormalizeTimestamp(
                canonical[^1].CompletedAtUtc!.Value)
        };
        var subMicrosecond = canonical.ToArray();
        subMicrosecond[^1] = subMicrosecond[^1] with
        {
            CompletedAtUtc = subMicrosecond[^1].CompletedAtUtc!.Value.AddTicks(9)
        };
        Assert.Equal(
            Assert.Single(Decide(model, canonical).Reviews).CauseFingerprint,
            Assert.Single(Decide(model, subMicrosecond).Reviews).CauseFingerprint);
    }

    [Fact]
    public void A_different_persistable_completion_time_changes_the_cause()
    {
        var model = SingleModel();
        var history = FailAll(model);
        var changed = history.ToArray();
        changed[^1] = changed[^1] with
        {
            CompletedAtUtc = changed[^1].CompletedAtUtc!.Value.AddTicks(10)
        };
        Assert.NotEqual(
            Assert.Single(Decide(model, history.ToArray()).Reviews).CauseFingerprint,
            Assert.Single(Decide(model, changed).Reviews).CauseFingerprint);
    }

    [Fact]
    public void Parallel_review_drains_admitted_work_before_becoming_review_required()
    {
        var (model, history, _) = ParallelState();
        var result = Decide(model, history.ToArray());
        Assert.Equal(ArtimationScheduleStates.Waiting, result.State);
        Assert.Equal("review.draining", result.ReasonCode);
        Assert.Equal(1, result.ActiveInvocationCount);
        Assert.Equal("gate", Assert.Single(result.Reviews).NodeId);
        Assert.Empty(result.Actions);
        Assert.Equal("{}", result.OutputsJson);
    }

    [Fact]
    public void Settled_sibling_releases_review_boundary_without_changing_its_cause()
    {
        var (model, history, worker) = ParallelState();
        var before = Decide(model, history.ToArray());
        var settled = history.Where(value => value.NodeId != "worker")
            .Append(Complete(worker, at: 3)).ToArray();
        var after = Decide(model, settled);
        Assert.Equal(ArtimationScheduleStates.ReviewRequired, after.State);
        Assert.Equal(0, after.ActiveInvocationCount);
        Assert.Equal(Assert.Single(before.Reviews), Assert.Single(after.Reviews));
        Assert.Empty(after.Actions);
    }

    [Fact]
    public void Unknown_sibling_outcome_is_not_presented_as_resumable_review()
    {
        var (model, history, _) = ParallelState();
        var uncertain = history.Select(value => value.NodeId == "worker"
            ? value with
            {
                State = ArtimationInvocationStates.InDoubt,
                CompletedAtUtc = Start.AddSeconds(3)
            }
            : value).ToArray();
        var result = Decide(model, uncertain);
        Assert.Equal(ArtimationScheduleStates.InDoubt, result.State);
        Assert.Empty(result.Reviews);
        Assert.Empty(result.Actions);
    }

    [Fact]
    public void Independent_parallel_groups_keep_separate_causes()
    {
        var model = Model(new[]
        {
            """{"id":"root","type":"parallel","branches":["left","right"],"maxDegreeOfParallelism":2,"joinNode":"join"}""",
            Group("left", "a1", "a2"), Group("right", "b1", "b2"),
            Action("a1"), Action("a2"), Action("b1"), Action("b2"),
            """{"id":"join","type":"join","sourceNodes":["left","right"],"mode":"All"}"""
        });
        var result = Decide(model, FailAll(model));
        Assert.Equal(ArtimationScheduleStates.ReviewRequired, result.State);
        Assert.Equal(2, result.Reviews.Count);
        Assert.Equal(new[] { "left", "right" },
            result.Reviews.Select(value => value.NodeId).OrderBy(value => value));
        Assert.Equal(2, result.Reviews.Select(value => value.CauseFingerprint).Distinct().Count());
    }

    [Fact]
    public void Nested_parallel_review_reports_all_active_invocations()
    {
        var model = Model(new[]
        {
            """{"id":"root","type":"parallel","branches":["nested","outside"],"maxDegreeOfParallelism":2,"joinNode":"outerJoin"}""",
            """{"id":"nested","type":"parallel","branches":["gate","inside"],"maxDegreeOfParallelism":2,"joinNode":"innerJoin"}""",
            Group("gate", "a", "b"), Action("a"), Action("b"),
            Action("inside"), Action("outside"),
            """{"id":"innerJoin","type":"join","sourceNodes":["gate","inside"],"mode":"All"}""",
            """{"id":"outerJoin","type":"join","sourceNodes":["nested","outside"],"mode":"All"}"""
        });
        var first = Decide(model);
        var history = first.Actions.Select(action => action.NodeId == "a"
            ? Complete(action, succeeded: false) : Running(action)).ToList();
        var b = Assert.Single(Decide(model, history.ToArray()).Actions);
        Assert.Equal("b", b.NodeId);
        history.Add(Complete(b, succeeded: false, at: 2));
        var result = Decide(model, history.ToArray());
        Assert.Equal(ArtimationScheduleStates.Waiting, result.State);
        Assert.Equal("review.draining", result.ReasonCode);
        Assert.Equal(2, result.ActiveInvocationCount);
        Assert.Single(result.Reviews);
        Assert.Empty(result.Actions);
    }

    [Fact]
    public void Whole_execution_timeout_is_not_converted_to_human_review()
    {
        var model = SingleModel(limits: new ArtimationSchedulingLimits(MaximumExecutionSeconds: 30));
        var result = Decide(model, FailAll(model), now: 30);
        Assert.Equal(ArtimationScheduleStates.Failed, result.State);
        Assert.Equal("execution.timeout", result.ReasonCode);
        Assert.Empty(result.Reviews);
        Assert.Empty(result.Actions);
    }

    [Fact]
    public void Corrupt_journal_outcome_cannot_create_a_review_trigger()
    {
        var model = SingleModel();
        var history = FailAll(model);
        history[^1] = history[^1] with { OutcomeFingerprint = new string('0', 64) };
        Assert.Throws<ArtimationValidationException>(() => Decide(model, history.ToArray()));
    }

    [Fact]
    public void Review_descriptor_contains_identity_and_hash_only()
    {
        var names = typeof(ArtimationScheduledReview).GetProperties()
            .Select(value => value.Name).OrderBy(value => value, StringComparer.Ordinal).ToArray();
        Assert.Equal(new[] { "CauseFingerprint", "FramePath", "NodeId", "ReasonCode" }, names);
        var model = SingleModel();
        var result = Decide(model, FailAll(model));
        var json = JsonSerializer.Serialize(Assert.Single(result.Reviews));
        Assert.DoesNotContain("OutputsJson", json);
        Assert.DoesNotContain("FailureMessage", json);
        Assert.DoesNotContain("LeaseToken", json);
    }

    private static string Group(string id, string first, string second, bool review = true) =>
        "{\"id\":\"" + id + "\",\"type\":\"attempt-group\",\"attempts\":[\"" +
        first + "\",\"" + second + "\"]," + NonemptyAccept +
        (review ? ",\"onExhausted\":\"ManualReview\"" : "") + "}";

    private static ArtimationSchedulingModel SingleModel(
        bool review = true, ArtimationSchedulingLimits? limits = null) =>
        Model(new[] { Group("root", "a", "b", review), Action("a"), Action("b") }, limits: limits);

    private static ArtimationScheduleObservation[] FailAll(ArtimationSchedulingModel model)
    {
        var history = new List<ArtimationScheduleObservation>();
        for (var pass = 1; pass <= 8; pass++)
        {
            var decision = Decide(model, history.ToArray());
            if (decision.Actions.Count == 0) return history.ToArray();
            history.AddRange(decision.Actions.Select(action =>
                Complete(action, succeeded: false, at: pass)));
        }
        throw new InvalidOperationException("Synthetic graph did not reach its bounded stop.");
    }

    private static (
        ArtimationSchedulingModel Model,
        ArtimationScheduleObservation[] History,
        ArtimationScheduledAction Worker) ParallelState()
    {
        var model = Model(new[]
        {
            """{"id":"root","type":"parallel","branches":["gate","worker"],"maxDegreeOfParallelism":2,"joinNode":"join"}""",
            Group("gate", "a", "b"), Action("a"), Action("b"), Action("worker"),
            """{"id":"join","type":"join","sourceNodes":["gate","worker"],"mode":"All"}"""
        });
        var initial = Decide(model);
        var first = initial.Actions.Single(value => value.NodeId == "a");
        var worker = initial.Actions.Single(value => value.NodeId == "worker");
        var a = Complete(first, succeeded: false);
        var running = Running(worker);
        var b = Assert.Single(Decide(model, new[] { a, running }).Actions);
        return (model, new[] { a, Complete(b, succeeded: false, at: 2), running }, worker);
    }
}
