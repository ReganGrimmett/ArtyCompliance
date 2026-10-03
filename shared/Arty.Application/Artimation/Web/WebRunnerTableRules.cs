using System.Text;
using System.Text.Json;

namespace Arty.Application.Artimation.Web;

public sealed class WebRunnerOutputValidationException : Exception
{
    public WebRunnerOutputValidationException() : base("Captured browser output violates its governed shape or size contract.") { }
}

public static class WebRunnerTableRules
{
    public const int MaximumRows = 1000;
    public const int MaximumColumns = 50;
    public const int MaximumCellCharacters = 8192;
    public const int MaximumOutputBytes = 60000;

    public static void ValidateDefinition(WebRunnerStep step)
    {
        if (step.Kind != WebRunnerStepKind.ExtractTable ||
            string.IsNullOrWhiteSpace(step.Selector) || step.Selector.Length > 2000 ||
            (step.MaximumRows ?? MaximumRows) is < 1 or > MaximumRows ||
            (step.MaximumColumns ?? MaximumColumns) is < 1 or > MaximumColumns ||
            (step.MaximumOutputBytes ?? MaximumOutputBytes) is < 256 or > MaximumOutputBytes)
            throw new WebRunnerValidationException("Table extraction inputs violate their governed bounds.");
    }

    public static WebRunnerStep FromWorkflowInputs(JsonElement inputs)
    {
        if (!inputs.TryGetProperty("selector", out var selector) || selector.ValueKind != JsonValueKind.String)
            throw new WebRunnerValidationException("Table extraction requires a bounded selector.");
        if (!inputs.TryGetProperty("outputKey", out var outputKey) || outputKey.ValueKind != JsonValueKind.String ||
            string.IsNullOrWhiteSpace(outputKey.GetString()) || outputKey.GetString()!.Length > 128)
            throw new WebRunnerValidationException("Table extraction requires a bounded output key.");
        var step = new WebRunnerStep("table", WebRunnerStepKind.ExtractTable, Selector: selector.GetString(), OutputKey: outputKey.GetString(),
            MaximumRows: Integer(inputs, "maxRows"), MaximumColumns: Integer(inputs, "maxColumns"),
            MaximumOutputBytes: Integer(inputs, "maxBytes"));
        ValidateDefinition(step);
        return step;
    }

    public static string ValidateCapturedJson(string json, WebRunnerStep step)
    {
        ValidateDefinition(step);
        var maxBytes = step.MaximumOutputBytes ?? MaximumOutputBytes;
        if (string.IsNullOrWhiteSpace(json) || json.Length > maxBytes || Encoding.UTF8.GetByteCount(json) > maxBytes)
            throw new WebRunnerOutputValidationException();
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                root.EnumerateObject().Count() != 2 ||
                !root.TryGetProperty("columns", out var columns) || columns.ValueKind != JsonValueKind.Array ||
                !root.TryGetProperty("rows", out var rows) || rows.ValueKind != JsonValueKind.Array ||
                columns.GetArrayLength() is < 1 || columns.GetArrayLength() > (step.MaximumColumns ?? MaximumColumns) ||
                rows.GetArrayLength() > (step.MaximumRows ?? MaximumRows))
                throw new WebRunnerOutputValidationException();
            foreach (var header in columns.EnumerateArray()) Cell(header);
            foreach (var row in rows.EnumerateArray())
            {
                if (row.ValueKind != JsonValueKind.Array || row.GetArrayLength() != columns.GetArrayLength())
                    throw new WebRunnerOutputValidationException();
                foreach (var cell in row.EnumerateArray()) Cell(cell);
            }
            var canonical = ArtimationFingerprint.CanonicalizeJson(json);
            if (Encoding.UTF8.GetByteCount(canonical) > maxBytes) throw new WebRunnerOutputValidationException();
            return canonical;
        }
        catch (JsonException) { throw new WebRunnerOutputValidationException(); }

        static void Cell(JsonElement cell)
        {
            if (cell.ValueKind != JsonValueKind.String || cell.GetString()!.Length > MaximumCellCharacters)
                throw new WebRunnerOutputValidationException();
        }
    }

    private static int? Integer(JsonElement inputs, string name)
    {
        if (!inputs.TryGetProperty(name, out var value) || value.ValueKind == JsonValueKind.Null) return null;
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var result))
            throw new WebRunnerValidationException("Table extraction requires bounded integer limits.");
        return result;
    }
}
