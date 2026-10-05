using System.Text.Json;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
namespace Arty.Application.Tests.Artimation;
public sealed class ArtimationBoundedCapturePublicationTests
{
    [Fact]
    public void Bounded_contract_survives_compilation_scheduling_and_manifest_admission()
    {
        var plan = Compile(Node()); var now = DateTime.UtcNow;
        var invocation = Assert.Single(ArtimationWorkflowScheduler.PlanNext(ArtimationSchedulingModel.Create(plan.Plan), "{}", [], now, now).Actions);
        Assert.Equal(3, invocation.ActionVersion);
        using var inputs = JsonDocument.Parse(invocation.InputsJson);
        Assert.Equal("#brand\n#policy", inputs.RootElement.GetProperty("contextSelectors").GetString());
        Assert.True(ArtimationWorkflowActionCatalog.HasCanonicalEvidenceManifestAdapter("browser.screenshot", 3));
    }
    [Theory]
    [InlineData("legacy")][InlineData("missing")][InlineData("empty")][InlineData("too-many")]
    [InlineData("duplicate")][InlineData("wrong-type")][InlineData("full-page")][InlineData("reference")]
    public void Invalid_capture_cannot_be_published(string cause)
    {
        var node = Node();
        switch (cause) {
            case "legacy": node["actionVersion"] = 2; break;
            case "missing": node.Remove("selector"); break;
            case "empty": node["contextSelectors"] = ""; break;
            case "too-many": node["contextSelectors"] = "#a\n#b\n#c\n#d\n#e"; break;
            case "duplicate": node["contextSelectors"] = "#mfa"; break;
            case "wrong-type": node["contextSelectors"] = true; break;
            case "full-page": node["fullPage"] = true; break;
            default: node["contextSelectors"] = new { @ref = "value" }; break;
        }
        Assert.Throws<ArtimationValidationException>(() => Compile(node));
    }
    private static Dictionary<string, object> Node() => new() { ["id"] = "capture", ["type"] = "action", ["actionType"] = "browser.screenshot", ["actionVersion"] = 3,
        ["selector"] = "#mfa", ["contextSelectors"] = "#brand\n#policy" };
    private static ArtimationCompiledRecipe Compile(Dictionary<string, object> node) => ArtimationWorkflowCompiler.CompileForPublication(
        ArtimationWorkflowSchemaVersions.Graph, JsonSerializer.Serialize(new { graphVersion = ArtimationWorkflowSchemaVersions.Graph,
            entryNodeId = "capture", variables = Array.Empty<object>(), outputs = Array.Empty<object>(), nodes = new[] { node } }), "Web", "browser.microsoft-entra");
}