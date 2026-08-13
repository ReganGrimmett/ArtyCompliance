using System.Text.Json;
using System.Text.RegularExpressions;

namespace Arty.Application.Definitions;

public static class SharedDefinitionSchemaValidator
{
    public const int MaximumFields = 250;

    private static readonly Regex KeyPattern =
        new(
            "^[a-z][a-z0-9._-]{0,127}$",
            RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(100));

    public static SchemaValidationResult Validate(
        SharedDefinitionSchema schema)
    {
        ArgumentNullException.ThrowIfNull(
            schema);

        var errors =
            new List<SchemaValidationError>();

        ValidateTargetType(
            schema.TargetType,
            errors);

        if (schema.VersionNumber <= 0)
        {
            errors.Add(
                new SchemaValidationError(
                    "schema.version.invalid",
                    "$.versionNumber",
                    "Schema version must be greater than zero."));
        }

        if (schema.Fields is null)
        {
            errors.Add(
                new SchemaValidationError(
                    "schema.fields.required",
                    "$.fields",
                    "Schema fields are required."));

            return
                SchemaValidationResult.FromErrors(
                    errors);
        }

        if (schema.Fields.Count >
            MaximumFields)
        {
            errors.Add(
                new SchemaValidationError(
                    "schema.fields.limit",
                    "$.fields",
                    $"A schema may contain no more than {MaximumFields} fields."));
        }

        var keys =
            new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);

        var logicalFieldIds =
            new HashSet<Guid>();

        for (
            var index = 0;
            index < schema.Fields.Count;
            index++)
        {
            var field =
                schema.Fields[index];

            var path =
                $"$.fields[{index}]";

            ValidateField(
                field,
                path,
                errors);

            if (!string.IsNullOrWhiteSpace(
                    field.Key) &&
                !keys.Add(field.Key))
            {
                errors.Add(
                    new SchemaValidationError(
                        "field.key.duplicate",
                        $"{path}.key",
                        $"Field key '{field.Key}' is duplicated."));
            }

            if (field.LogicalFieldId !=
                    Guid.Empty &&
                !logicalFieldIds.Add(
                    field.LogicalFieldId))
            {
                errors.Add(
                    new SchemaValidationError(
                        "field.logical_id.duplicate",
                        $"{path}.logicalFieldId",
                        $"Logical field ID '{field.LogicalFieldId}' is duplicated."));
            }
        }

        return
            SchemaValidationResult.FromErrors(
                errors);
    }

    internal static bool IsValidKey(
        string? value)
    {
        return
            !string.IsNullOrWhiteSpace(value) &&
            KeyPattern.IsMatch(value);
    }

    private static void ValidateTargetType(
        string targetType,
        ICollection<SchemaValidationError> errors)
    {
        if (!IsValidKey(targetType))
        {
            errors.Add(
                new SchemaValidationError(
                    "schema.target_type.invalid",
                    "$.targetType",
                    "Target type must be a stable lowercase key containing letters, numbers, periods, underscores, or hyphens."));
        }
    }

    private static void ValidateField(
        SharedFieldDefinition field,
        string path,
        ICollection<SchemaValidationError> errors)
    {
        if (field.LogicalFieldId ==
            Guid.Empty)
        {
            errors.Add(
                new SchemaValidationError(
                    "field.logical_id.required",
                    $"{path}.logicalFieldId",
                    "Every field requires a stable logical field ID."));
        }

        if (!IsValidKey(field.Key))
        {
            errors.Add(
                new SchemaValidationError(
                    "field.key.invalid",
                    $"{path}.key",
                    "Field key must be a stable lowercase key containing letters, numbers, periods, underscores, or hyphens."));
        }

        if (string.IsNullOrWhiteSpace(
                field.Label) ||
            field.Label.Length > 200)
        {
            errors.Add(
                new SchemaValidationError(
                    "field.label.invalid",
                    $"{path}.label",
                    "Field label is required and may not exceed 200 characters."));
        }

        if (field.Description?.Length >
            4000)
        {
            errors.Add(
                new SchemaValidationError(
                    "field.description.too_long",
                    $"{path}.description",
                    "Field description may not exceed 4000 characters."));
        }

        if (field.SectionKey is not null &&
            !IsValidKey(field.SectionKey))
        {
            errors.Add(
                new SchemaValidationError(
                    "field.section_key.invalid",
                    $"{path}.sectionKey",
                    "Section key must use the standard stable-key format."));
        }

        if (!FieldDataTypes.IsDefined(
                field.DataType))
        {
            errors.Add(
                new SchemaValidationError(
                    "field.data_type.invalid",
                    $"{path}.dataType",
                    $"Unsupported field data type '{field.DataType}'."));

            return;
        }

        if (field.IsSensitive &&
            field.IsSearchable)
        {
            errors.Add(
                new SchemaValidationError(
                    "field.sensitive.searchable",
                    $"{path}.isSearchable",
                    "Sensitive fields cannot be marked searchable."));
        }

        ValidateLengthConstraints(
            field,
            path,
            errors);

        ValidateNumericConstraints(
            field,
            path,
            errors);

        ValidatePattern(
            field,
            path,
            errors);

        ValidateOptions(
            field,
            path,
            errors);

        ValidateDefaultValue(
            field,
            path,
            errors);
    }

    private static void ValidateLengthConstraints(
        SharedFieldDefinition field,
        string path,
        ICollection<SchemaValidationError> errors)
    {
        if (field.MinLength.HasValue &&
            field.MinLength.Value < 0)
        {
            errors.Add(
                new SchemaValidationError(
                    "field.min_length.invalid",
                    $"{path}.minLength",
                    "Minimum length cannot be negative."));
        }

        if (field.MaxLength.HasValue &&
            field.MaxLength.Value < 0)
        {
            errors.Add(
                new SchemaValidationError(
                    "field.max_length.invalid",
                    $"{path}.maxLength",
                    "Maximum length cannot be negative."));
        }

        if (field.MinLength.HasValue &&
            field.MaxLength.HasValue &&
            field.MinLength.Value >
                field.MaxLength.Value)
        {
            errors.Add(
                new SchemaValidationError(
                    "field.length.range_invalid",
                    path,
                    "Minimum length cannot exceed maximum length."));
        }

        if ((field.MinLength.HasValue ||
             field.MaxLength.HasValue) &&
            !FieldDataTypes
                .SupportsLengthConstraints(
                    field.DataType))
        {
            errors.Add(
                new SchemaValidationError(
                    "field.length.unsupported",
                    path,
                    "Length constraints are not supported for this field data type."));
        }
    }

    private static void ValidateNumericConstraints(
        SharedFieldDefinition field,
        string path,
        ICollection<SchemaValidationError> errors)
    {
        if ((field.Minimum.HasValue ||
             field.Maximum.HasValue) &&
            !FieldDataTypes.IsNumeric(
                field.DataType))
        {
            errors.Add(
                new SchemaValidationError(
                    "field.numeric_constraint.unsupported",
                    path,
                    "Numeric constraints are only valid for integer and decimal fields."));
        }

        if (field.Minimum.HasValue &&
            field.Maximum.HasValue &&
            field.Minimum.Value >
                field.Maximum.Value)
        {
            errors.Add(
                new SchemaValidationError(
                    "field.numeric_range.invalid",
                    path,
                    "Minimum numeric value cannot exceed maximum numeric value."));
        }
    }

    private static void ValidatePattern(
        SharedFieldDefinition field,
        string path,
        ICollection<SchemaValidationError> errors)
    {
        if (string.IsNullOrWhiteSpace(
                field.Pattern))
        {
            return;
        }

        if (!FieldDataTypes.SupportsPattern(
                field.DataType))
        {
            errors.Add(
                new SchemaValidationError(
                    "field.pattern.unsupported",
                    $"{path}.pattern",
                    "Regular-expression patterns are not supported for this field data type."));

            return;
        }

        try
        {
            _ =
                new Regex(
                    field.Pattern,
                    RegexOptions.CultureInvariant,
                    TimeSpan.FromMilliseconds(100));
        }
        catch (ArgumentException)
        {
            errors.Add(
                new SchemaValidationError(
                    "field.pattern.invalid",
                    $"{path}.pattern",
                    "Regular-expression pattern is invalid."));
        }
    }

    private static void ValidateOptions(
        SharedFieldDefinition field,
        string path,
        ICollection<SchemaValidationError> errors)
    {
        var options =
            field.Options ??
            Array.Empty<SharedFieldOption>();

        if (FieldDataTypes.IsSelectType(
                field.DataType))
        {
            if (options.Count == 0)
            {
                errors.Add(
                    new SchemaValidationError(
                        "field.options.required",
                        $"{path}.options",
                        "Select fields require at least one option."));

                return;
            }

            var values =
                new HashSet<string>(
                    StringComparer.Ordinal);

            for (
                var index = 0;
                index < options.Count;
                index++)
            {
                var option =
                    options[index];

                var optionPath =
                    $"{path}.options[{index}]";

                if (string.IsNullOrWhiteSpace(
                        option.Value) ||
                    option.Value.Length > 256)
                {
                    errors.Add(
                        new SchemaValidationError(
                            "field.option.value.invalid",
                            $"{optionPath}.value",
                            "Option value is required and may not exceed 256 characters."));
                }
                else if (!values.Add(
                             option.Value))
                {
                    errors.Add(
                        new SchemaValidationError(
                            "field.option.value.duplicate",
                            $"{optionPath}.value",
                            $"Option value '{option.Value}' is duplicated."));
                }

                if (string.IsNullOrWhiteSpace(
                        option.Label) ||
                    option.Label.Length > 200)
                {
                    errors.Add(
                        new SchemaValidationError(
                            "field.option.label.invalid",
                            $"{optionPath}.label",
                            "Option label is required and may not exceed 200 characters."));
                }
            }

            if (!options.Any(
                    x => x.IsActive))
            {
                errors.Add(
                    new SchemaValidationError(
                        "field.options.no_active_option",
                        $"{path}.options",
                        "Select fields require at least one active option."));
            }

            return;
        }

        if (options.Count > 0)
        {
            errors.Add(
                new SchemaValidationError(
                    "field.options.unsupported",
                    $"{path}.options",
                    "Options may only be configured for select fields."));
        }
    }

    private static void ValidateDefaultValue(
        SharedFieldDefinition field,
        string path,
        ICollection<SchemaValidationError> errors)
    {
        if (string.IsNullOrWhiteSpace(
                field.DefaultValueJson))
        {
            return;
        }

        try
        {
            using var document =
                JsonDocument.Parse(
                    field.DefaultValueJson);

            foreach (
                var error
                in CustomFieldValueValidator
                    .ValidateSingleValue(
                        field,
                        document.RootElement,
                        $"{path}.defaultValue"))
            {
                errors.Add(error);
            }
        }
        catch (JsonException)
        {
            errors.Add(
                new SchemaValidationError(
                    "field.default.invalid_json",
                    $"{path}.defaultValue",
                    "Default value must contain valid JSON."));
        }
    }
}