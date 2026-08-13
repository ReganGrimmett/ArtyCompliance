namespace Arty.Application.Definitions;

public sealed record SharedFieldOption(
    string Value,
    string Label,
    int SortOrder = 0,
    bool IsActive = true);

public sealed record SharedFieldDefinition(
    Guid LogicalFieldId,
    string Key,
    string Label,
    string DataType,
    bool IsRequired = false,
    bool IsReadOnly = false,
    bool IsSensitive = false,
    bool IsSearchable = false,
    bool IsActive = true,
    int SortOrder = 0,
    string? Description = null,
    string? SectionKey = null,
    int? MinLength = null,
    int? MaxLength = null,
    decimal? Minimum = null,
    decimal? Maximum = null,
    string? Pattern = null,
    string? DefaultValueJson = null,
    IReadOnlyList<SharedFieldOption>? Options = null);

public sealed record SharedDefinitionSchema(
    string TargetType,
    int VersionNumber,
    IReadOnlyList<SharedFieldDefinition> Fields);

public sealed record SchemaValidationError(
    string Code,
    string Path,
    string Message);

public sealed class SchemaValidationResult
{
    public SchemaValidationResult(
        IReadOnlyList<SchemaValidationError> errors)
    {
        Errors =
            errors ??
            throw new ArgumentNullException(
                nameof(errors));
    }

    public IReadOnlyList<SchemaValidationError>
        Errors { get; }

    public bool IsValid =>
        Errors.Count == 0;

    public static SchemaValidationResult Success()
    {
        return new SchemaValidationResult(
            Array.Empty<SchemaValidationError>());
    }

    public static SchemaValidationResult FromErrors(
        IEnumerable<SchemaValidationError> errors)
    {
        ArgumentNullException.ThrowIfNull(
            errors);

        return new SchemaValidationResult(
            errors.ToArray());
    }
}