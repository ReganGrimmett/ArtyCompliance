using System.Text.Json;
using Arty.Application.Definitions;

namespace Arty.Api.Data.Tenant.Definitions;

public sealed record DefinitionActorContext(
    Guid? UserId,
    Guid? ActorOrganizationId,
    string? AccessPath = null,
    string? Designation = null,
    Guid? AccessGrantId = null);

public sealed record CreateDefinitionSchemaRegistryCommand(
    string Key,
    string Name,
    string TargetType,
    string? Description,
    DefinitionActorContext Actor);

public sealed record SaveDefinitionSchemaDraftCommand(
    Guid RegistryId,
    Guid ExpectedConcurrencyToken,
    SharedDefinitionSchema Schema,
    DefinitionActorContext Actor);

public sealed record PublishDefinitionSchemaCommand(
    Guid RegistryId,
    Guid ExpectedConcurrencyToken,
    DefinitionActorContext Actor);

public sealed record WriteCustomFieldValuesCommand(
    Guid RegistryId,
    string TargetType,
    Guid TargetId,
    int? ExpectedRevisionNumber,
    Guid? ExpectedConcurrencyToken,
    IReadOnlyDictionary<string, JsonElement> Values,
    string? ChangeReason,
    DefinitionActorContext Actor);

public sealed record DefinitionSchemaRegistryState(
    Guid RegistryId,
    string Key,
    string Name,
    string TargetType,
    string Status,
    int? CurrentPublishedVersionNumber,
    int? DraftBaseVersionNumber,
    Guid ConcurrencyToken);

public sealed record PublishedDefinitionSchemaResult(
    Guid RegistryId,
    Guid VersionId,
    int VersionNumber,
    string Fingerprint,
    Guid ConcurrencyToken);

public sealed record CustomFieldValueWriteResult(
    Guid ValueSetId,
    Guid RevisionId,
    int RevisionNumber,
    Guid SchemaVersionId,
    int SchemaVersionNumber,
    Guid ConcurrencyToken,
    bool CreatedNewRevision);

public sealed class DefinitionSchemaNotFoundException
    : Exception
{
    public DefinitionSchemaNotFoundException(
        Guid registryId)
        : base(
            $"Definition schema registry '{registryId}' was not found.")
    {
        RegistryId = registryId;
    }

    public Guid RegistryId { get; }
}

public sealed class DefinitionSchemaConcurrencyException
    : Exception
{
    public DefinitionSchemaConcurrencyException(
        string message)
        : base(message)
    {
    }
}

public sealed class DefinitionSchemaValidationException
    : Exception
{
    public DefinitionSchemaValidationException(
        IEnumerable<SchemaValidationError> errors)
        : base(
            "Definition schema validation failed.")
    {
        Errors =
            errors?.ToArray() ??
            throw new ArgumentNullException(
                nameof(errors));
    }

    public IReadOnlyList<SchemaValidationError>
        Errors { get; }
}