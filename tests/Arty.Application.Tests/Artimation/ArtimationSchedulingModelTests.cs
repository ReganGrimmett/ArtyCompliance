using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
using Xunit;
using static Arty.Application.Tests.Artimation.ArtimationSchedulingTestSupport;

namespace Arty.Application.Tests.Artimation;

public sealed class ArtimationSchedulingModelTests
{
    [Fact]
    public void Analysis_does_not_rewrite_the_captured_plan()
    {
        var plan = Compiled(new[] { Action("root") });
        var before = plan.Fingerprint;
        var model = ArtimationSchedulingModel.Create(plan);
        Assert.Equal(before, plan.Fingerprint);
        Assert.Equal(1L, model.Budget.MaximumActionInvocations);
    }

    [Fact]
    public void Unpinned_action_is_not_executable()
    {
        var error = Assert.Throws<ArtimationValidationException>(() => Model(new[]
        {
            """{"id":"root","type":"action","actionType":"windows.system-info"}"""
        }));
        Assert.Equal("artimation.schedule.action.unavailable", error.Code);
    }

    [Fact]
    public void Disabled_capability_remains_unavailable()
    {
        Assert.Throws<ArtimationValidationException>(() => Model(new[]
        {
            """{"id":"root","type":"action","actionType":"api.request","actionVersion":1}"""
        }));
    }

    [Fact]
    public void Tampered_plan_fingerprint_is_rejected()
    {
        var plan = Compiled(new[] { Action("root") }) with { Fingerprint = new string('a', 64) };
        Assert.Throws<ArtimationValidationException>(() => ArtimationSchedulingModel.Create(plan));
    }

    [Fact]
    public void Nested_retries_multiply_the_global_budget()
    {
        var nodes = new[]
        {
            """{"id":"root","type":"retry","targetNode":"inner","maxAttempts":5,"baseDelaySeconds":0}""",
            """{"id":"inner","type":"retry","targetNode":"a","maxAttempts":5,"baseDelaySeconds":0}""",
            Action("a")
        };
        Assert.Equal(25L, Model(nodes).Budget.MaximumActionInvocations);
        Assert.Throws<ArtimationValidationException>(() =>
            Model(nodes, limits: new ArtimationSchedulingLimits(MaximumInvocations: 24)));
    }

    [Fact]
    public void Nested_loop_expansion_is_rejected_without_enumerating_iterations()
    {
        Assert.Throws<ArtimationValidationException>(() => Model(new[]
        {
            """{"id":"root","type":"for-each","source":"variables.items","itemVariable":"item","bodyNode":"repeat","maxItems":1000}""",
            """{"id":"repeat","type":"repeat-until","condition":"true","bodyNode":"a","maxIterations":50,"timeoutSeconds":60}""",
            Action("a")
        }, """[{"name":"items","type":"json"}]"""));
    }

    [Fact]
    public void Join_sources_must_match_the_parallel_branch_roots()
    {
        Assert.Throws<ArtimationValidationException>(() => Model(new[]
        {
            """{"id":"root","type":"parallel","branches":["a","b"],"maxDegreeOfParallelism":2,"joinNode":"join"}""",
            Action("a", "c"), Action("b"), Action("c"),
            """{"id":"join","type":"join","sourceNodes":["a","c"],"mode":"All"}"""
        }));
    }

    [Fact]
    public void Standalone_join_is_rejected()
    {
        Assert.Throws<ArtimationValidationException>(() => Model(new[]
        {
            """{"id":"root","type":"sequence","children":["a","b","join"]}""", Action("a"), Action("b"),
            """{"id":"join","type":"join","sourceNodes":["a","b"],"mode":"All"}"""
        }));
    }

    [Fact]
    public void Undeclared_expression_variable_is_rejected()
    {
        Assert.Throws<ArtimationValidationException>(() => Model(new[]
        {
            """{"id":"root","type":"condition","expression":"variables.missing == true","trueNode":"a","falseNode":"b"}""",
            Action("a"), Action("b")
        }));
    }

    [Fact]
    public void Repeat_until_requires_a_timeout_as_well_as_iteration_count()
    {
        var error = Assert.Throws<ArtimationValidationException>(() => Model(new[]
        {
            """{"id":"root","type":"repeat-until","condition":"true","bodyNode":"a","maxIterations":2}""",
            Action("a")
        }));
        Assert.Equal("artimation.schedule.loop.timeout.required", error.Code);
    }

    [Fact]
    public void First_valid_output_requires_an_acceptance_validator()
    {
        var error = Assert.Throws<ArtimationValidationException>(() => Model(new[]
        {
            """{"id":"root","type":"attempt-group","attempts":["a","b"]}""", Action("a"), Action("b")
        }));
        Assert.Equal("artimation.schedule.accept.required", error.Code);
    }

    [Fact]
    public void Execution_contract_fingerprint_includes_selected_limits()
    {
        var nodes = new[] { Action("root") };
        Assert.NotEqual(Model(nodes).Budget.ExecutionContractFingerprint,
            Model(nodes, limits: new ArtimationSchedulingLimits(MaximumConcurrency: 1)).Budget.ExecutionContractFingerprint);
    }

    [Fact]
    public void Screenshot_scheduling_pins_the_available_canonical_evidence_adapter()
    {
        var plan = Compiled(new[]
        {
            """{"id":"root","type":"action","actionType":"browser.screenshot","actionVersion":1}"""
        }, runner: "Web");
        var model = ArtimationSchedulingModel.Create(plan);
        var runtime = ArtimationRuntimeContextRules.Pin(plan);
        Assert.Equal(model.Budget.ExecutionContractFingerprint, runtime.ExecutionContractFingerprint);
        Assert.True(ArtimationWorkflowActionCatalog.HasCanonicalEvidenceManifestAdapter("browser.screenshot", 2));
        Assert.True(ArtimationWorkflowActionCatalog.HasCanonicalEvidenceManifestAdapter("browser.extract-table", 2));
        Assert.True(ArtimationWorkflowActionCatalog.HasCanonicalEvidenceManifestAdapter("browser.screenshot", 3));
        Assert.False(ArtimationWorkflowActionCatalog.HasCanonicalEvidenceManifestAdapter("browser.screenshot", 4));
        Assert.False(ArtimationWorkflowActionCatalog.HasCanonicalEvidenceManifestAdapter("browser.future-capture", 1));
    }

    [Fact]
    public void Analysis_is_stable_across_serialized_node_order()
    {
        var sequence = """{"id":"root","type":"sequence","children":["a","b"]}""";
        Assert.Equal(Model(new[] { sequence, Action("a"), Action("b") }).Budget,
            Model(new[] { Action("b"), Action("a"), sequence }).Budget);
    }
}
