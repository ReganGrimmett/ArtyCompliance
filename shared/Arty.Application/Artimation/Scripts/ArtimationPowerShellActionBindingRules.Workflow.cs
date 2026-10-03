using System.Text.Json;

namespace Arty.Application.Artimation.Scripts;

public static partial class ArtimationPowerShellActionBindingRules
{
    /// <summary>Version authority is literal and immutable; only parameter values may be references.</summary>
    public static ArtimationPowerShellActionInputs ParseWorkflowNode(JsonElement node)
    {
        var inputs = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var name in RootProperties)
        {
            if (!node.TryGetProperty(name, out var value))
                throw Validation("artimation.script.workflow.input_required",
                    "Governed PowerShell actions require pinned Script identities and a parameters object.");
            inputs.Add(name, value.Clone());
        }

        var parsed = Parse(JsonSerializer.Serialize(inputs));
        foreach (var valueJson in parsed.ParameterValueJsonByName.Values)
        {
            using var value = JsonDocument.Parse(valueJson);
            _ = IsWorkflowReference(value.RootElement);
        }
        return parsed;
    }

    public static void ValidateWorkflowParameters(
        ArtimationPowerShellActionInputs inputs,
        IReadOnlyList<ArtimationScriptParameterDefinition> definitions) =>
        _ = BindParametersCore(inputs, definitions, allowWorkflowReferences: true);

    public static bool IsWorkflowReference(JsonElement value)
    {
        string? path = null;
        if (value.ValueKind == JsonValueKind.Object && value.TryGetProperty("$ref", out var reference))
        {
            if (value.EnumerateObject().Count() != 1 || reference.ValueKind != JsonValueKind.String)
                throw InvalidReference();
            path = reference.GetString();
        }
        else if (value.ValueKind == JsonValueKind.String)
        {
            var text = value.GetString()!;
            if (text.Contains("{{", StringComparison.Ordinal) || text.Contains("}}", StringComparison.Ordinal))
            {
                if (!text.StartsWith("{{", StringComparison.Ordinal) || !text.EndsWith("}}", StringComparison.Ordinal))
                    throw InvalidReference();
                path = text[2..^2].Trim();
            }
        }
        if (path is null) return false;
        if (path.Length > 512 || path.Contains("..", StringComparison.Ordinal) ||
            !(path.StartsWith("variables.", StringComparison.Ordinal) ||
              path.StartsWith("outputs.", StringComparison.Ordinal) ||
              path.StartsWith("locals.", StringComparison.Ordinal)))
            throw InvalidReference();
        return true;

        static ArtimationValidationException InvalidReference() =>
            Validation("artimation.script.workflow.reference_invalid",
                "A Script parameter reference must be a complete bounded workflow reference.");
    }
}
