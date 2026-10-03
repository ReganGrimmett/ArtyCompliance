using System.Text.Json;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Scripts;
using Arty.Application.Artimation.Workflow;
using Xunit;

namespace Arty.Application.Tests.Artimation;

public sealed class ArtimationPowerShellWorkflowPublicationTests
{
    [Theory]
    [InlineData("owner-reference")]
    [InlineData("version-reference")]
    [InlineData("empty-version")]
    [InlineData("missing-parameters")]
    [InlineData("parameters-reference")]
    [InlineData("undeclared-reference")]
    [InlineData("ambiguous-reference")]
    [InlineData("interpolation")]
    public void Publication_rejects_mutable_identity_and_invalid_parameter_references(string invalid)
    {
        var node = Node();
        switch (invalid)
        {
            case "owner-reference": node["scriptOwnerOrganizationId"] = new Dictionary<string, string> { ["$ref"] = "variables.tenant" }; break;
            case "version-reference": node["scriptVersionId"] = "{{variables.tenant}}"; break;
            case "empty-version": node["scriptVersionId"] = Guid.Empty; break;
            case "missing-parameters": node.Remove("parameters"); break;
            case "parameters-reference": node["parameters"] = new Dictionary<string, object> { ["$ref"] = "variables.tenant" }; break;
            case "undeclared-reference": node["parameters"] = new { TenantId = "{{variables.unknown}}" }; break;
            case "ambiguous-reference": node["parameters"] = new { TenantId = new Dictionary<string, object>
                { ["$ref"] = "variables.tenant", ["extra"] = 1 } }; break;
            case "interpolation": node["parameters"] = new { TenantId = "prefix-{{variables.tenant}}" }; break;
        }
        var error = Assert.Throws<ArtimationValidationException>(() => ArtimationWorkflowCompiler.CompileForPublication(
            ArtimationWorkflowSchemaVersions.Graph, Graph(node),
            ArtimationRunnerTypes.Windows, "microsoft.graph"));
        var expectedCode = invalid switch
        {
            "owner-reference" or "version-reference" or "empty-version" => "artimation.script.runtime.identity.invalid",
            "missing-parameters" => "artimation.script.workflow.input_required",
            "parameters-reference" => "artimation.script.runtime.parameter.name_invalid",
            "undeclared-reference" => "artimation.schedule.reference.undeclared",
            _ => "artimation.script.workflow.reference_invalid"
        };
        Assert.Equal(expectedCode, error.Code);
    }

    [Fact]
    public void Runtime_parameter_type_is_rechecked_after_workflow_reference_resolution()
    {
        var node = Node();
        node["parameters"] = new { TenantId = "{{variables.tenant}}" };
        var compiled = ArtimationWorkflowCompiler.CompileForPublication(ArtimationWorkflowSchemaVersions.Graph,
            Graph(node, "number"), ArtimationRunnerTypes.Windows, "microsoft.graph");
        var model = ArtimationSchedulingModel.Create(compiled.Plan);
        var now = DateTime.UtcNow;
        var action = Assert.Single(ArtimationWorkflowScheduler.PlanNext(
            model, """{"tenant":123}""", [], now, now).Actions);
        var inputs = ArtimationPowerShellActionBindingRules.Parse(action.InputsJson);
        var error = Assert.Throws<ArtimationValidationException>(() =>
            ArtimationPowerShellActionBindingRules.BindParameters(inputs,
                [new("TenantId", ArtimationScriptParameterValueTypes.Guid, true)]));
        Assert.Equal("artimation.script.runtime.parameter.type_mismatch", error.Code);
    }

    private static Dictionary<string, object> Node() => new()
    {
        ["id"] = "collect", ["type"] = "action", ["actionType"] = "script.powershell", ["actionVersion"] = 1,
        ["scriptOwnerOrganizationId"] = Guid.NewGuid(), ["scriptDefinitionId"] = Guid.NewGuid(),
        ["scriptVersionId"] = Guid.NewGuid(), ["parameters"] = new { TenantId = "example" }
    };

    private static string Graph(Dictionary<string, object> node, string variableType = "string") =>
        JsonSerializer.Serialize(new
        {
            graphVersion = ArtimationWorkflowSchemaVersions.Graph, entryNodeId = "collect",
            variables = new[] { new { name = "tenant", type = variableType, required = true } },
            outputs = Array.Empty<object>(), nodes = new[] { node }
        });
}
