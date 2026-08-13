namespace Arty.Application.Definitions;

public static class SchemaEvolutionValidator
{
    public static SchemaValidationResult Validate(
        SharedDefinitionSchema previous,
        SharedDefinitionSchema next)
    {
        ArgumentNullException.ThrowIfNull(
            previous);

        ArgumentNullException.ThrowIfNull(
            next);

        var errors =
            new List<SchemaValidationError>();

        var previousValidation =
            SharedDefinitionSchemaValidator
                .Validate(previous);

        var nextValidation =
            SharedDefinitionSchemaValidator
                .Validate(next);

        foreach (
            var error
            in previousValidation.Errors)
        {
            errors.Add(
                error with
                {
                    Code =
                        $"previous.{error.Code}"
                });
        }

        foreach (
            var error
            in nextValidation.Errors)
        {
            errors.Add(
                error with
                {
                    Code =
                        $"next.{error.Code}"
                });
        }

        if (!previousValidation.IsValid ||
            !nextValidation.IsValid)
        {
            return
                SchemaValidationResult.FromErrors(
                    errors);
        }

        if (!string.Equals(
                previous.TargetType,
                next.TargetType,
                StringComparison.Ordinal))
        {
            errors.Add(
                new SchemaValidationError(
                    "schema.target_type.changed",
                    "$.targetType",
                    "A schema version cannot change its target type."));
        }

        if (next.VersionNumber <=
            previous.VersionNumber)
        {
            errors.Add(
                new SchemaValidationError(
                    "schema.version.not_incremented",
                    "$.versionNumber",
                    "The next schema version must be greater than the previous version."));
        }

        var nextByLogicalId =
            next.Fields.ToDictionary(
                x => x.LogicalFieldId);

        foreach (
            var previousField
            in previous.Fields)
        {
            if (!nextByLogicalId.TryGetValue(
                    previousField.LogicalFieldId,
                    out var nextField))
            {
                errors.Add(
                    new SchemaValidationError(
                        "field.removed",
                        $"$.fields.{previousField.Key}",
                        $"Published logical field '{previousField.Key}' cannot be removed. Retain it and mark it inactive instead."));

                continue;
            }

            if (!string.Equals(
                    previousField.Key,
                    nextField.Key,
                    StringComparison.Ordinal))
            {
                errors.Add(
                    new SchemaValidationError(
                        "field.key.changed",
                        $"$.fields.{nextField.Key}.key",
                        $"Logical field '{previousField.LogicalFieldId}' cannot change its stable key."));
            }

            if (!string.Equals(
                    previousField.DataType,
                    nextField.DataType,
                    StringComparison.Ordinal))
            {
                errors.Add(
                    new SchemaValidationError(
                        "field.data_type.changed",
                        $"$.fields.{nextField.Key}.dataType",
                        $"Logical field '{previousField.Key}' cannot change data type. Create a new logical field instead."));
            }

            if (previousField.IsSensitive &&
                !nextField.IsSensitive)
            {
                errors.Add(
                    new SchemaValidationError(
                        "field.sensitivity.downgrade",
                        $"$.fields.{nextField.Key}.isSensitive",
                        $"Sensitive field '{previousField.Key}' cannot be downgraded through normal schema versioning."));
            }
        }

        return
            SchemaValidationResult.FromErrors(
                errors);
    }
}