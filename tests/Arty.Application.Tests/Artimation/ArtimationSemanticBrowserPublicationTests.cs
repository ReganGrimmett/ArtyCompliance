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
    [InlineData("browser.click", 4, "target", "Conditional Access")]
    [InlineData("browser.conditional-access.open-setting", 1, "setting", "Users")]
    [InlineData("browser.wait", 3, "target", "Require multifactor authentication")]
    [InlineData("browser.find", 1, "target", "Require MFA")]
    [InlineData("browser.assert-text", 3, "text", "Require multifactor authentication")]
    [InlineData("browser.assert-checked", 3, "control", "Require multifactor authentication")]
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
    [InlineData("Users", null, "Include")]
    [InlineData("Target resources", null, "Exclude")]
    [InlineData("Network", null, "Include")]
    [InlineData("Conditions", "Device platforms", "Exclude")]
    [InlineData("Conditions", "Locations", "Include")]
    [InlineData("Conditions", "Client apps", null)]
    [InlineData("Conditions", "Filter for devices", null)]
    [InlineData("Conditions", "Authentication flows", null)]
    [InlineData("Grant", null, null)]
    [InlineData("Session", null, null)]
    public void Guided_Conditional_Access_combinations_compile_and_round_trip(
        string section,
        string? condition,
        string? view)
    {
        var node = GuidedConditionalAccess(section, condition, view);
        var compiled = Compile(node);
        var scheduled = Assert.Single(ArtimationWorkflowScheduler.PlanNext(
            ArtimationSchedulingModel.Create(compiled.Plan), "{}", [], DateTime.UtcNow, DateTime.UtcNow).Actions);
        using var inputs = JsonDocument.Parse(scheduled.InputsJson);

        Assert.Equal("Require MFA", inputs.RootElement.GetProperty("policyName").GetString());
        Assert.Equal(section, inputs.RootElement.GetProperty("section").GetString());
        Assert.Equal(condition, inputs.RootElement.TryGetProperty("condition", out var actualCondition) ? actualCondition.GetString() : null);
        Assert.Equal(view, inputs.RootElement.TryGetProperty("view", out var actualView) ? actualView.GetString() : null);
    }

    [Theory]
    [InlineData("Users", null, null)]
    [InlineData("Grant", "Locations", null)]
    [InlineData("Session", null, "Exclude")]
    [InlineData("Conditions", null, null)]
    [InlineData("Conditions", "Client apps", "Include")]
    public void Guided_Conditional_Access_rejects_missing_or_hidden_dependent_values(
        string section,
        string? condition,
        string? view)
    {
        var failure = Assert.Throws<ArtimationValidationException>(() =>
            Compile(GuidedConditionalAccess(section, condition, view)));
        Assert.Equal("artimation.workflow.conditional_access.invalid", failure.Code);
    }

    [Theory]
    [InlineData(25)]
    [InlineData(80)]
    [InlineData(100)]
    [InlineData(125)]
    [InlineData(200)]
    public void Page_Zoom_compiles_supported_percentages(int zoomLevel)
    {
        var compiled = Compile(new Dictionary<string, object>
        {
            ["id"] = "zoom",
            ["type"] = "action",
            ["actionType"] = "browser.page-zoom",
            ["actionVersion"] = 1,
            ["zoomLevel"] = zoomLevel
        });
        var action = Assert.Single(ArtimationWorkflowScheduler.PlanNext(
            ArtimationSchedulingModel.Create(compiled.Plan), "{}", [], DateTime.UtcNow, DateTime.UtcNow).Actions);
        using var inputs = JsonDocument.Parse(action.InputsJson);
        Assert.Equal(zoomLevel, inputs.RootElement.GetProperty("zoomLevel").GetInt32());
    }

    [Theory]
    [InlineData(24)]
    [InlineData(201)]
    public void Page_Zoom_rejects_unsupported_percentages(int zoomLevel)
    {
        var failure = Assert.Throws<ArtimationValidationException>(() => Compile(new Dictionary<string, object>
        {
            ["id"] = "zoom",
            ["type"] = "action",
            ["actionType"] = "browser.page-zoom",
            ["actionVersion"] = 1,
            ["zoomLevel"] = zoomLevel
        }));
        Assert.Equal("artimation.workflow.action.input.range", failure.Code);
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

    private static Dictionary<string, object> GuidedConditionalAccess(
        string section,
        string? condition,
        string? view)
    {
        var node = new Dictionary<string, object>
        {
            ["id"] = "conditional-access",
            ["type"] = "action",
            ["actionType"] = "browser.conditional-access.open-setting",
            ["actionVersion"] = 2,
            ["policyName"] = "Require MFA",
            ["section"] = section
        };
        if (condition is not null) node["condition"] = condition;
        if (view is not null) node["view"] = view;
        return node;
    }
}
