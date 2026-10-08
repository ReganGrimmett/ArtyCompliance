using System.Text.Json;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;

namespace Arty.Application.Tests.Artimation;

public sealed class ArtimationSemanticBrowserPublicationTests
{
    [Theory]
    [InlineData("browser.authenticate-microsoft", 2, "destination", "https://entra.microsoft.com/")]
    [InlineData("browser.navigate", 2, "destination", "Microsoft Entra")]
    [InlineData("browser.navigate", 2, "destination", "microsoft entra")]
    [InlineData("browser.click", 3, "target", "Conditional Access")]
    [InlineData("browser.wait", 3, "target", "Require multifactor authentication")]
    [InlineData("browser.find", 1, "target", "Require MFA")]
    [InlineData("browser.assert-text", 3, "text", "Require multifactor authentication")]
    public void Human_intent_compiles_and_schedules_without_authored_locators(
        string actionType,
        int actionVersion,
        string input,
        string value)
    {
        var node = new Dictionary<string, object>
        {
            ["id"] = "step-generated-by-arty",
            ["type"] = "action",
            ["actionType"] = actionType,
            ["actionVersion"] = actionVersion,
            [input] = value
        };
        var compiled = Compile(node);
        var now = DateTime.UtcNow;
        var scheduled = Assert.Single(ArtimationWorkflowScheduler.PlanNext(
            ArtimationSchedulingModel.Create(compiled.Plan), "{}", [], now, now).Actions);

        Assert.Equal(actionType, scheduled.ActionType);
        Assert.Equal(actionVersion, scheduled.ActionVersion);
        using var inputs = JsonDocument.Parse(scheduled.InputsJson);
        Assert.Equal(value, inputs.RootElement.GetProperty(input).GetString());
        Assert.DoesNotContain(inputs.RootElement.EnumerateObject(), property =>
            property.Name is "selector" or "frameSelector" or "contextSelectors" or "xpath" or "locator");
    }

    [Fact]
    public void Microsoft_sign_in_rejects_non_Entra_destinations()
    {
        var failure = Assert.Throws<ArtimationValidationException>(() => Compile(new Dictionary<string, object>
        {
            ["id"] = "sign-in",
            ["type"] = "action",
            ["actionType"] = "browser.authenticate-microsoft",
            ["actionVersion"] = 2,
            ["destination"] = "https://example.test/"
        }));

        Assert.Equal("artimation.workflow.browser.semantic_invalid", failure.Code);
    }
    [Fact]
    public void Human_readable_screenshot_defaults_remain_canonical_and_evidence_capable()
    {
        var node = new Dictionary<string, object>
        {
            ["id"] = "capture-generated-by-arty",
            ["type"] = "action",
            ["actionType"] = "browser.screenshot",
            ["actionVersion"] = 4,
            ["capture"] = "Policy details",
            ["captureMode"] = "Visible page"
        };
        var compiled = Compile(node);
        var now = DateTime.UtcNow;
        var scheduled = Assert.Single(ArtimationWorkflowScheduler.PlanNext(
            ArtimationSchedulingModel.Create(compiled.Plan), "{}", [], now, now).Actions);

        Assert.True(ArtimationWorkflowActionCatalog.HasCanonicalEvidenceManifestAdapter(
            scheduled.ActionType, scheduled.ActionVersion));
        using var inputs = JsonDocument.Parse(scheduled.InputsJson);
        Assert.Equal("Policy details", inputs.RootElement.GetProperty("capture").GetString());
        Assert.Equal("Visible page", inputs.RootElement.GetProperty("captureMode").GetString());
    }

    [Theory]
    [InlineData("technical", "selector", "#policy")]
    [InlineData("invalid-choice", "captureMode", "DOM region")]
    [InlineData("area-without-mode", "area", "Policy details")]
    public void Semantic_contract_rejects_technical_or_inconsistent_configuration(
        string cause,
        string name,
        string value)
    {
        var node = new Dictionary<string, object>
        {
            ["id"] = "capture-generated-by-arty",
            ["type"] = "action",
            ["actionType"] = "browser.screenshot",
            ["actionVersion"] = 4,
            ["capture"] = "Policy details",
            ["captureMode"] = "Visible page",
            [name] = value
        };

        var failure = Assert.Throws<ArtimationValidationException>(() => Compile(node));
        Assert.Equal(cause == "technical" ? "artimation.workflow.browser.semantic_invalid" :
            cause == "invalid-choice" ? "artimation.workflow.action.input.option" :
            "artimation.workflow.browser.semantic_invalid", failure.Code);
    }

    private static ArtimationCompiledRecipe Compile(Dictionary<string, object> node) =>
        ArtimationWorkflowCompiler.CompileForPublication(
            ArtimationWorkflowSchemaVersions.Graph,
            JsonSerializer.Serialize(new
            {
                graphVersion = ArtimationWorkflowSchemaVersions.Graph,
                entryNodeId = node["id"],
                variables = Array.Empty<object>(),
                outputs = Array.Empty<object>(),
                nodes = new[] { node }
            }),
            ArtimationRunnerTypes.Web,
            "browser.microsoft-entra");
}
