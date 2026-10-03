using System.Text.Json;
using Arty.Application.Artimation.Workflow;

namespace Arty.Application.Artimation.Web;

/// <summary>Fixed browser interactions; no arbitrary JavaScript or OS keyboard execution.</summary>
public static class WebRunnerInteractionRules
{
    private static readonly IReadOnlySet<string> Keys = new HashSet<string>(StringComparer.Ordinal)
    {
        "Enter", "Tab", "Shift+Tab", "Escape", "ArrowDown", "ArrowUp", "ArrowLeft", "ArrowRight",
        "Home", "End", "PageDown", "PageUp", "Space", "Backspace", "Delete", "ControlOrMeta+A"
    };

    public static bool IsSupported(WebRunnerStepKind kind) => kind is
        WebRunnerStepKind.ScrollIntoView or WebRunnerStepKind.Clear or WebRunnerStepKind.Keyboard or
        WebRunnerStepKind.Hover or WebRunnerStepKind.DoubleClick or WebRunnerStepKind.WaitForSelector or
        WebRunnerStepKind.WaitForLoadState;

    public static void Validate(WebRunnerStep step)
    {
        if (!IsSupported(step.Kind)) throw Invalid();
        if (step.TimeoutMilliseconds is < 100 or > 120000) throw Invalid();
        if (step.Kind != WebRunnerStepKind.WaitForLoadState &&
            (string.IsNullOrWhiteSpace(step.Selector) || step.Selector.Length > 2000))
            throw Invalid();
        if (step.Kind == WebRunnerStepKind.Keyboard && (step.Value is null || !Keys.Contains(step.Value)))
            throw Invalid();
        if (step.Kind == WebRunnerStepKind.WaitForSelector && !SelectorStateAllowed(step.WaitState ?? "visible"))
            throw Invalid();
        if (step.Kind == WebRunnerStepKind.WaitForLoadState && !LoadStateAllowed(step.WaitState ?? "domcontentloaded"))
            throw Invalid();
        if (step.Kind is not (WebRunnerStepKind.WaitForSelector or WebRunnerStepKind.WaitForLoadState) &&
            step.WaitState is not null)
            throw Invalid();
    }

    public static WebRunnerStep? FromWorkflowInputs(string actionType, JsonElement inputs)
    {
        var kind = actionType switch
        {
            "browser.scroll" => WebRunnerStepKind.ScrollIntoView,
            "browser.clear" => WebRunnerStepKind.Clear,
            "browser.keyboard" => WebRunnerStepKind.Keyboard,
            "browser.hover" => WebRunnerStepKind.Hover,
            "browser.double-click" => WebRunnerStepKind.DoubleClick,
            "browser.wait" or "browser.wait-state" => WebRunnerStepKind.WaitForSelector,
            "browser.wait-load" => WebRunnerStepKind.WaitForLoadState,
            _ => (WebRunnerStepKind?)null
        };
        if (!kind.HasValue) return null;
        var step = new WebRunnerStep("workflow", kind.Value,
            Selector: kind == WebRunnerStepKind.WaitForLoadState ? null : Text(inputs, "selector", true),
            Value: kind == WebRunnerStepKind.Keyboard ? Text(inputs, "key", true) : null,
            WaitState: actionType == "browser.wait" ? null : Text(inputs, "state", actionType == "browser.wait-state"));
        Validate(step);
        return step;
    }

    public static void ValidatePublicationChoices(string actionType, JsonElement node)
    {
        var name = actionType == "browser.keyboard" ? "key" :
            actionType is "browser.wait-state" or "browser.wait-load" ? "state" : null;
        if (name is null || !node.TryGetProperty(name, out var value)) return;
        if (value.ValueKind == JsonValueKind.Object && value.TryGetProperty("$ref", out _)) return;
        if (value.ValueKind == JsonValueKind.String && value.GetString()!.StartsWith("{{", StringComparison.Ordinal)) return;
        var text = value.ValueKind == JsonValueKind.String ? value.GetString() : null;
        var valid = actionType switch
        {
            "browser.keyboard" => text is not null && Keys.Contains(text),
            "browser.wait-state" => text is not null && SelectorStateAllowed(text),
            _ => text is not null && LoadStateAllowed(text)
        };
        if (!valid)
            throw new ArtimationValidationException("artimation.workflow.browser.interaction_invalid",
                "Browser key or wait state is outside the governed action contract.");
    }

    private static bool SelectorStateAllowed(string state) => state is "attached" or "detached" or "visible" or "hidden";
    private static bool LoadStateAllowed(string state) => state is "domcontentloaded" or "load";
    private static string? Text(JsonElement inputs, string name, bool required)
    {
        if (!inputs.TryGetProperty(name, out var value))
        {
            if (required) throw Invalid();
            return null;
        }
        if (value.ValueKind != JsonValueKind.String) throw Invalid();
        return value.GetString();
    }
    private static WebRunnerValidationException Invalid() =>
        new("Browser interaction inputs are outside the governed action contract.");
}
