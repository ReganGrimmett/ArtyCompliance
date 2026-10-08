using System.Text.Json;

namespace Arty.Application.Artimation.Workflow;

public sealed record ArtimationConditionalAccessNavigationIntent(
    string PolicyName,
    string Section,
    string? Condition,
    string? View)
{
    public string Summary =>
        string.Join(" → ", new[] { PolicyName, Section, Condition, View }
            .Where(value => !string.IsNullOrWhiteSpace(value)));
}

/// <summary>
/// Canonical, versioned Conditional Access navigation choices. The Recipe stores
/// business intent; Microsoft portal locators remain runner implementation detail.
/// </summary>
public static class ArtimationConditionalAccessNavigationRules
{
    public const string ActionType = "browser.conditional-access.open-setting";
    public const int GuidedVersion = 2;

    public static IReadOnlyList<string> Sections { get; } =
        ["Users", "Target resources", "Network", "Conditions", "Grant", "Session"];

    public static IReadOnlyList<string> Conditions { get; } =
        ["Device platforms", "Locations", "Client apps", "Filter for devices", "Authentication flows"];

    public static IReadOnlyList<string> Views { get; } = ["Include", "Exclude"];

    public static IReadOnlySet<string> SectionsWithView { get; } =
        new HashSet<string>(["Users", "Target resources", "Network"], StringComparer.Ordinal);

    public static IReadOnlySet<string> ConditionsWithView { get; } =
        new HashSet<string>(["Device platforms", "Locations"], StringComparer.Ordinal);

    public static ArtimationConditionalAccessNavigationIntent Parse(JsonElement node)
    {
        var policyName = RequiredText(node, "policyName", 200);
        var section = Choice(node, "section", Sections, required: true)!;
        var condition = Choice(node, "condition", Conditions, required: section == "Conditions");
        var viewRequired = SectionsWithView.Contains(section) ||
            section == "Conditions" && condition is not null && ConditionsWithView.Contains(condition);
        var view = Choice(node, "view", Views, required: viewRequired);

        if (section != "Conditions" && condition is not null)
            throw Invalid("Condition is available only when Section is Conditions.");
        if (!viewRequired && view is not null)
            throw Invalid("View is available only for Users, Target resources, Network, Device platforms, or Locations.");

        return new(policyName, section, condition, view);
    }

    private static string RequiredText(JsonElement node, string name, int maximumLength)
    {
        if (!node.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.String ||
            string.IsNullOrWhiteSpace(value.GetString()) || value.GetString()!.Trim().Length > maximumLength)
            throw Invalid($"{Display(name)} is required and must be {maximumLength} characters or fewer.");
        return value.GetString()!.Trim();
    }

    private static string? Choice(
        JsonElement node,
        string name,
        IReadOnlyList<string> allowed,
        bool required)
    {
        if (!node.TryGetProperty(name, out var value) || value.ValueKind == JsonValueKind.Null ||
            value.ValueKind == JsonValueKind.String && string.IsNullOrWhiteSpace(value.GetString()))
        {
            if (required) throw Invalid($"{Display(name)} is required for this Conditional Access selection.");
            return null;
        }

        if (value.ValueKind != JsonValueKind.String ||
            !allowed.Contains(value.GetString()!, StringComparer.Ordinal))
            throw Invalid($"{Display(name)} is not a supported Conditional Access selection.");
        return value.GetString();
    }

    private static string Display(string value) => value switch
    {
        "policyName" => "Policy name",
        "section" => "Section",
        "condition" => "Condition",
        "view" => "View",
        _ => value
    };

    private static ArtimationValidationException Invalid(string message) =>
        new("artimation.workflow.conditional_access.invalid", message);
}
