using System.Text.Json;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
namespace Arty.Application.Tests.Artimation;
public sealed class ArtimationFramePublicationTests
{
    [Theory]
    [InlineData("browser.click")][InlineData("browser.wait")][InlineData("browser.screenshot")]
    [InlineData("browser.assert-text")][InlineData("browser.assert-checked")][InlineData("browser.extract-table")]
    public void Frame_selector_survives_publication_and_durable_scheduling(string action)
    {
        var node = Node(action); var compiled = Compile(node); var now = DateTime.UtcNow;
        var invocation = Assert.Single(ArtimationWorkflowScheduler.PlanNext(ArtimationSchedulingModel.Create(compiled.Plan), "{}", [], now, now).Actions);
        Assert.Equal(2, invocation.ActionVersion);
        using var inputs = JsonDocument.Parse(invocation.InputsJson);
        Assert.Equal("iframe.active", inputs.RootElement.GetProperty("frameSelector").GetString());
        Assert.Equal("#proof", inputs.RootElement.GetProperty("selector").GetString());
        if (action is "browser.screenshot" or "browser.extract-table") Assert.True(ArtimationWorkflowActionCatalog.HasCanonicalEvidenceManifestAdapter(action, 2));
    }
    [Theory]
    [InlineData("legacy")][InlineData("unknown-version")][InlineData("empty")][InlineData("too-long")][InlineData("wrong-type")]
    public void Invalid_frame_contract_rejects_publication(string cause)
    {
        var node = Node("browser.click");
        switch (cause)
        {
            case "legacy": node["actionVersion"] = 1; break;
            case "unknown-version": node["actionVersion"] = 3; break;
            case "empty": node["frameSelector"] = ""; break;
            case "too-long": node["frameSelector"] = new string('x', 2001); break;
            default: node["frameSelector"] = true; break;
        }
        Assert.Throws<ArtimationValidationException>(() => Compile(node));
    }
    private static Dictionary<string, object> Node(string action)
    {
        var node = new Dictionary<string, object> { ["id"] = "root", ["type"] = "action", ["actionType"] = action, ["actionVersion"] = 2,
            ["frameSelector"] = "iframe.active", ["selector"] = "#proof" };
        if (action == "browser.assert-text") node["text"] = "Require MFA";
        if (action == "browser.assert-checked") node["checked"] = true;
        if (action == "browser.extract-table") node["outputKey"] = "table";
        return node;
    }
    private static ArtimationCompiledRecipe Compile(Dictionary<string, object> node) => ArtimationWorkflowCompiler.CompileForPublication(
        ArtimationWorkflowSchemaVersions.Graph, JsonSerializer.Serialize(new { graphVersion = ArtimationWorkflowSchemaVersions.Graph,
            entryNodeId = "root", variables = Array.Empty<object>(), outputs = Array.Empty<object>(), nodes = new[] { node } }), "Web", "browser.microsoft-entra");
}