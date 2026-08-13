using System.Globalization;
using System.Net.Mail;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Arty.Application.Definitions;

public static class CustomFieldValueValidator
{
    public static SchemaValidationResult Validate(
        SharedDefinitionSchema schema,
        IReadOnlyDictionary<string, JsonElement> values,
        bool rejectUnknownFields = true,
        bool allowReadOnlyValues = false)
    {
        ArgumentNullException.ThrowIfNull(
            schema);

        ArgumentNullException.ThrowIfNull(
            values);

        var schemaResult =
            SharedDefinitionSchemaValidator
                .Validate(schema);

        if (!schemaResult.IsValid)
        {
            return schemaResult;
        }

        var errors =
            new List<SchemaValidationError>();

        var fieldsByKey =
            schema.Fields.ToDictionary(
                x => x.Key,
                StringComparer.Ordinal);

        if (rejectUnknownFields)
        {
            foreach (var key in values.Keys)
            {
                if (!fieldsByKey.ContainsKey(
                        key))
                {
                    errors.Add(
                        new SchemaValidationError(
                            "value.field.unknown",
                            $"$.values.{key}",
                            $"Field '{key}' is not defined by schema version {schema.VersionNumber}."));
                }
            }
        }

        foreach (var field in schema.Fields)
        {
            var hasValue =
                values.TryGetValue(
                    field.Key,
                    out var value);

            if (!field.IsActive)
            {
                if (hasValue)
                {
                    errors.Add(
                        new SchemaValidationError(
                            "value.field.inactive",
                            $"$.values.{field.Key}",
                            $"Field '{field.Key}' is inactive."));
                }

                continue;
            }

            if (!hasValue)
            {
                if (field.IsRequired)
                {
                    errors.Add(
                        new SchemaValidationError(
                            "value.required",
                            $"$.values.{field.Key}",
                            $"Field '{field.Key}' is required."));
                }

                continue;
            }

            if (field.IsReadOnly &&
                !allowReadOnlyValues)
            {
                errors.Add(
                    new SchemaValidationError(
                        "value.read_only",
                        $"$.values.{field.Key}",
                        $"Field '{field.Key}' is read only."));

                continue;
            }

            foreach (
                var error
                in ValidateSingleValue(
                    field,
                    value,
                    $"$.values.{field.Key}"))
            {
                errors.Add(error);
            }
        }

        return
            SchemaValidationResult.FromErrors(
                errors);
    }

    internal static IEnumerable<SchemaValidationError>
        ValidateSingleValue(
            SharedFieldDefinition field,
            JsonElement value,
            string path)
    {
        if (value.ValueKind ==
            JsonValueKind.Null)
        {
            if (field.IsRequired)
            {
                yield return
                    new SchemaValidationError(
                        "value.required",
                        path,
                        $"Field '{field.Key}' cannot be null.");
            }

            yield break;
        }

        switch (field.DataType)
        {
            case FieldDataTypes.Text:
            case FieldDataTypes.LongText:
                foreach (
                    var error
                    in ValidateString(
                        field,
                        value,
                        path))
                {
                    yield return error;
                }

                break;

            case FieldDataTypes.Url:
                foreach (
                    var error
                    in ValidateString(
                        field,
                        value,
                        path))
                {
                    yield return error;
                }

                if (value.ValueKind ==
                    JsonValueKind.String)
                {
                    var text =
                        value.GetString();

                    if (!Uri.TryCreate(
                            text,
                            UriKind.Absolute,
                            out var uri) ||
                        (
                            !string.Equals(
                                uri.Scheme,
                                Uri.UriSchemeHttps,
                                StringComparison.OrdinalIgnoreCase) &&
                            !string.Equals(
                                uri.Scheme,
                                Uri.UriSchemeHttp,
                                StringComparison.OrdinalIgnoreCase)
                        ))
                    {
                        yield return
                            new SchemaValidationError(
                                "value.url.invalid",
                                path,
                                $"Field '{field.Key}' must contain an absolute HTTP or HTTPS URL.");
                    }
                }

                break;

            case FieldDataTypes.Email:
                foreach (
                    var error
                    in ValidateString(
                        field,
                        value,
                        path))
                {
                    yield return error;
                }

                if (value.ValueKind ==
                        JsonValueKind.String &&
                    !MailAddress.TryCreate(
                        value.GetString(),
                        out _))
                {
                    yield return
                        new SchemaValidationError(
                            "value.email.invalid",
                            path,
                            $"Field '{field.Key}' must contain a valid email address.");
                }

                break;

            case FieldDataTypes.Integer:
                if (value.ValueKind !=
                        JsonValueKind.Number ||
                    !value.TryGetInt64(
                        out var integerValue))
                {
                    yield return
                        InvalidType(
                            field,
                            path,
                            "integer");

                    break;
                }

                foreach (
                    var error
                    in ValidateNumericRange(
                        field,
                        integerValue,
                        path))
                {
                    yield return error;
                }

                break;

            case FieldDataTypes.Decimal:
                if (value.ValueKind !=
                        JsonValueKind.Number ||
                    !value.TryGetDecimal(
                        out var decimalValue))
                {
                    yield return
                        InvalidType(
                            field,
                            path,
                            "decimal number");

                    break;
                }

                foreach (
                    var error
                    in ValidateNumericRange(
                        field,
                        decimalValue,
                        path))
                {
                    yield return error;
                }

                break;

            case FieldDataTypes.Boolean:
                if (value.ValueKind !=
                        JsonValueKind.True &&
                    value.ValueKind !=
                        JsonValueKind.False)
                {
                    yield return
                        InvalidType(
                            field,
                            path,
                            "boolean");
                }

                break;

            case FieldDataTypes.Date:
                if (value.ValueKind !=
                        JsonValueKind.String ||
                    !DateOnly.TryParseExact(
                        value.GetString(),
                        "yyyy-MM-dd",
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None,
                        out _))
                {
                    yield return
                        new SchemaValidationError(
                            "value.date.invalid",
                            path,
                            $"Field '{field.Key}' must use yyyy-MM-dd format.");
                }

                break;

            case FieldDataTypes.DateTime:
                if (value.ValueKind !=
                        JsonValueKind.String ||
                    !DateTimeOffset.TryParse(
                        value.GetString(),
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind,
                        out _))
                {
                    yield return
                        new SchemaValidationError(
                            "value.date_time.invalid",
                            path,
                            $"Field '{field.Key}' must contain an ISO 8601 date-time value.");
                }

                break;

            case FieldDataTypes.Guid:
                if (value.ValueKind !=
                        JsonValueKind.String ||
                    !System.Guid.TryParse(
                        value.GetString(),
                        out _))
                {
                    yield return
                        new SchemaValidationError(
                            "value.guid.invalid",
                            path,
                            $"Field '{field.Key}' must contain a GUID.");
                }

                break;

            case FieldDataTypes.SingleSelect:
                if (value.ValueKind !=
                    JsonValueKind.String)
                {
                    yield return
                        InvalidType(
                            field,
                            path,
                            "string");

                    break;
                }

                var selected =
                    value.GetString();

                if (!IsActiveOption(
                        field,
                        selected))
                {
                    yield return
                        new SchemaValidationError(
                            "value.option.invalid",
                            path,
                            $"Value '{selected}' is not an active option for field '{field.Key}'.");
                }

                break;

            case FieldDataTypes.MultiSelect:
                if (value.ValueKind !=
                    JsonValueKind.Array)
                {
                    yield return
                        InvalidType(
                            field,
                            path,
                            "array");

                    break;
                }

                var selectedValues =
                    new HashSet<string>(
                        StringComparer.Ordinal);

                foreach (
                    var selectedValue
                    in value.EnumerateArray())
                {
                    if (selectedValue.ValueKind !=
                        JsonValueKind.String)
                    {
                        yield return
                            new SchemaValidationError(
                                "value.multi_select.item_type",
                                path,
                                $"Field '{field.Key}' must contain only string option values.");

                        continue;
                    }

                    var optionValue =
                        selectedValue.GetString()!;

                    if (!selectedValues.Add(
                            optionValue))
                    {
                        yield return
                            new SchemaValidationError(
                                "value.multi_select.duplicate",
                                path,
                                $"Field '{field.Key}' contains duplicate option '{optionValue}'.");
                    }

                    if (!IsActiveOption(
                            field,
                            optionValue))
                    {
                        yield return
                            new SchemaValidationError(
                                "value.option.invalid",
                                path,
                                $"Value '{optionValue}' is not an active option for field '{field.Key}'.");
                    }
                }

                break;

            case FieldDataTypes.Json:
                break;

            default:
                yield return
                    new SchemaValidationError(
                        "value.data_type.unsupported",
                        path,
                        $"Field '{field.Key}' uses an unsupported data type.");

                break;
        }
    }

    private static IEnumerable<SchemaValidationError>
        ValidateString(
            SharedFieldDefinition field,
            JsonElement value,
            string path)
    {
        if (value.ValueKind !=
            JsonValueKind.String)
        {
            yield return
                InvalidType(
                    field,
                    path,
                    "string");

            yield break;
        }

        var text =
            value.GetString() ??
            string.Empty;

        if (field.MinLength.HasValue &&
            text.Length <
                field.MinLength.Value)
        {
            yield return
                new SchemaValidationError(
                    "value.length.minimum",
                    path,
                    $"Field '{field.Key}' must contain at least {field.MinLength.Value} characters.");
        }

        if (field.MaxLength.HasValue &&
            text.Length >
                field.MaxLength.Value)
        {
            yield return
                new SchemaValidationError(
                    "value.length.maximum",
                    path,
                    $"Field '{field.Key}' may not exceed {field.MaxLength.Value} characters.");
        }

        if (string.IsNullOrWhiteSpace(
                field.Pattern))
        {
            yield break;
        }

        Regex? regex = null;

        try
        {
            regex =
                new Regex(
                    field.Pattern,
                    RegexOptions.CultureInvariant,
                    TimeSpan.FromMilliseconds(100));
        }
        catch (ArgumentException)
        {
        }

        if (regex is null)
        {
            yield return
                new SchemaValidationError(
                    "value.pattern.invalid",
                    path,
                    $"Configured pattern is invalid for field '{field.Key}'.");

            yield break;
        }

        var matched = false;
        var timedOut = false;

        try
        {
            matched =
                regex.IsMatch(text);
        }
        catch (RegexMatchTimeoutException)
        {
            timedOut = true;
        }

        if (timedOut)
        {
            yield return
                new SchemaValidationError(
                    "value.pattern.timeout",
                    path,
                    $"Pattern evaluation timed out for field '{field.Key}'.");

            yield break;
        }

        if (!matched)
        {
            yield return
                new SchemaValidationError(
                    "value.pattern.mismatch",
                    path,
                    $"Field '{field.Key}' does not match the configured pattern.");
        }
    }
    private static IEnumerable<SchemaValidationError>
        ValidateNumericRange(
            SharedFieldDefinition field,
            decimal value,
            string path)
    {
        if (field.Minimum.HasValue &&
            value <
                field.Minimum.Value)
        {
            yield return
                new SchemaValidationError(
                    "value.numeric.minimum",
                    path,
                    $"Field '{field.Key}' must be greater than or equal to {field.Minimum.Value}.");
        }

        if (field.Maximum.HasValue &&
            value >
                field.Maximum.Value)
        {
            yield return
                new SchemaValidationError(
                    "value.numeric.maximum",
                    path,
                    $"Field '{field.Key}' must be less than or equal to {field.Maximum.Value}.");
        }
    }

    private static bool IsActiveOption(
        SharedFieldDefinition field,
        string? value)
    {
        if (value is null)
        {
            return false;
        }

        return
            field.Options?.Any(
                x =>
                    x.IsActive &&
                    string.Equals(
                        x.Value,
                        value,
                        StringComparison.Ordinal)) ==
            true;
    }

    private static SchemaValidationError InvalidType(
        SharedFieldDefinition field,
        string path,
        string expectedType)
    {
        return
            new SchemaValidationError(
                "value.type.invalid",
                path,
                $"Field '{field.Key}' must contain a {expectedType} value.");
    }
}
