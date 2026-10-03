using System.Text.Json;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
using Xunit;

namespace Arty.Application.Tests.Artimation;

public sealed class ArtimationTablePublicationTests
{
    [Fact]
    public void Table_collection_schedules_structured_json_without_binary_upload_authority()
    {
        var compiled = Compile(Node());
        var now = DateTime.UtcNow;
        var invocation = Assert.Single(ArtimationWorkflowScheduler.PlanNext(
            ArtimationSchedulingModel.Create(compiled.Plan), "{}", [], now, now).Actions);
        Assert.Equal("browser.extract-table", invocation.ActionType);
        Assert.True(ArtimationWorkflowActionCatalog.TryGet(invocation.ActionType, 1, out var descriptor));
        Assert.Equal("json", Assert.Single(descriptor!.Outputs).ValueType);
    }

    [Theory]
    [InlineData("maxRows", 1)]
    [InlineData("maxColumns", 50)]
    [InlineData("maxBytes", 60000)]
    public void Explicit_valid_bounds_publish(string name, int value)
    {
        var node = Node();
        node[name] = value;
        _ = Compile(node);
    }

    [Theory]
    [InlineData("maxRows", 0)]
    [InlineData("maxRows", 1001)]
    [InlineData("maxColumns", 0)]
    [InlineData("maxColumns", 51)]
    [InlineData("maxBytes", 255)]
    [InlineData("maxBytes", 60001)]
    public void Invalid_literal_bounds_reject_publication(string name, int value)
    {
        var node = Node();
        node[name] = value;
        var error = Assert.Throws<ArtimationValidationException>(() => Compile(node));
        Assert.Equal("artimation.workflow.action.input.range", error.Code);
    }

    [Fact]
    public void Resolved_table_limits_are_rechecked_by_scheduler()
    {
        var node = Node();
        node["maxRows"] = new Dictionary<string, string> { ["$ref"] = "variables.rows" };
        var compiled = Compile(node, new[] { new { name = "rows", type = "number", required = true } });
        var now = DateTime.UtcNow;
        var error = Assert.Throws<ArtimationValidationException>(() => ArtimationWorkflowScheduler.PlanNext(
            ArtimationSchedulingModel.Create(compiled.Plan), """{"rows":1001}""", [], now, now));
        Assert.Equal("artimation.schedule.input.limit", error.Code);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Omitted_and_null_optional_limits_reach_the_runner_as_bounded_defaults(bool explicitNull)
    {
        var node = Node();
        if (explicitNull)
        {
            node["maxRows"] = null!;
            node["maxColumns"] = null!;
            node["maxBytes"] = null!;
        }
        var compiled = Compile(node);
        var now = DateTime.UtcNow;
        var invocation = Assert.Single(ArtimationWorkflowScheduler.PlanNext(
            ArtimationSchedulingModel.Create(compiled.Plan), "{}", [], now, now).Actions);
        using var inputs = JsonDocument.Parse(invocation.InputsJson);
        var step = Arty.Application.Artimation.Web.WebRunnerTableRules.FromWorkflowInputs(inputs.RootElement);
        Assert.Null(step.MaximumRows);
        Assert.Null(step.MaximumColumns);
        Assert.Null(step.MaximumOutputBytes);
        _ = Arty.Application.Artimation.Web.WebRunnerTableRules.ValidateCapturedJson(
            """{"columns":["A"],"rows":[["value"]]}""", step);
    }
    private static Dictionary<string, object> Node() => new()
    {
        ["id"] = "root", ["type"] = "action", ["actionType"] = "browser.extract-table",
        ["actionVersion"] = 1, ["selector"] = "table", ["outputKey"] = "result"
    };
    private static ArtimationCompiledRecipe Compile(Dictionary<string, object> node, object? variables = null) =>
        ArtimationWorkflowCompiler.CompileForPublication(ArtimationWorkflowSchemaVersions.Graph,
            JsonSerializer.Serialize(new
            {
                graphVersion = ArtimationWorkflowSchemaVersions.Graph, entryNodeId = "root",
                variables = variables ?? Array.Empty<object>(), outputs = Array.Empty<object>(), nodes = new[] { node }
            }), ArtimationRunnerTypes.Web, "portal");
}
