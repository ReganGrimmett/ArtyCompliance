using System.Text.Json;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
using Xunit;
using static Arty.Application.Tests.Artimation.ArtimationSchedulingTestSupport;

namespace Arty.Application.Tests.Artimation;

public sealed class ArtimationWorkflowSchedulerTests
{
    [Theory]
    [InlineData("valid")]
    [InlineData("missing-receipt")]
    [InlineData("wrong-hash")]
    [InlineData("wrong-mime")]
    [InlineData("wrong-extension")]
    public void Screenshot_history_requires_a_bounded_canonical_receipt_shape(string variant)
    {
        var model = ArtimationSchedulingModel.Create(Compiled(new[] { """{"id":"root","type":"action","actionType":"browser.screenshot","actionVersion":1}""" },
            outputs: """[{"name":"evidence","type":"screenshot","source":"root.file"}]""", runner: "Web"));
        var proposal = Assert.Single(Decide(model).Actions);
        var file = new Dictionary<string, object?> {
            ["stageId"] = Guid.NewGuid(), ["receiptFingerprint"] = new string('a', 64),
            ["fileName"] = "arty-screenshot.png", ["contentType"] = "image/png",
            ["bytes"] = 10, ["sha256"] = new string('b', 64) };
        if (variant == "missing-receipt") file.Remove("stageId");
        if (variant == "wrong-hash") file["sha256"] = "invalid";
        if (variant == "wrong-mime") file["contentType"] = "application/octet-stream";
        if (variant == "wrong-extension") file["fileName"] = "caller.exe";
        var json = JsonSerializer.Serialize(new { file });
        var completed = Complete(proposal, outputs: json);
        if (variant == "valid") Assert.Equal(ArtimationScheduleStates.Succeeded, Decide(model, new[] { completed }).State);
        else Assert.Equal("artimation.schedule.history.output",
            Assert.Throws<ArtimationValidationException>(() => Decide(model, new[] { completed })).Code);
    }
    [Fact]
    public void Sequence_exposes_only_its_first_unfinished_action()
    {
        var result = Decide(SequenceModel());
        Assert.Equal(ArtimationScheduleStates.Ready, result.State);
        Assert.Equal("a", Assert.Single(result.Actions).NodeId);
    }

    [Fact]
    public void A_committed_outcome_advances_sequence_without_repeating_work()
    {
        var model = SequenceModel();
        var first = Assert.Single(Decide(model).Actions);
        var next = Decide(model, new[] { Complete(first) });
        Assert.Equal("b", Assert.Single(next.Actions).NodeId);
        Assert.NotEqual(first.FramePath, next.Actions[0].FramePath);
    }

    [Fact]
    public void Completed_sequence_has_no_new_actions()
    {
        var model = SequenceModel();
        var a = Complete(Assert.Single(Decide(model).Actions));
        var b = Complete(Assert.Single(Decide(model, new[] { a }).Actions), at: 2);
        var result = Decide(model, new[] { a, b });
        Assert.Equal(ArtimationScheduleStates.Succeeded, result.State);
        Assert.Empty(result.Actions);
    }

    [Fact]
    public void Running_action_never_creates_a_duplicate_execution_proposal()
    {
        var model = Model(new[] { Action("root") });
        var result = Decide(model, new[] { Running(Assert.Single(Decide(model).Actions)) });
        Assert.Equal(ArtimationScheduleStates.Waiting, result.State);
        Assert.Empty(result.Actions);
    }

    [Fact]
    public void Unknown_outcome_stops_fallback_instead_of_repeating_an_operation()
    {
        var model = AlternativesModel();
        var first = Running(Assert.Single(Decide(model).Actions)) with
        {
            State = ArtimationInvocationStates.InDoubt,
            CompletedAtUtc = Start.AddSeconds(1)
        };
        var result = Decide(model, new[] { first });
        Assert.Equal(ArtimationScheduleStates.InDoubt, result.State);
        Assert.Empty(result.Actions);
    }

    [Fact]
    public void Duplicate_history_frames_are_rejected()
    {
        var model = SequenceModel();
        var fact = Complete(Assert.Single(Decide(model).Actions));
        var error = Assert.Throws<ArtimationValidationException>(() => Decide(model, new[] { fact, fact }));
        Assert.Equal("artimation.schedule.history.duplicate", error.Code);
    }

    [Fact]
    public void Outcome_fingerprint_tampering_is_rejected()
    {
        var model = Model(new[] { Action("root") });
        var fact = Complete(Assert.Single(Decide(model).Actions)) with { OutputsJson = "{\"result\":false}" };
        var error = Assert.Throws<ArtimationValidationException>(() => Decide(model, new[] { fact }));
        Assert.Equal("artimation.schedule.history.fingerprint", error.Code);
    }

    [Fact]
    public void Changed_bound_inputs_cannot_reuse_a_recorded_frame()
    {
        var model = PathModel();
        var variables = """{"path":"C:\\one.txt"}""";
        var first = Assert.Single(Decide(model, variables: variables).Actions);
        var error = Assert.Throws<ArtimationValidationException>(() =>
            Decide(model, new[] { Complete(first) }, """{"path":"C:\\two.txt"}"""));
        Assert.Equal("artimation.schedule.history.identity", error.Code);
    }

    [Fact]
    public void Condition_true_selects_only_the_true_branch()
    {
        var result = Decide(ConditionModel(), variables: """{"flag":true}""");
        Assert.Equal("a", Assert.Single(result.Actions).NodeId);
    }

    [Fact]
    public void Condition_false_selects_only_the_false_branch()
    {
        var result = Decide(ConditionModel(), variables: """{"flag":false}""");
        Assert.Equal("b", Assert.Single(result.Actions).NodeId);
    }

    [Fact]
    public void Switch_uses_the_pinned_default_when_no_case_matches()
    {
        var model = Model(new[]
        {
            """{"id":"root","type":"switch","expression":"variables.cloud","cases":{"Commercial":"a"},"defaultNode":"b"}""",
            Action("a"), Action("b")
        }, """[{"name":"cloud","type":"string","required":true}]""");
        Assert.Equal("b", Assert.Single(Decide(model, variables: """{"cloud":"Gcc"}""").Actions).NodeId);
    }

    [Fact]
    public void Failed_validation_prevents_downstream_action_admission()
    {
        var model = Model(new[]
        {
            """{"id":"root","type":"validation","validator":"expression.boolean","validatorVersion":1,"expression":"false","next":["a"]}""",
            Action("a")
        });
        var result = Decide(model);
        Assert.Equal(ArtimationScheduleStates.Failed, result.State);
        Assert.Empty(result.Actions);
    }

    [Fact]
    public void Retry_allocates_a_distinct_frame_for_each_attempt()
    {
        var model = RetryModel(2);
        var first = Assert.Single(Decide(model).Actions);
        var second = Assert.Single(Decide(model, new[] { Complete(first, succeeded: false) }).Actions);
        Assert.Equal(first.NodeId, second.NodeId);
        Assert.NotEqual(first.FramePath, second.FramePath);
    }

    [Fact]
    public void Retry_delay_comes_from_the_committed_failure_time()
    {
        var model = RetryModel(2, delay: 15);
        var failure = Complete(Assert.Single(Decide(model).Actions), succeeded: false);
        var result = Decide(model, new[] { failure });
        Assert.Equal(ArtimationScheduleStates.Waiting, result.State);
        Assert.Equal(Start.AddSeconds(16), result.NotBeforeUtc);
        Assert.Empty(result.Actions);
        Assert.Single(Decide(model, new[] { failure }, now: 16).Actions);
    }

    [Fact]
    public void Retry_stops_at_its_graph_specific_attempt_limit()
    {
        var model = RetryModel(2);
        var first = Complete(Assert.Single(Decide(model).Actions), succeeded: false);
        var second = Complete(Assert.Single(Decide(model, new[] { first }).Actions), succeeded: false, at: 2);
        var result = Decide(model, new[] { first, second });
        Assert.Equal(ArtimationScheduleStates.Failed, result.State);
        Assert.Equal("retry.exhausted", result.ReasonCode);
        Assert.Empty(result.Actions);
    }

    [Fact]
    public void Technically_successful_but_empty_output_moves_to_the_next_method()
    {
        var model = AlternativesModel();
        var empty = Complete(Assert.Single(Decide(model).Actions), """{"result":[]}""");
        var next = Assert.Single(Decide(model, new[] { empty }).Actions);
        Assert.Equal("b", next.NodeId);
    }

    [Fact]
    public void Accepted_fallback_produces_normalized_output_and_method_provenance()
    {
        var model = Model(new[]
        {
            "{\"id\":\"root\",\"type\":\"fallback\",\"primaryNode\":\"a\",\"fallbackNodes\":[\"b\"]," +
            NonemptyAccept + ",\"outputMap\":{\"normalized\":\"outputs.last.result\"}}",
            Action("a"), Action("b")
        }, outputs:
            """[{"name":"data","type":"json","source":"outputs.normalized"},{"name":"method","type":"string","source":"outputs.root.method"}]""");
        var a = Complete(Assert.Single(Decide(model).Actions), succeeded: false);
        var b = Complete(Assert.Single(Decide(model, new[] { a }).Actions), """{"result":[1,2]}""", at: 2);
        var result = Decide(model, new[] { a, b });
        using var output = JsonDocument.Parse(result.OutputsJson);
        Assert.Equal("b", output.RootElement.GetProperty("method").GetString());
        Assert.Equal(2, output.RootElement.GetProperty("data").GetArrayLength());
        Assert.Equal(ArtimationScheduleStates.Succeeded, result.State);
    }

    [Fact]
    public void Exhausted_methods_can_suspend_without_automatic_approval()
    {
        var model = AlternativesModel(review: true);
        var a = Complete(Assert.Single(Decide(model).Actions), succeeded: false);
        var b = Complete(Assert.Single(Decide(model, new[] { a }).Actions), succeeded: false, at: 2);
        var result = Decide(model, new[] { a, b });
        Assert.Equal(ArtimationScheduleStates.ReviewRequired, result.State);
        Assert.Empty(result.Actions);
    }

    [Fact]
    public void For_each_binds_a_typed_item_in_an_isolated_iteration_scope()
    {
        var model = EachModel();
        var variables = """{"items":["C:\\one.txt","C:\\two.txt"]}""";
        var first = Assert.Single(Decide(model, variables: variables).Actions);
        var second = Assert.Single(Decide(model, new[] { Complete(first) }, variables).Actions);
        using var input = JsonDocument.Parse(second.InputsJson);
        Assert.Equal("C:\\two.txt", input.RootElement.GetProperty("path").GetString());
        Assert.NotEqual(first.FramePath, second.FramePath);
    }

    [Fact]
    public void For_each_rejects_an_oversized_collection_before_proposing_work()
    {
        var error = Assert.Throws<ArtimationValidationException>(() =>
            Decide(EachModel(), variables: """{"items":["a","b","c"]}"""));
        Assert.Equal("artimation.schedule.loop.items", error.Code);
    }

    [Fact]
    public void Repeat_until_replays_then_evaluates_the_new_iteration_output()
    {
        var model = RepeatModel();
        var first = Complete(Assert.Single(Decide(model).Actions), """{"result":false}""");
        var second = Complete(Assert.Single(Decide(model, new[] { first }).Actions), at: 2);
        var result = Decide(model, new[] { first, second });
        Assert.Equal(ArtimationScheduleStates.Succeeded, result.State);
    }

    [Fact]
    public void Repeat_until_enforces_its_iteration_ceiling()
    {
        var model = RepeatModel();
        var first = Complete(Assert.Single(Decide(model).Actions), """{"result":false}""");
        var second = Complete(Assert.Single(Decide(model, new[] { first }).Actions), """{"result":false}""", at: 2);
        Assert.Equal("loop.exhausted", Decide(model, new[] { first, second }).ReasonCode);
    }

    [Fact]
    public void Repeat_until_does_not_propose_more_work_after_its_timeout()
    {
        var model = RepeatModel(timeout: 5);
        var result = Decide(model, now: 10);
        Assert.Equal(ArtimationScheduleStates.Failed, result.State);
        Assert.Equal("loop.timeout", result.ReasonCode);
        Assert.Empty(result.Actions);
    }

    [Fact]
    public void Parallel_proposals_respect_the_declared_degree()
    {
        var result = Decide(ParallelModel(2));
        Assert.Equal(2, result.Actions.Count);
        Assert.Equal(new[] { "a", "b" }, result.Actions.Select(value => value.NodeId));
    }

    [Fact]
    public void Parallel_running_work_consumes_capacity_without_being_reproposed()
    {
        var model = ParallelModel(2);
        var initial = Decide(model);
        var running = Running(initial.Actions[0]);
        var result = Decide(model, new[] { running });
        Assert.Equal("b", Assert.Single(result.Actions).NodeId);
    }

    [Fact]
    public void Parallel_all_joins_only_after_all_branches_finish()
    {
        var model = ParallelModel(2);
        var initial = Decide(model);
        var a = Complete(initial.Actions[0]);
        var b = Complete(initial.Actions[1], at: 2);
        var next = Assert.Single(Decide(model, new[] { a, b }).Actions);
        Assert.Equal("c", next.NodeId);
        var c = Complete(next, at: 3);
        Assert.Equal(ArtimationScheduleStates.Succeeded, Decide(model, new[] { a, b, c }).State);
    }

    [Fact]
    public void Parallel_any_drains_existing_work_before_returning_success()
    {
        var model = ParallelModel(2, mode: "Any");
        var first = Decide(model);
        var a = Complete(first.Actions[0]);
        var bRunning = Running(first.Actions[1]);
        var waiting = Decide(model, new[] { a, bRunning });
        Assert.Equal(ArtimationScheduleStates.Waiting, waiting.State);
        Assert.Equal("join.draining", waiting.ReasonCode);
        Assert.Empty(waiting.Actions);
        var b = Complete(first.Actions[1], at: 2);
        Assert.Equal(ArtimationScheduleStates.Succeeded, Decide(model, new[] { a, b }).State);
    }

    [Fact]
    public void Branch_output_is_not_visible_to_a_sibling_before_join()
    {
        var model = Model(new[]
        {
            """{"id":"root","type":"parallel","branches":["a","b"],"maxDegreeOfParallelism":2,"joinNode":"join"}""",
            Action("a"),
            """{"id":"b","type":"action","actionType":"windows.file-metadata","actionVersion":1,"path":{"$ref":"outputs.a.result"}}""",
            """{"id":"join","type":"join","sourceNodes":["a","b"],"mode":"All"}"""
        });
        Assert.Throws<ArtimationValidationException>(() => Decide(model));
    }

    [Fact]
    public void A_completed_loop_does_not_leak_its_local_into_the_outer_scope()
    {
        var model = Model(new[]
        {
            """{"id":"root","type":"sequence","children":["loop","final"]}""",
            """{"id":"loop","type":"for-each","source":"variables.items","itemVariable":"item","bodyNode":"a","maxItems":2}""",
            Action("a"),
            """{"id":"final","type":"action","actionType":"windows.file-metadata","actionVersion":1,"path":{"$ref":"locals.item"}}"""
        }, """[{"name":"items","type":"json","required":true}]""");
        var variables = """{"items":["C:\\one.txt"]}""";
        var a = Complete(Assert.Single(Decide(model, variables: variables).Actions));
        Assert.Throws<ArtimationValidationException>(() => Decide(model, new[] { a }, variables));
    }

    [Fact]
    public void Whole_execution_deadline_prevents_new_admission()
    {
        var model = Model(new[] { Action("root") }, limits: new ArtimationSchedulingLimits(MaximumExecutionSeconds: 5));
        var result = Decide(model);
        Assert.Equal(ArtimationScheduleStates.Failed, result.State);
        Assert.Equal("execution.timeout", result.ReasonCode);
        Assert.Empty(result.Actions);
    }

    [Fact]
    public void History_from_an_unselected_branch_is_rejected()
    {
        var model = ConditionModel();
        var fromFalse = Complete(Assert.Single(Decide(model, variables: """{"flag":false}""").Actions));
        Assert.Throws<ArtimationValidationException>(() => Decide(model, new[] { fromFalse }, """{"flag":true}"""));
    }

    [Fact]
    public void Explicit_continue_preserves_a_warning_and_advances()
    {
        var model = Model(new[]
        {
            """{"id":"root","type":"action","actionType":"windows.system-info","actionVersion":1,"failureBehavior":"Continue","next":["a"]}""",
            Action("a")
        });
        var failed = Complete(Assert.Single(Decide(model).Actions), succeeded: false);
        var next = Decide(model, new[] { failed });
        Assert.Equal("a", Assert.Single(next.Actions).NodeId);
        Assert.Equal("continued.with_warning", next.ReasonCode);
    }

    [Fact]
    public void Explicit_failure_node_is_used_only_after_a_failed_action()
    {
        var model = Model(new[]
        {
            """{"id":"root","type":"action","actionType":"windows.system-info","actionVersion":1,"failureBehavior":"Fallback","failureNodeId":"a"}""",
            Action("a")
        });
        var first = Assert.Single(Decide(model).Actions);
        Assert.Equal("a", Assert.Single(Decide(model, new[] { Complete(first, succeeded: false) }).Actions).NodeId);
        Assert.Equal(ArtimationScheduleStates.Succeeded, Decide(model, new[] { Complete(first) }).State);
    }

    [Fact]
    public void Required_variable_types_are_checked_before_action_admission()
    {
        Assert.Throws<ArtimationValidationException>(() => Decide(PathModel(), variables: """{"path":42}"""));
        Assert.Throws<ArtimationValidationException>(() => Decide(PathModel()));
    }

    [Fact]
    public void Final_output_type_is_checked_without_releasing_evidence()
    {
        var model = Model(new[] { Action("root") }, outputs:
            """[{"name":"report","type":"string","source":"root.result"}]""");
        var fact = Complete(Assert.Single(Decide(model).Actions), """{"result":42}""");
        var error = Assert.Throws<ArtimationValidationException>(() => Decide(model, new[] { fact }));
        Assert.Equal("artimation.schedule.output.type", error.Code);
    }

    [Fact]
    public void Plan_next_is_repeatable_for_the_same_snapshot()
    {
        var model = SequenceModel();
        var a = Complete(Assert.Single(Decide(model).Actions));
        var first = Decide(model, new[] { a });
        var second = Decide(model, new[] { a });
        Assert.Equal(JsonSerializer.Serialize(first), JsonSerializer.Serialize(second));
    }

    [Fact]
    public void Proposed_action_deadline_never_exceeds_the_execution_deadline()
    {
        var model = Model(new[] { Action("root") }, limits: new ArtimationSchedulingLimits(MaximumExecutionSeconds: 12));
        var action = Assert.Single(Decide(model, now: 10).Actions);
        Assert.Equal(Start.AddSeconds(12), action.NotAfterUtc);
    }

    [Fact]
    public void A_repeat_action_deadline_is_capped_by_the_loop_deadline()
    {
        var action = Assert.Single(Decide(RepeatModel(timeout: 20), now: 10).Actions);
        Assert.Equal(Start.AddSeconds(20), action.NotAfterUtc);
    }

    [Fact]
    public void Unsupported_reference_interpolation_is_rejected()
    {
        Assert.Throws<ArtimationValidationException>(() => Model(new[]
        {
            """{"id":"root","type":"action","actionType":"windows.file-metadata","actionVersion":1,"path":"prefix-{{variables.path}}"}"""
        }, """[{"name":"path","type":"string"}]"""));
    }

    [Fact]
    public void Initial_variables_cannot_inject_lease_or_credential_fields()
    {
        Assert.Throws<ArtimationValidationException>(() =>
            Decide(PathModel(), variables: """{"path":"x","leaseToken":"not-authority"}"""));
    }

    private static ArtimationSchedulingModel SequenceModel() => Model(new[]
    {
        """{"id":"root","type":"sequence","children":["a","b"]}""", Action("a"), Action("b")
    });
    private static ArtimationSchedulingModel ConditionModel() => Model(new[]
    {
        """{"id":"root","type":"condition","expression":"variables.flag","trueNode":"a","falseNode":"b"}""",
        Action("a"), Action("b")
    }, """[{"name":"flag","type":"boolean","required":true}]""");
    private static ArtimationSchedulingModel PathModel() => Model(new[]
    {
        """{"id":"root","type":"action","actionType":"windows.file-metadata","actionVersion":1,"path":{"$ref":"variables.path"}}"""
    }, """[{"name":"path","type":"string","required":true}]""");
    private static ArtimationSchedulingModel RetryModel(int attempts, int delay = 0) => Model(new[]
    {
        "{\"id\":\"root\",\"type\":\"retry\",\"targetNode\":\"a\",\"maxAttempts\":" + attempts +
        ",\"baseDelaySeconds\":" + delay + "}", Action("a")
    });
    private static ArtimationSchedulingModel AlternativesModel(bool review = false) => Model(new[]
    {
        "{\"id\":\"root\",\"type\":\"attempt-group\",\"attempts\":[\"a\",\"b\"]," + NonemptyAccept +
        (review ? ",\"onExhausted\":\"ManualReview\"" : "") + "}", Action("a"), Action("b")
    });
    private static ArtimationSchedulingModel EachModel() => Model(new[]
    {
        """{"id":"root","type":"for-each","source":"variables.items","itemVariable":"item","bodyNode":"a","maxItems":2}""",
        """{"id":"a","type":"action","actionType":"windows.file-metadata","actionVersion":1,"path":"{{locals.item}}"}"""
    }, """[{"name":"items","type":"json","required":true}]""");
    private static ArtimationSchedulingModel RepeatModel(int timeout = 60) => Model(new[]
    {
        "{\"id\":\"root\",\"type\":\"repeat-until\",\"bodyNode\":\"a\",\"condition\":\"outputs.a.result == true\"," +
        "\"maxIterations\":2,\"timeoutSeconds\":" + timeout + "}", Action("a")
    });
    private static ArtimationSchedulingModel ParallelModel(int degree, string mode = "All") => Model(new[]
    {
        "{\"id\":\"root\",\"type\":\"parallel\",\"branches\":[\"a\",\"b\",\"c\"],\"maxDegreeOfParallelism\":" +
        degree + ",\"joinNode\":\"join\"}",
        Action("a"), Action("b"), Action("c"),
        "{\"id\":\"join\",\"type\":\"join\",\"sourceNodes\":[\"a\",\"b\",\"c\"],\"mode\":\"" + mode + "\"}"
    });
}
