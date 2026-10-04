using System.Text.Json;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
using Xunit;

namespace Arty.Application.Tests.Artimation;

public sealed class ArtimationDownloadPublicationTests
{
    [Fact]
    public void Download_publishes_typed_file_contract_but_runtime_requires_evidence_adapter()
    {
        var compiled = Compile(Node());
        Assert.True(ArtimationWorkflowActionCatalog.TryGet("browser.download", 1, out var descriptor));
        Assert.Equal("file", Assert.Single(descriptor!.Outputs).ValueType);
        Assert.Equal(new[] { "selector", "fileName", "contentType", "maxBytes" },
            descriptor.Inputs.Select(input => input.Name));
        var error = Assert.Throws<ArtimationValidationException>(() => ArtimationSchedulingModel.Create(compiled.Plan));
        Assert.Equal("artimation.schedule.manifest.required", error.Code);
        var authoringModel = ArtimationSchedulingModel.Create(compiled.Plan, requireRuntimeAdapters: false);
        var now = DateTime.UtcNow;
        var scheduled = Assert.Single(ArtimationWorkflowScheduler.PlanNext(authoringModel, "{}", [], now, now).Actions);
        Assert.Equal("browser.download", scheduled.ActionType);
    }

    [Theory]
    [InlineData("fileName", "../users.csv")]
    [InlineData("fileName", "users.csv ")]
    [InlineData("fileName", "C:\\users.csv")]
    [InlineData("contentType", "text/*")]
    [InlineData("contentType", "text/csv; charset=utf-8")]
    [InlineData("targetOrganizationId", "untrusted")]
    [InlineData("connectionId", "untrusted")]
    [InlineData("connectionVersionId", "untrusted")]
    [InlineData("allowedHosts", "untrusted")]
    [InlineData("headers", "untrusted")]
    [InlineData("method", "POST")]
    [InlineData("outputPath", "C:\\untrusted")]
    public void Invalid_or_authority_bearing_definition_rejects_publication(string field, string value)
    {
        var node = Node();
        node[field] = value;
        Assert.Throws<ArtimationValidationException>(() => Compile(node));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(33554433)]
    public void Invalid_byte_limits_reject_publication(int bytes)
    {
        var node = Node();
        node["maxBytes"] = bytes;
        Assert.Throws<ArtimationValidationException>(() => Compile(node));
    }

    [Theory]
    [InlineData("fileName", "../users.csv", "string")]
    [InlineData("contentType", "text/*", "string")]
    [InlineData("maxBytes", 33554433, "number")]
    public void Resolved_inputs_reject_invalid_contract_before_admission(string field, object value, string type)
    {
        var node = Node();
        node[field] = new Dictionary<string, string> { ["$ref"] = "variables.value" };
        var compiled = Compile(node, new[] { new { name = "value", type, required = true } });
        var model = ArtimationSchedulingModel.Create(compiled.Plan, requireRuntimeAdapters: false);
        var now = DateTime.UtcNow;
        Assert.Throws<ArtimationValidationException>(() => ArtimationWorkflowScheduler.PlanNext(model,
            JsonSerializer.Serialize(new { value }), [], now, now));
    }

    private static Dictionary<string, object> Node() => new()
    {
        ["id"] = "root", ["type"] = "action", ["actionType"] = "browser.download", ["actionVersion"] = 1,
        ["selector"] = "#export", ["fileName"] = "users.csv", ["contentType"] = "text/csv", ["maxBytes"] = 4096
    };

    private static ArtimationCompiledRecipe Compile(Dictionary<string, object> node, object? variables = null) =>
        ArtimationWorkflowCompiler.CompileForPublication(ArtimationWorkflowSchemaVersions.Graph,
            JsonSerializer.Serialize(new
            {
                graphVersion = ArtimationWorkflowSchemaVersions.Graph, entryNodeId = "root",
                variables = variables ?? Array.Empty<object>(), outputs = Array.Empty<object>(), nodes = new[] { node }
            }), ArtimationRunnerTypes.Web, "portal");
}