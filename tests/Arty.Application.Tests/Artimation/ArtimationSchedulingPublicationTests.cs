using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;

namespace Arty.Application.Tests.Artimation;

public sealed class ArtimationSchedulingPublicationTests
{
    [Fact]
    public void Object_typed_reference_is_publishable()
    {
        _ = Publish(Action("""{"$ref":"variables.path"}"""));
    }

    [Fact]
    public void Whole_value_reference_string_is_publishable()
    {
        _ = Publish(Action("\"{{variables.path}}\""));
    }

    [Fact]
    public void String_interpolation_is_rejected()
    {
        var error = Assert.Throws<ArtimationValidationException>(() =>
            Publish(Action("\"prefix-{{variables.path}}\"")));
        Assert.Equal("artimation.workflow.action.reference.interpolation", error.Code);
    }

    [Fact]
    public void Undeclared_reference_is_rejected()
    {
        var error = Assert.Throws<ArtimationValidationException>(() =>
            Publish(Action("""{"$ref":"variables.missing"}""")));
        Assert.Equal("artimation.schedule.reference.undeclared", error.Code);
    }

    [Fact]
    public void Nested_reference_on_primitive_variable_is_rejected()
    {
        var error = Assert.Throws<ArtimationValidationException>(() =>
            Publish(Action("""{"$ref":"variables.path.value"}""")));
        Assert.Equal("artimation.schedule.reference.type", error.Code);
    }

    [Fact]
    public void Repeat_until_requires_timeout_at_publication()
    {
        var error = Assert.Throws<ArtimationValidationException>(() =>
            ArtimationWorkflowCompiler.CompileForPublication(
                2,
                """
                {
                  "graphVersion":2,
                  "entryNodeId":"root",
                  "nodes":[
                    {"id":"root","type":"repeat-until","condition":"true","bodyNode":"body","maxIterations":2},
                    {"id":"body","type":"action","actionType":"windows.system-info","actionVersion":1}
                  ]
                }
                """,
                "Windows",
                "windows.local"));
        Assert.Equal("artimation.schedule.loop.timeout.required", error.Code);
    }

    [Fact]
    public void Attempt_group_requires_acceptance_validator()
    {
        Assert.Throws<ArtimationValidationException>(() =>
            ArtimationWorkflowCompiler.CompileForPublication(
                2,
                """
                {
                  "graphVersion":2,
                  "entryNodeId":"root",
                  "nodes":[
                    {"id":"root","type":"attempt-group","attempts":["a"]},
                    {"id":"a","type":"action","actionType":"windows.system-info","actionVersion":1}
                  ]
                }
                """,
                "Windows",
                "windows.local"));
    }

    [Fact]
    public void Acceptance_validator_must_use_current_method_output()
    {
        Assert.Throws<ArtimationValidationException>(() =>
            ArtimationWorkflowCompiler.CompileForPublication(
                2,
                """
                {
                  "graphVersion":2,
                  "entryNodeId":"root",
                  "variables":[{"name":"flag","type":"boolean","required":false,"default":true}],
                  "nodes":[
                    {
                      "id":"root",
                      "type":"attempt-group",
                      "attempts":["a"],
                      "accept":{"validator":"expression.boolean","validatorVersion":1,"expression":"variables.flag"}
                    },
                    {"id":"a","type":"action","actionType":"windows.system-info","actionVersion":1}
                  ]
                }
                """,
                "Windows",
                "windows.local"));
    }

    [Fact]
    public void Aggregate_execution_budget_is_enforced_at_publication()
    {
        var error = Assert.Throws<ArtimationValidationException>(() =>
            ArtimationWorkflowCompiler.CompileForPublication(
                2,
                """
                {
                  "graphVersion":2,
                  "entryNodeId":"root",
                  "variables":[{"name":"items","type":"json","required":false,"default":[]}],
                  "nodes":[
                    {
                      "id":"root",
                      "type":"repeat-until",
                      "condition":"false",
                      "bodyNode":"each",
                      "maxIterations":50,
                      "timeoutSeconds":600
                    },
                    {
                      "id":"each",
                      "type":"for-each",
                      "source":"variables.items",
                      "itemVariable":"item",
                      "bodyNode":"action",
                      "maxItems":1000
                    },
                    {"id":"action","type":"action","actionType":"windows.system-info","actionVersion":1}
                  ]
                }
                """,
                "Windows",
                "windows.local"));
        Assert.Equal("artimation.schedule.budget.exceeded", error.Code);
    }

    [Fact]
    public void Screenshot_can_publish_before_manifest_runtime_adapter_is_available()
    {
        var compiled = ArtimationWorkflowCompiler.CompileForPublication(
            2,
            """
            {
              "graphVersion":2,
              "entryNodeId":"root",
              "nodes":[
                {
                  "id":"root",
                  "type":"action",
                  "actionType":"browser.screenshot",
                  "actionVersion":1
                }
              ]
            }
            """,
            "Web",
            "browser.service");
        Assert.Equal("TypedGraph", compiled.Plan.CompatibilityMode);
    }

    private static ArtimationCompiledRecipe Publish(string actionJson) =>
        ArtimationWorkflowCompiler.CompileForPublication(
            2,
            $$"""
            {
              "graphVersion":2,
              "entryNodeId":"root",
              "variables":[{"name":"path","type":"string","required":true}],
              "nodes":[{{actionJson}}]
            }
            """,
            "Windows",
            "windows.local");

    private static string Action(string path) =>
        $$"""
        {
          "id":"root",
          "type":"action",
          "actionType":"windows.file-metadata",
          "actionVersion":1,
          "path":{{path}}
        }
        """;
}
