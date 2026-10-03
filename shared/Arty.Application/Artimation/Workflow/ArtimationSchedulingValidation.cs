using System.Text.Json;
using System.Text.RegularExpressions;

namespace Arty.Application.Artimation.Workflow;

/// <summary>
/// Version 1 in-memory validators. File, CSV, browser-state and evidence-manifest
/// validators are deliberately not impersonated by JSON-only predicates.
/// </summary>
internal static class ArtimationSchedulingValidation
{
    private static readonly HashSet<string> Supported = new(new[]
    {
        "output.exists", "output.nonempty", "numeric.range", "text.contains",
        "text.excludes", "text.regex", "json.property-exists", "expression.boolean"
    }, StringComparer.Ordinal);

    internal static void ValidateDefinition(JsonElement definition)
    {
        if (definition.ValueKind != JsonValueKind.Object ||
            !definition.TryGetProperty("validatorVersion", out var version) ||
            version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out var v) || v != 1 ||
            !definition.TryGetProperty("validator", out var kind) || kind.ValueKind != JsonValueKind.String ||
            !Supported.Contains(kind.GetString()!))
            throw Error("An explicit supported validator and validatorVersion 1 are required.");
        var name = kind.GetString()!;
        if (name == "expression.boolean")
            ArtimationBoundedExpression.Validate(ArtimationSchedulingModel.Text(definition, "expression"));
        else
            ArtimationBoundedExpression.Validate(Source(definition));

        if (name is "text.contains" or "text.excludes")
            _ = ArtimationSchedulingModel.Text(definition, "text");
        if (name == "json.property-exists")
        {
            var property = ArtimationSchedulingModel.Text(definition, "property");
            if (string.IsNullOrEmpty(property) || property.Length > 256) throw Error("Invalid JSON property name.");
        }
        if (name == "text.regex")
        {
            var pattern = ArtimationSchedulingModel.Text(definition, "pattern");
            if (pattern.Length > 512) throw Error("Regex exceeds 512 characters.");
            try { _ = new Regex(pattern, RegexOptions.CultureInvariant | RegexOptions.NonBacktracking,
                TimeSpan.FromMilliseconds(100)); }
            catch (ArgumentException) { throw Error("Regex is invalid or outside the non-backtracking subset."); }
            catch (NotSupportedException) { throw Error("Regex uses unsupported backtracking constructs."); }
        }
        if (name == "numeric.range")
        {
            if (!definition.TryGetProperty("minimum", out var min) || min.ValueKind != JsonValueKind.Number || !min.TryGetDecimal(out var lower) ||
                !definition.TryGetProperty("maximum", out var max) || max.ValueKind != JsonValueKind.Number || !max.TryGetDecimal(out var upper) ||
                lower > upper) throw Error("A bounded numeric interval is required.");
        }
    }

    internal static bool Accept(JsonElement definition, ArtimationSchedulingValues scope)
    {
        ValidateDefinition(definition);
        var validator = ArtimationSchedulingModel.Text(definition, "validator");
        if (validator == "expression.boolean")
            return ArtimationBoundedExpression.Boolean(ArtimationBoundedExpression.Evaluate(
                ArtimationSchedulingModel.Text(definition, "expression"), scope.Resolve));
        JsonElement value;
        try { value = ArtimationBoundedExpression.Evaluate(Source(definition), scope.Resolve); }
        catch (ArtimationValidationException ex) when (ex.Code == "artimation.schedule.reference.missing")
        { return false; }
        return validator switch
        {
            "output.exists" => value.ValueKind != JsonValueKind.Null,
            "output.nonempty" => value.ValueKind switch
            {
                JsonValueKind.Null => false,
                JsonValueKind.String => !string.IsNullOrWhiteSpace(value.GetString()),
                JsonValueKind.Array => value.GetArrayLength() > 0,
                JsonValueKind.Object => value.EnumerateObject().Any(),
                _ => true
            },
            "numeric.range" => value.ValueKind == JsonValueKind.Number && value.TryGetDecimal(out var number) &&
                number >= definition.GetProperty("minimum").GetDecimal() &&
                number <= definition.GetProperty("maximum").GetDecimal(),
            "json.property-exists" => value.ValueKind == JsonValueKind.Object &&
                value.TryGetProperty(ArtimationSchedulingModel.Text(definition, "property"), out _),
            "text.contains" => value.ValueKind == JsonValueKind.String &&
                value.GetString()!.Contains(ArtimationSchedulingModel.Text(definition, "text"), StringComparison.Ordinal),
            "text.excludes" => value.ValueKind == JsonValueKind.String &&
                !value.GetString()!.Contains(ArtimationSchedulingModel.Text(definition, "text"), StringComparison.Ordinal),
            "text.regex" => value.ValueKind == JsonValueKind.String && Match(definition, value.GetString()!),
            _ => throw Error("Unsupported validator.")
        };
    }

    private static bool Match(JsonElement definition, string text)
    {
        if (text.Length > 65536) throw Error("Regex input exceeds its bounded length.");
        try { return Regex.IsMatch(text, ArtimationSchedulingModel.Text(definition, "pattern"),
            RegexOptions.CultureInvariant | RegexOptions.NonBacktracking, TimeSpan.FromMilliseconds(100)); }
        catch (RegexMatchTimeoutException) { throw Error("Regex validation exceeded its execution budget."); }
    }

    private static string Source(JsonElement definition)
    {
        var source = ArtimationSchedulingModel.Text(definition, "source");
        if (source.StartsWith("{{", StringComparison.Ordinal) && source.EndsWith("}}", StringComparison.Ordinal))
            source = source[2..^2].Trim();
        return source;
    }
    private static ArtimationValidationException Error(string message) =>
        ArtimationSchedulingErrors.Invalid("validator.invalid", message);
}
