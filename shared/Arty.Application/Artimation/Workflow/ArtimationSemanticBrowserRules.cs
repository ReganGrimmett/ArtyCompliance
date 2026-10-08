using System.Text.Json;

namespace Arty.Application.Artimation.Workflow;

/// <summary>
/// Validates the boundary between human-readable browser intent and the
/// immutable runtime contract. Locator mechanics never enter semantic Recipes.
/// </summary>
public static class ArtimationSemanticBrowserRules
{
    private static readonly IReadOnlySet<string> TechnicalFields =
        new HashSet<string>(["selector", "frameSelector", "contextSelectors", "xpath", "locator"], StringComparer.Ordinal);

    public static void ValidatePublication(ArtimationWorkflowActionDescriptor descriptor, JsonElement node)
    {
        if (!ArtimationWorkflowActionCatalog.IsSemanticBrowserAction(descriptor.ActionType, descriptor.Version))
            return;

        if (node.EnumerateObject().Any(property => TechnicalFields.Contains(property.Name)))
            throw Invalid("Semantic browser steps cannot contain authored locator fields.");

        ValidateDestination(descriptor, node);
        if (descriptor.ActionType == "browser.screenshot" &&
            node.TryGetProperty("captureMode", out var mode) && !IsReference(mode))
            ValidateScreenshotArea(node, mode);
    }

    public static void ValidateBoundInputs(ArtimationWorkflowActionDescriptor descriptor, JsonElement inputs)
    {
        if (!ArtimationWorkflowActionCatalog.IsSemanticBrowserAction(descriptor.ActionType, descriptor.Version))
            return;

        if (inputs.EnumerateObject().Any(property => TechnicalFields.Contains(property.Name)))
            throw Invalid("Semantic browser inputs contain an invalid technical field.");

        ValidateDestination(descriptor, inputs);
        if (descriptor.ActionType == "browser.screenshot")
            ValidateScreenshotArea(inputs, inputs.GetProperty("captureMode"));
    }

    private static void ValidateDestination(ArtimationWorkflowActionDescriptor descriptor, JsonElement source)
    {
        if (descriptor.ActionType is not ("browser.navigate" or "browser.authenticate-microsoft") ||
            !source.TryGetProperty("destination", out var destination) || IsReference(destination))
            return;

        if (destination.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(destination.GetString()))
            throw Invalid("Enter a destination ARTY can open.");

        var value = destination.GetString()!.Trim();
        if (descriptor.ActionType == "browser.navigate" &&
            (string.Equals(value, "Microsoft Entra", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(value, "Microsoft Entra admin center", StringComparison.OrdinalIgnoreCase)))
            return;

        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps ||
            !string.IsNullOrEmpty(uri.UserInfo))
            throw Invalid("Enter an approved HTTPS destination without embedded credentials.");

        if (descriptor.ActionType == "browser.authenticate-microsoft" &&
            !string.Equals(uri.Host, "entra.microsoft.com", StringComparison.OrdinalIgnoreCase))
            throw Invalid("Microsoft sign-in must open an approved Microsoft Entra destination.");
    }

    private static void ValidateScreenshotArea(JsonElement source, JsonElement mode)
    {
        if (mode.ValueKind != JsonValueKind.String)
            throw Invalid("Screenshot capture choice is invalid.");

        var named = string.Equals(mode.GetString(), "Named area", StringComparison.Ordinal);
        var hasArea = source.TryGetProperty("area", out var area) && area.ValueKind == JsonValueKind.String &&
            !string.IsNullOrWhiteSpace(area.GetString());
        if (named != hasArea && (named || hasArea))
            throw Invalid("Choose Named area and enter its visible name, or leave the area empty for a page capture.");
    }

    private static bool IsReference(JsonElement value) =>
        value.ValueKind == JsonValueKind.Object && value.TryGetProperty("$ref", out _) ||
        value.ValueKind == JsonValueKind.String && value.GetString()!.StartsWith("{{", StringComparison.Ordinal);

    private static ArtimationValidationException Invalid(string message) =>
        new("artimation.workflow.browser.semantic_invalid", message);
}
