using System.Text.Json;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
using Xunit;

namespace Arty.Application.Tests.Artimation;

public sealed class ArtimationWebInteractionPublicationTests
{
    [Theory]
    [InlineData("browser.scroll")]
    [InlineData("browser.clear")]
    [InlineData("browser.keyboard")]
    [InlineData("browser.hover")]
    [InlineData("browser.double-click")]
    [InlineData("browser.wait-state")]
    [InlineData("browser.wait-load")]
    public void Interaction_publishes_and_schedules_with_exact_inputs(string action)
    {
        var node = Node(action);
        var compiled = Compile(node);
        var now = DateTime.UtcNow;
        var invocation = Assert.Single(ArtimationWorkflowScheduler.PlanNext(
            ArtimationSchedulingModel.Create(compiled.Plan), "{}", [], now, now).Actions);
        Assert.Equal(action, invocation.ActionType);
        using var inputs = JsonDocument.Parse(invocation.InputsJson);
        Assert.False(inputs.RootElement.TryGetProperty("id", out _));
        if (action != "browser.wait-load")
            Assert.Equal("#field", inputs.RootElement.GetProperty("selector").GetString());
    }

    [Theory]
    [InlineData("browser.keyboard", "key", "F12")]
    [InlineData("browser.keyboard", "key", "ControlOrMeta+V")]
    [InlineData("browser.keyboard", "key", "arbitrary-code")]
    [InlineData("browser.wait-state", "state", "networkidle")]
    [InlineData("browser.wait-load", "state", "networkidle")]
    [InlineData("browser.wait-state", "state", "Visible")]
    public void Invalid_literal_key_or_state_rejects_publication(string action, string input, string value)
    {
        var node = Node(action);
        node[input] = value;
        var error = Assert.Throws<ArtimationValidationException>(() => Compile(node));
        Assert.Equal("artimation.workflow.browser.interaction_invalid", error.Code);
    }

    [Fact]
    public void Referenced_wait_state_is_scoped_and_resolved_by_scheduler()
    {
        var node = Node("browser.wait-state");
        node["state"] = new Dictionary<string, string> { ["$ref"] = "variables.state" };
        var compiled = Compile(node, new[] { new { name = "state", type = "string", required = true } });
        var now = DateTime.UtcNow;
        var invocation = Assert.Single(ArtimationWorkflowScheduler.PlanNext(
            ArtimationSchedulingModel.Create(compiled.Plan), """{"state":"hidden"}""", [], now, now).Actions);
        using var inputs = JsonDocument.Parse(invocation.InputsJson);
        Assert.Equal("hidden", inputs.RootElement.GetProperty("state").GetString());
    }

    [Fact]
    public void Existing_wait_version_one_retains_its_original_descriptor()
    {
        Assert.True(ArtimationWorkflowActionCatalog.TryGet("browser.wait", 1, out var descriptor));
        Assert.Equal("selector", Assert.Single(descriptor!.Inputs).Name);
        Assert.Empty(descriptor.Outputs);
        Assert.Equal(600, descriptor.MaximumTimeoutSeconds);
    }

    [Fact]
    public void New_interaction_rejects_windows_runner()
    {
        var error = Assert.Throws<ArtimationValidationException>(() => Compile(Node("browser.scroll"),
            runner: ArtimationRunnerTypes.Windows));
        Assert.Equal("artimation.workflow.action.runner.unsupported", error.Code);
    }

    private static Dictionary<string, object> Node(string action)
    {
        var node = new Dictionary<string, object>
        {
            ["id"] = "root", ["type"] = "action", ["actionType"] = action, ["actionVersion"] = 1
        };
        if (action != "browser.wait-load") node["selector"] = "#field";
        if (action == "browser.keyboard") node["key"] = "Enter";
        if (action == "browser.wait-state") node["state"] = "visible";
        if (action == "browser.wait-load") node["state"] = "load";
        return node;
    }
    private static ArtimationCompiledRecipe Compile(Dictionary<string, object> node,
        object? variables = null, string runner = ArtimationRunnerTypes.Web) =>
        ArtimationWorkflowCompiler.CompileForPublication(ArtimationWorkflowSchemaVersions.Graph,
            JsonSerializer.Serialize(new
            {
                graphVersion = ArtimationWorkflowSchemaVersions.Graph, entryNodeId = "root",
                variables = variables ?? Array.Empty<object>(), outputs = Array.Empty<object>(),
                nodes = new[] { node }
            }), runner, "portal");
}
