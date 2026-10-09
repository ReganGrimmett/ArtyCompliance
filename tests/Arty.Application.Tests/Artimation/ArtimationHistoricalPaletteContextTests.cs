using System.Text.Json;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;

namespace Arty.Application.Tests.Artimation;

public sealed class ArtimationHistoricalPaletteContextTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Restore_preserves_known_published_contract_after_palette_retirement(int revision)
    {
        var plan = Plan();
        var historical = HistoricalContext(plan, revision);
        var current = ArtimationRuntimeContextRules.Pin(plan);
        Assert.NotEqual(current.ExecutionContractFingerprint, historical.ExecutionContractFingerprint);
        var restored = Restore(plan, historical);
        Assert.Equal(historical, restored.Context);
        Assert.Equal(historical.ExecutionContractFingerprint, restored.Model.Budget.ExecutionContractFingerprint);
        Assert.Equal(current, ArtimationRuntimeContextRules.Pin(plan));
        Assert.True(ArtimationWorkflowActionCatalog.TryGet("browser.screenshot", 4, out var screenshot));
        Assert.False(screenshot!.IsPrimaryAuthoring);
    }

    [Theory]
    [InlineData("limits")]
    [InlineData("variables")]
    [InlineData("plan")]
    [InlineData("execution fingerprint")]
    [InlineData("runtime fingerprint")]
    [InlineData("contract version")]
    public void Historical_palette_compatibility_does_not_accept_changed_runtime_authority(string change)
    {
        var plan = Plan();
        var historical = HistoricalContext(plan, 1);
        switch (change)
        {
            case "limits": historical = historical with { SchedulingLimitsJson = historical.SchedulingLimitsJson.Replace("600", "601") }; break;
            case "variables": historical = historical with { InitialVariablesJson = "{\"label\":\"other\"}" }; break;
            case "plan": plan = Plan("different destination"); break;
            case "execution fingerprint": historical = historical with { ExecutionContractFingerprint = new string('a', 64) }; break;
            case "runtime fingerprint": historical = historical with { RuntimeContextFingerprint = new string('b', 64) }; break;
            default: historical = historical with { SchedulingContractVersion = 99 }; break;
        }
        Assert.Throws<ArtimationValidationException>(() => Restore(plan, historical));
    }

    [Fact]
    public void Unrecognized_descriptor_change_cannot_be_recovered_as_a_palette_change()
    {
        var plan = Plan();
        var historical = HistoricalContext(plan, 1, changeTimeout: true);
        Assert.Throws<ArtimationValidationException>(() => Restore(plan, historical));
    }

    private static (ArtimationPinnedRuntimeContext Context, ArtimationSchedulingLimits Limits, ArtimationSchedulingModel Model)
        Restore(ArtimationExecutablePlan plan, ArtimationPinnedRuntimeContext context) =>
        ArtimationRuntimeContextRules.Restore(plan, context.SchedulingContractVersion, context.SchedulingLimitsJson,
            context.InitialVariablesJson, context.ExecutionContractFingerprint, context.RuntimeContextFingerprint);

    // Reconstruct the two deployed v1 catalog payloads, independently of the
    // production compatibility resolver. Only palette visibility differed.
    private static ArtimationPinnedRuntimeContext HistoricalContext(ArtimationExecutablePlan plan, int revision, bool changeTimeout = false)
    {
        var context = ArtimationRuntimeContextRules.Pin(plan);
        var actions = plan.Nodes.Where(x => x.Type == "action").OrderBy(x => x.Id, StringComparer.Ordinal).Select(node =>
        {
            using var config = JsonDocument.Parse(node.ConfigurationJson);
            ArtimationWorkflowActionCatalog.TryGet(config.RootElement.GetProperty("actionType").GetString()!,
                config.RootElement.GetProperty("actionVersion").GetInt32(), out var action);
            var descriptor = action! with { IsPrimaryAuthoring = action!.ActionType == "browser.click" || action.ActionType == "browser.screenshot" && revision == 1 };
            if (changeTimeout) descriptor = descriptor with { MaximumTimeoutSeconds = descriptor.MaximumTimeoutSeconds + 1 };
            return new { node = node.Id, descriptor };
        }).ToArray();
        var fingerprint = ArtimationInvocationRules.Hash(ArtimationFingerprint.CanonicalizeJson(JsonSerializer.Serialize(new
        { contract = 1, plan = plan.Fingerprint, limits = new ArtimationSchedulingLimits(), actions })));
        var runtime = ArtimationInvocationRules.Hash(ArtimationFingerprint.CanonicalizeJson(JsonSerializer.Serialize(new
        {
            SchedulingContractVersion = 1, PlanFingerprint = plan.Fingerprint,
            context.SchedulingLimitsJson, context.InitialVariablesJson, ExecutionContractFingerprint = fingerprint
        }, new JsonSerializerOptions(JsonSerializerDefaults.Web))));
        return context with { ExecutionContractFingerprint = fingerprint, RuntimeContextFingerprint = runtime };
    }

    private static ArtimationExecutablePlan Plan(string target = "Open settings") => ArtimationWorkflowCompiler.Compile(2,
        JsonSerializer.Serialize(new
        {
            graphVersion = 2, entryNodeId = "root",
            variables = new[] { new { name = "label", type = "string", required = false } },
            nodes = new object[]
            {
                new { id = "root", type = "sequence", children = new[] { "click", "verify", "capture" } },
                new { id = "click", type = "action", actionType = "browser.click", actionVersion = 3, target },
                new { id = "verify", type = "action", actionType = "browser.assert-checked", actionVersion = 1, selector = "#enabled", @checked = true },
                new { id = "capture", type = "action", actionType = "browser.screenshot", actionVersion = 4, captureMode = "Full Microsoft window" }
            }
        }), "Web", "browser.microsoft-entra").Plan;
}