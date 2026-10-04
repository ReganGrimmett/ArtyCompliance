using System.Text.Json;
using System.Text.Json.Nodes;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Recording;
using Arty.Application.Artimation.Workflow;
using Xunit;

namespace Arty.Application.Tests.Artimation;

public sealed class ArtimationRecipeReferenceImageTests
{
    private static readonly string Graph = """
        {"graphVersion":2,"entryNodeId":"root","variables":[],"outputs":[],
         "nodes":[{"id":"root","type":"sequence","children":["click"]},
                  {"id":"click","type":"action","actionType":"browser.click","actionVersion":1,"selector":"#go"}]}
        """;

    [Fact]
    public void Image_metadata_is_exact_version_authoring_state_and_does_not_change_execution_plan()
    {
        var baseline = ArtimationWorkflowCompiler.CompileForPublication(2, Graph, ArtimationRunnerTypes.Web, "portal");
        var graph = WithReference();
        var compiled = ArtimationWorkflowCompiler.CompileForPublication(2, graph, ArtimationRunnerTypes.Web, "portal");
        var reference = Assert.Single(ArtimationRecipeReferenceImageRules.Parse(compiled.NormalizedRecipeJson, compiled.Plan));
        Assert.Equal("click", reference.NodeId);
        Assert.Equal(baseline.Plan.Fingerprint, compiled.Plan.Fingerprint);
        Assert.NotEqual(ArtimationFingerprint.ComputeObject(JsonSerializer.Deserialize<JsonElement>(Graph)),
            ArtimationFingerprint.ComputeObject(JsonSerializer.Deserialize<JsonElement>(graph)));
        Assert.Empty(ArtimationRecipeReferenceImageRules.Parse(Graph, baseline.Plan));
    }

    [Theory]
    [InlineData("unknown-node")]
    [InlineData("container-node")]
    [InlineData("empty-image")]
    [InlineData("bad-hash")]
    [InlineData("bad-fingerprint")]
    [InlineData("extra-authority")]
    [InlineData("missing-field")]
    [InlineData("duplicate-node")]
    [InlineData("null-array")]
    [InlineData("not-array")]
    public void Invalid_or_authority_bearing_reference_metadata_is_rejected(string mutation)
    {
        var root = JsonNode.Parse(WithReference())!.AsObject();
        var references = root["referenceImages"]!.AsArray();
        var reference = references[0]!.AsObject();
        switch (mutation)
        {
            case "unknown-node": reference["nodeId"] = "unknown"; break;
            case "container-node": reference["nodeId"] = "root"; break;
            case "empty-image": reference["imageVersionId"] = Guid.Empty.ToString(); break;
            case "bad-hash": reference["sha256"] = "bad"; break;
            case "bad-fingerprint": reference["fingerprint"] = "bad"; break;
            case "extra-authority": reference["ownerOrganizationId"] = Guid.NewGuid().ToString(); break;
            case "missing-field": reference.Remove("fingerprint"); break;
            case "duplicate-node": references.Add(reference.DeepClone()); break;
            case "null-array": root["referenceImages"] = null; break;
            case "not-array": root["referenceImages"] = new JsonObject(); break;
        }
        var graph = root.ToJsonString();
        var compiled = ArtimationWorkflowCompiler.CompileForPublication(2, graph, ArtimationRunnerTypes.Web, "portal");
        Assert.Throws<ArtimationValidationException>(() => ArtimationRecipeReferenceImageRules.Parse(graph, compiled.Plan));
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Duplicate_root_metadata_and_excess_reference_count_are_rejected(bool tooMany)
    {
        var original = WithReference();
        var root = JsonNode.Parse(original)!.AsObject();
        var references = root["referenceImages"]!.AsArray();
        string graph;
        if (tooMany)
        {
            var reference = references[0]!.DeepClone();
            for (var index = 0; index < 200; index++) references.Add(reference.DeepClone());
            graph = root.ToJsonString();
        }
        else
        {
            graph = original[..^1] + ",\"referenceImages\":[]}";
        }
        var compiled = ArtimationWorkflowCompiler.CompileForPublication(2, graph, ArtimationRunnerTypes.Web, "portal");
        Assert.Throws<ArtimationValidationException>(() => ArtimationRecipeReferenceImageRules.Parse(graph, compiled.Plan));
    }
    private static string WithReference()
    {
        var root = JsonNode.Parse(Graph)!.AsObject();
        root["referenceImages"] = new JsonArray(new JsonObject
        {
            ["nodeId"] = "click", ["imageVersionId"] = Guid.NewGuid().ToString(),
            ["sha256"] = new string('a', 64), ["fingerprint"] = new string('b', 64)
        });
        return root.ToJsonString();
    }
}