using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;

namespace Arty.Application.Tests.Artimation;

public sealed class ArtimationRuntimeContextTests
{
    [Fact]
    public void Pin_is_deterministic()
    {
        var plan = Plan();
        var first = ArtimationRuntimeContextRules.Pin(plan, """{"path":"C:\\Data\\a.txt"}""");
        var second = ArtimationRuntimeContextRules.Pin(plan, """{"path":"C:\\Data\\a.txt"}""");
        Assert.Equal(first, second);
    }

    [Fact]
    public void Canonical_variable_order_is_stable()
    {
        var plan = PlanWithTwoVariables();
        var first = ArtimationRuntimeContextRules.Pin(plan, """{"path":"a","flag":true}""");
        var second = ArtimationRuntimeContextRules.Pin(plan, """{"flag":true,"path":"a"}""");
        Assert.Equal(first.RuntimeContextFingerprint, second.RuntimeContextFingerprint);
    }

    [Fact]
    public void Variable_change_changes_runtime_fingerprint()
    {
        var plan = Plan();
        var first = ArtimationRuntimeContextRules.Pin(plan, """{"path":"a"}""");
        var second = ArtimationRuntimeContextRules.Pin(plan, """{"path":"b"}""");
        Assert.NotEqual(first.RuntimeContextFingerprint, second.RuntimeContextFingerprint);
    }

    [Fact]
    public void Limit_change_changes_execution_contract()
    {
        var plan = Plan();
        var first = ArtimationRuntimeContextRules.Pin(plan, """{"path":"a"}""");
        var second = ArtimationRuntimeContextRules.Pin(
            plan, """{"path":"a"}""", new ArtimationSchedulingLimits(MaximumConcurrency: 2));
        Assert.NotEqual(first.ExecutionContractFingerprint, second.ExecutionContractFingerprint);
    }

    [Fact]
    public void Required_variable_is_enforced()
    {
        Assert.Throws<ArtimationValidationException>(() =>
            ArtimationRuntimeContextRules.Pin(Plan(), "{}"));
    }

    [Fact]
    public void Unknown_variable_is_rejected()
    {
        Assert.Throws<ArtimationValidationException>(() =>
            ArtimationRuntimeContextRules.Pin(Plan(), """{"path":"a","other":1}"""));
    }

    [Fact]
    public void Variable_type_is_enforced()
    {
        Assert.Throws<ArtimationValidationException>(() =>
            ArtimationRuntimeContextRules.Pin(Plan(), """{"path":12}"""));
    }

    [Fact]
    public void Legacy_plan_is_not_silently_opted_in()
    {
        var legacy = ArtimationWorkflowCompiler.Compile(
            ArtimationWorkflowSchemaVersions.LegacySequential,
            """{"steps":[]}""", "Windows", "windows.local").Plan;
        var error = Assert.Throws<ArtimationValidationException>(() =>
            ArtimationRuntimeContextRules.Pin(legacy));
        Assert.Equal("artimation.schedule.runtime_context.legacy", error.Code);
    }

    [Fact]
    public void Restore_detects_fingerprint_mutation()
    {
        var plan = Plan();
        var context = ArtimationRuntimeContextRules.Pin(plan, """{"path":"a"}""");
        var error = Assert.Throws<ArtimationValidationException>(() =>
            ArtimationRuntimeContextRules.Restore(plan, context.SchedulingContractVersion,
                context.SchedulingLimitsJson, context.InitialVariablesJson,
                context.ExecutionContractFingerprint, new string('a', 64)));
        Assert.Equal("artimation.schedule.runtime_context.mismatch", error.Code);
    }

    [Fact]
    public void Restore_reconstructs_same_model_contract()
    {
        var plan = Plan();
        var context = ArtimationRuntimeContextRules.Pin(plan, """{"path":"a"}""");
        var restored = ArtimationRuntimeContextRules.Restore(plan,
            context.SchedulingContractVersion, context.SchedulingLimitsJson,
            context.InitialVariablesJson, context.ExecutionContractFingerprint,
            context.RuntimeContextFingerprint);
        Assert.Equal(context, restored.Context);
        Assert.Equal(context.ExecutionContractFingerprint,
            restored.Model.Budget.ExecutionContractFingerprint);
    }

    private static ArtimationExecutablePlan Plan() =>
        ArtimationWorkflowCompiler.Compile(
            2,
            """
            {
              "graphVersion":2,
              "entryNodeId":"root",
              "variables":[{"name":"path","type":"string","required":true}],
              "nodes":[
                {
                  "id":"root",
                  "type":"action",
                  "actionType":"windows.file-metadata",
                  "actionVersion":1,
                  "path":{"$ref":"variables.path"}
                }
              ]
            }
            """,
            "Windows",
            "windows.local").Plan;

    private static ArtimationExecutablePlan PlanWithTwoVariables() =>
        ArtimationWorkflowCompiler.Compile(
            2,
            """
            {
              "graphVersion":2,
              "entryNodeId":"root",
              "variables":[
                {"name":"path","type":"string","required":true},
                {"name":"flag","type":"boolean","required":true}
              ],
              "nodes":[
                {
                  "id":"root",
                  "type":"action",
                  "actionType":"windows.file-metadata",
                  "actionVersion":1,
                  "path":{"$ref":"variables.path"}
                }
              ]
            }
            """,
            "Windows",
            "windows.local").Plan;
}
