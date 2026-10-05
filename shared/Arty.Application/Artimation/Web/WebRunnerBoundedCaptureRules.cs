using System.Text.Json;
using Arty.Application.Artimation.Workflow;
namespace Arty.Application.Artimation.Web;

/// <summary>Fixed visible DOM anchors define a viewport-bound native PNG; no authored code or coordinates.</summary>
public static class WebRunnerBoundedCaptureRules
{
    public static void ValidatePublication(ArtimationWorkflowActionDescriptor descriptor, JsonElement inputs)
    {
        var bounded = descriptor.ActionType == "browser.screenshot" && descriptor.Version == 3;
        if (!bounded && !inputs.TryGetProperty("contextSelectors", out _)) return;
        if (!bounded || inputs.EnumerateObject().Count(p => p.Name == "contextSelectors") != 1 ||
            inputs.EnumerateObject().Count(p => p.Name == "selector") != 1 ||
            inputs.EnumerateObject().Count(p => p.Name == "fullPage") > 1 ||
            !inputs.TryGetProperty("selector", out var primary) || primary.ValueKind != JsonValueKind.String ||
            string.IsNullOrWhiteSpace(primary.GetString()) || primary.GetString()!.Length > 2000 ||
            !inputs.TryGetProperty("contextSelectors", out var context) || context.ValueKind != JsonValueKind.String ||
            inputs.TryGetProperty("fullPage", out var full) && full.ValueKind != JsonValueKind.False)
            throw Invalid();
        _ = Parse(context.GetString()!, primary.GetString()!);
    }
    public static IReadOnlyList<string> Parse(string value, string primary)
    {
        if (value.Length > 8192) throw Invalid();
        var selectors = value.Split('\n').Select(s => s.Trim()).Where(s => s.Length != 0).ToArray();
        if (selectors.Length is < 1 or > 4 || selectors.Any(s => s.Length > 2000) ||
            selectors.Append(primary).Distinct(StringComparer.Ordinal).Count() != selectors.Length + 1) throw Invalid();
        return selectors;
    }
    private static ArtimationValidationException Invalid() => new("artimation.workflow.browser.capture_region_invalid",
        "Bounded capture requires one primary selector and one to four distinct literal context selectors on version three, without full-page capture.");
}