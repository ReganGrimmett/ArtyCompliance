using System.Text.Json;
using System.Text.Json.Nodes;
using Arty.Application.Artimation.Evidence;
using Arty.Application.Artimation.Web;

namespace Arty.Application.Artimation.Workflow;

internal sealed class ArtimationSchedulingValues
{
    private readonly Dictionary<string, JsonElement> _values;
    private readonly HashSet<string> _writes = new(StringComparer.Ordinal);
    internal ArtimationSchedulingValues() =>
        _values = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
    private ArtimationSchedulingValues(Dictionary<string, JsonElement> values) => _values = values;
    internal ArtimationSchedulingValues Copy() => new(new Dictionary<string, JsonElement>(_values, StringComparer.Ordinal));

    internal void Set(string path, JsonElement value)
    {
        _values[path] = value.Clone();
        if (path.StartsWith("outputs.", StringComparison.Ordinal)) _writes.Add(path);
    }

    internal void ClearLast()
    {
        _values.Remove("outputs.last");
        _writes.Remove("outputs.last");
    }

    internal JsonElement Resolve(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || path.Length > 512 || path.Contains("..", StringComparison.Ordinal))
            throw ArtimationSchedulingErrors.Invalid("reference.invalid", "A bounded scoped reference is required.");
        var root = _values.Keys.Where(key => path == key || path.StartsWith(key + ".", StringComparison.Ordinal))
            .OrderByDescending(key => key.Length).FirstOrDefault();
        if (root is null) throw Missing();
        var result = _values[root];
        if (root == path) return result.Clone();
        foreach (var segment in path[(root.Length + 1)..].Split('.'))
        {
            if (result.ValueKind != JsonValueKind.Object || !result.TryGetProperty(segment, out result))
                throw Missing();
        }
        return result.Clone();

        static ArtimationValidationException Missing() => ArtimationSchedulingErrors.Invalid(
            "reference.missing", "A workflow reference is unavailable in the current branch/iteration scope.");
    }

    internal JsonElement Bind(JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Object && value.TryGetProperty("$ref", out var reference))
        {
            if (value.EnumerateObject().Count() != 1 || reference.ValueKind != JsonValueKind.String)
                throw ArtimationSchedulingErrors.Invalid("reference.invalid", "A reference object must contain only $ref.");
            return Resolve(reference.GetString()!);
        }
        if (value.ValueKind == JsonValueKind.String)
        {
            var text = value.GetString()!;
            if (text.StartsWith("{{", StringComparison.Ordinal) && text.EndsWith("}}", StringComparison.Ordinal))
                return Resolve(text[2..^2].Trim());
            if (text.Contains("{{", StringComparison.Ordinal) || text.Contains("}}", StringComparison.Ordinal))
                throw ArtimationSchedulingErrors.Invalid("reference.interpolation",
                    "Use a whole-value typed reference; implicit string interpolation is not permitted.");
        }
        return value.Clone();
    }

    internal void Merge(ArtimationSchedulingValues other)
    {
        foreach (var path in other._writes) Set(path, other._values[path]);
    }

    internal void MergeParallel(IEnumerable<ArtimationSchedulingValues> branches)
    {
        var written = new HashSet<string>(StringComparer.Ordinal);
        foreach (var branch in branches)
        {
            foreach (var path in branch._writes.Where(value => value != "outputs.last"))
            {
                if (!written.Add(path))
                    throw ArtimationSchedulingErrors.Invalid("parallel.output_collision",
                        "Independent parallel branches cannot write the same output namespace.");
                Set(path, branch._values[path]);
            }
        }
    }

    internal static ArtimationSchedulingValues Initial(
        ArtimationExecutablePlan plan, string json, int maximumBytes)
    {
        var canonical = ArtimationInvocationRules.CanonicalObject(json, maximumBytes);
        using var document = JsonDocument.Parse(canonical);
        var declared = plan.Variables.ToDictionary(value => value.Name, StringComparer.Ordinal);
        if (document.RootElement.EnumerateObject().Any(value => !declared.ContainsKey(value.Name)))
            throw ArtimationSchedulingErrors.Invalid("variable.unknown", "Undeclared execution variable supplied.");
        var result = new ArtimationSchedulingValues();
        foreach (var variable in plan.Variables)
        {
            JsonElement value;
            if (document.RootElement.TryGetProperty(variable.Name, out var supplied)) value = supplied.Clone();
            else if (variable.DefaultValueJson is not null)
            {
                using var defaultDocument = JsonDocument.Parse(variable.DefaultValueJson);
                value = defaultDocument.RootElement.Clone();
            }
            else value = JsonSerializer.SerializeToElement<object?>(null);

            if (variable.IsRequired && value.ValueKind == JsonValueKind.Null)
                throw ArtimationSchedulingErrors.Invalid("variable.required", "A required execution variable is missing.");
            if (value.ValueKind != JsonValueKind.Null && !MatchesType(value, variable.Type))
                throw ArtimationSchedulingErrors.Invalid("variable.type", "Execution variable type does not match its declaration.");
            result.Set("variables." + variable.Name, value);
        }
        return result;
    }

    internal static bool MatchesType(JsonElement value, string type) => type switch
    {
        "string" => value.ValueKind == JsonValueKind.String,
        "boolean" => value.ValueKind is JsonValueKind.True or JsonValueKind.False,
        "integer" => value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out _),
        "number" => value.ValueKind == JsonValueKind.Number && value.TryGetDecimal(out _),
        "json" => value.ValueKind != JsonValueKind.Undefined,
        // Binary/table evidence needs target-storage manifest integration, not JSON masquerading as a file.
        _ => false
    };

    // Shape validation only: the target-owned journal independently proves the
    // exact authenticated receipt before storing a successful observation.
    // Binary values remain prohibited as untrusted initial execution variables.
    internal static bool MatchesEvidenceReceipt(JsonElement value, string type, string? inputsJson = null)
    {
        if (value.ValueKind != JsonValueKind.Object ||
            !value.TryGetProperty("stageId", out var stage) || stage.ValueKind != JsonValueKind.String ||
            !stage.TryGetGuid(out var stageId) || stageId == Guid.Empty ||
            !value.TryGetProperty("receiptFingerprint", out var fingerprint) || fingerprint.ValueKind != JsonValueKind.String ||
            !ArtimationInvocationOutputRules.IsCanonicalHash(fingerprint.GetString()))
            return false;
        if (type == "table")
        {
            try
            {
                using var inputs = JsonDocument.Parse(inputsJson ?? """{"selector":"table","outputKey":"table"}""");
                var definition = WebRunnerTableRules.FromWorkflowInputs(inputs.RootElement);
                var captured = JsonNode.Parse(value.GetRawText())!.AsObject();
                captured.Remove("stageId"); captured.Remove("receiptFingerprint");
                _ = WebRunnerTableRules.ValidateCapturedJson(captured.ToJsonString(), definition);
                return true;
            }
            catch (Exception error) when (error is JsonException or InvalidOperationException or
                WebRunnerValidationException or WebRunnerOutputValidationException) { return false; }
        }
        if (type is not ("file" or "screenshot") ||
            !value.TryGetProperty("fileName", out var name) || name.ValueKind != JsonValueKind.String ||
            string.IsNullOrWhiteSpace(name.GetString()) || name.GetString()!.Length > 260 ||
            !value.TryGetProperty("contentType", out var contentType) || contentType.ValueKind != JsonValueKind.String ||
            string.IsNullOrWhiteSpace(contentType.GetString()) || contentType.GetString()!.Length > 256 ||
            !value.TryGetProperty("bytes", out var bytes) || bytes.ValueKind != JsonValueKind.Number ||
            !bytes.TryGetInt64(out var count) || count is < 1 or > 104857600 ||
            !value.TryGetProperty("sha256", out var hash) || hash.ValueKind != JsonValueKind.String ||
            !ArtimationInvocationOutputRules.IsCanonicalHash(hash.GetString()))
            return false;
        return type != "screenshot" || contentType.GetString() == "image/png" &&
            name.GetString()!.EndsWith(".png", StringComparison.Ordinal);
    }
    internal static bool Equivalent(JsonElement a, JsonElement b) =>
        ArtimationFingerprint.CanonicalizeJson(a.GetRawText()) ==
        ArtimationFingerprint.CanonicalizeJson(b.GetRawText());

    internal static string InputJson(
        JsonElement configuration,
        ArtimationWorkflowActionDescriptor descriptor,
        ArtimationSchedulingValues values,
        int maximumBytes)
    {
        var inputs = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var input in descriptor.Inputs)
        {
            if (!configuration.TryGetProperty(input.Name, out var source))
            {
                if (input.Required)
                    throw ArtimationSchedulingErrors.Invalid("input.required", "A required action input is missing.");
                continue;
            }
            var value = descriptor.ActionType == "script.powershell" && input.Name == "parameters"
                ? JsonSerializer.SerializeToElement(source.EnumerateObject().ToDictionary(
                    parameter => parameter.Name,
                    parameter => values.Bind(parameter.Value),
                    StringComparer.Ordinal))
                : values.Bind(source);
            if (value.ValueKind == JsonValueKind.Null)
            {
                if (input.Required)
                    throw ArtimationSchedulingErrors.Invalid("input.required", "A required action input resolved to null.");
                inputs.Add(input.Name, value); continue;
            }
            if (!MatchesType(value, input.ValueType))
                throw ArtimationSchedulingErrors.Invalid("input.type", "A bound action input has the wrong type.");
            if (value.ValueKind == JsonValueKind.String &&
                ((input.Required && string.IsNullOrWhiteSpace(value.GetString())) ||
                 (input.MaximumLength.HasValue && value.GetString()!.Length > input.MaximumLength.Value)))
                throw ArtimationSchedulingErrors.Invalid("input.limit", "Bound text input is empty or exceeds its limit.");
            if (value.ValueKind == JsonValueKind.String && input.Options is { Count: > 0 } &&
                !input.Options.Contains(value.GetString()!, StringComparer.Ordinal))
                throw ArtimationSchedulingErrors.Invalid("input.option", "A bound action input is not an allowed choice.");
            if (input.ValueType == "integer")
            {
                var number = value.GetInt64();
                if ((input.MinimumInteger.HasValue && number < input.MinimumInteger.Value) ||
                    (input.MaximumInteger.HasValue && number > input.MaximumInteger.Value))
                    throw ArtimationSchedulingErrors.Invalid("input.limit", "Bound integer input is outside its limits.");
            }
            inputs.Add(input.Name, value);
        }
        var json = ArtimationInvocationRules.CanonicalObject(JsonSerializer.Serialize(inputs), maximumBytes);
        if (descriptor.ActionType == "browser.download") _ = WebRunnerDownloadRules.ParseInputs(json);
        using (var bound = JsonDocument.Parse(json))
            ArtimationSemanticBrowserRules.ValidateBoundInputs(descriptor, bound.RootElement);
        return json;
    }
}
