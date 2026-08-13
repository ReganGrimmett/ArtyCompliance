using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Definitions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Arty.Api.Data.Tenant.Definitions;

public sealed class DefinitionSchemaTenantService
{
    private static readonly Regex StableKeyPattern =
        new(
            "^[a-z][a-z0-9._-]{0,127}$",
            RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(100));

    private static readonly JsonSerializerOptions
        SchemaJsonOptions =
            new()
            {
                PropertyNamingPolicy =
                    JsonNamingPolicy.CamelCase,

                PropertyNameCaseInsensitive =
                    true,

                WriteIndented =
                    false
            };

    private readonly TenantDbContext _db;

    public DefinitionSchemaTenantService(
        TenantDbContext db)
    {
        _db =
            db ??
            throw new ArgumentNullException(
                nameof(db));
    }

    public async Task<DefinitionSchemaRegistryState>
        CreateRegistryAsync(
            CreateDefinitionSchemaRegistryCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateStableKey(
            command.Key,
            "registry.key");

        ValidateStableKey(
            command.TargetType,
            "registry.target_type");

        ValidateName(
            command.Name);

        ValidateDescription(
            command.Description);

        ValidateActor(
            command.Actor);

        var key =
            command.Key.Trim();

        var targetType =
            command.TargetType.Trim();

        var exists =
            await _db
                .DefinitionSchemaRegistries
                .AnyAsync(
                    x =>
                        x.Key == key,
                    cancellationToken);

        if (exists)
        {
            throw new InvalidOperationException(
                $"Definition schema registry key '{key}' already exists.");
        }

        var now =
            DateTime.UtcNow;

        var registry =
            new DefinitionSchemaRegistry
            {
                Key =
                    key,

                Name =
                    command.Name.Trim(),

                TargetType =
                    targetType,

                Status =
                    DefinitionLifecycleStatuses.Draft,

                Description =
                    NormalizeOptional(
                        command.Description),

                ConcurrencyToken =
                    Guid.NewGuid(),

                CreatedByUserId =
                    command.Actor.UserId,

                UpdatedByUserId =
                    command.Actor.UserId,

                CreatedAtUtc =
                    now,

                UpdatedAtUtc =
                    now
            };

        _db.DefinitionSchemaRegistries.Add(
            registry);

        await SaveChangesWithConcurrencyTranslationAsync(
            cancellationToken);

        return ToRegistryState(
            registry);
    }

    public async Task<DefinitionSchemaRegistryState>
        SaveDraftAsync(
            SaveDefinitionSchemaDraftCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ArgumentNullException.ThrowIfNull(
            command.Schema);

        ValidateActor(
            command.Actor);

        var registry =
            await GetRegistryAsync(
                command.RegistryId,
                cancellationToken);

        EnsureExpectedToken(
            registry.ConcurrencyToken,
            command.ExpectedConcurrencyToken,
            "The definition schema draft was modified by another operation.");

        EnsureRegistryWritable(
            registry);

        if (!string.Equals(
                registry.TargetType,
                command.Schema.TargetType,
                StringComparison.Ordinal))
        {
            throw ValidationFailure(
                "schema.target_type.registry_mismatch",
                "$.targetType",
                "Draft target type must match the registry target type.");
        }

        var nextVersionNumber =
            checked(
                (
                    registry
                        .CurrentPublishedVersionNumber ??
                    0
                ) +
                1);

        var normalizedSchema =
            command.Schema with
            {
                VersionNumber =
                    nextVersionNumber
            };

        ThrowIfSchemaInvalid(
            normalizedSchema);

        registry.DraftSchemaJson =
            SerializeSchema(
                normalizedSchema);

        registry.DraftBaseVersionNumber =
            registry.CurrentPublishedVersionNumber;

        registry.Status =
            registry.CurrentPublishedVersionNumber.HasValue
                ? DefinitionLifecycleStatuses.Published
                : DefinitionLifecycleStatuses.Draft;

        registry.UpdatedByUserId =
            command.Actor.UserId;

        registry.UpdatedAtUtc =
            DateTime.UtcNow;

        registry.ConcurrencyToken =
            Guid.NewGuid();

        await SaveChangesWithConcurrencyTranslationAsync(
            cancellationToken);

        return ToRegistryState(
            registry);
    }

    public async Task<PublishedDefinitionSchemaResult>
        PublishAsync(
            PublishDefinitionSchemaCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateActor(
            command.Actor);

        IDbContextTransaction? transaction =
            null;

        if (_db.Database.IsRelational())
        {
            transaction =
                await _db.Database
                    .BeginTransactionAsync(
                        cancellationToken);
        }

        try
        {
            var registry =
                await GetRegistryAsync(
                    command.RegistryId,
                    cancellationToken);

            EnsureExpectedToken(
                registry.ConcurrencyToken,
                command.ExpectedConcurrencyToken,
                "The definition schema registry was modified before publication.");

            EnsureRegistryWritable(
                registry);

            if (string.IsNullOrWhiteSpace(
                    registry.DraftSchemaJson))
            {
                throw new InvalidOperationException(
                    "The definition schema registry does not contain a draft to publish.");
            }

            if (registry.DraftBaseVersionNumber !=
                registry.CurrentPublishedVersionNumber)
            {
                throw new DefinitionSchemaConcurrencyException(
                    "The draft is based on an older published schema version and must be refreshed before publication.");
            }

            var currentVersionNumber =
                registry
                    .CurrentPublishedVersionNumber ??
                0;

            var nextVersionNumber =
                checked(
                    currentVersionNumber +
                    1);

            var nextSchema =
                DeserializeSchema(
                    registry.DraftSchemaJson) with
                {
                    VersionNumber =
                        nextVersionNumber
                };

            if (!string.Equals(
                    nextSchema.TargetType,
                    registry.TargetType,
                    StringComparison.Ordinal))
            {
                throw ValidationFailure(
                    "schema.target_type.registry_mismatch",
                    "$.targetType",
                    "Published schema target type must match the registry target type.");
            }

            ThrowIfSchemaInvalid(
                nextSchema);

            if (currentVersionNumber > 0)
            {
                var previousVersion =
                    await _db
                        .DefinitionSchemaVersions
                        .SingleOrDefaultAsync(
                            x =>
                                x.DefinitionSchemaRegistryId ==
                                    registry.Id &&
                                x.VersionNumber ==
                                    currentVersionNumber,
                            cancellationToken);

                if (previousVersion is null)
                {
                    throw new InvalidOperationException(
                        "The registry references a published version that does not exist.");
                }

                var previousSchema =
                    DeserializeSchema(
                        previousVersion.SchemaJson);

                var evolution =
                    SchemaEvolutionValidator
                        .Validate(
                            previousSchema,
                            nextSchema);

                if (!evolution.IsValid)
                {
                    throw new DefinitionSchemaValidationException(
                        evolution.Errors);
                }
            }

            var serializedSchema =
                SerializeSchema(
                    nextSchema);

            var fingerprint =
                SchemaFingerprint.Compute(
                    nextSchema);

            var now =
                DateTime.UtcNow;

            var version =
                new DefinitionSchemaVersion
                {
                    DefinitionSchemaRegistryId =
                        registry.Id,

                    VersionNumber =
                        nextVersionNumber,

                    TargetType =
                        registry.TargetType,

                    SchemaJson =
                        serializedSchema,

                    Fingerprint =
                        fingerprint,

                    PublishedByUserId =
                        command.Actor.UserId,

                    PublishedAtUtc =
                        now
                };

            _db.DefinitionSchemaVersions.Add(
                version);

            registry.CurrentPublishedVersionNumber =
                nextVersionNumber;

            registry.DraftSchemaJson =
                null;

            registry.DraftBaseVersionNumber =
                null;

            registry.Status =
                DefinitionLifecycleStatuses.Published;

            registry.UpdatedByUserId =
                command.Actor.UserId;

            registry.UpdatedAtUtc =
                now;

            registry.ConcurrencyToken =
                Guid.NewGuid();

            await SaveChangesWithConcurrencyTranslationAsync(
                cancellationToken);

            if (transaction is not null)
            {
                await transaction.CommitAsync(
                    cancellationToken);
            }

            return
                new PublishedDefinitionSchemaResult(
                    RegistryId:
                        registry.Id,

                    VersionId:
                        version.Id,

                    VersionNumber:
                        version.VersionNumber,

                    Fingerprint:
                        version.Fingerprint,

                    ConcurrencyToken:
                        registry.ConcurrencyToken);
        }
        finally
        {
            if (transaction is not null)
            {
                await transaction.DisposeAsync();
            }
        }
    }

    public async Task<CustomFieldValueWriteResult>
        WriteValuesAsync(
            WriteCustomFieldValuesCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ArgumentNullException.ThrowIfNull(
            command.Values);

        ValidateStableKey(
            command.TargetType,
            "values.target_type");

        ValidateChangeReason(
            command.ChangeReason);

        ValidateActor(
            command.Actor);

        if (command.TargetId ==
            Guid.Empty)
        {
            throw ValidationFailure(
                "values.target_id.required",
                "$.targetId",
                "A target ID is required.");
        }

        IDbContextTransaction? transaction =
            null;

        if (_db.Database.IsRelational())
        {
            transaction =
                await _db.Database
                    .BeginTransactionAsync(
                        cancellationToken);
        }

        try
        {
            var registry =
                await GetRegistryAsync(
                    command.RegistryId,
                    cancellationToken);

            EnsureRegistryWritable(
                registry);

            if (!string.Equals(
                    registry.TargetType,
                    command.TargetType,
                    StringComparison.Ordinal))
            {
                throw ValidationFailure(
                    "values.target_type.registry_mismatch",
                    "$.targetType",
                    "Custom field value target type must match the schema registry target type.");
            }

            var currentSchemaVersionNumber =
                registry.CurrentPublishedVersionNumber;

            if (!currentSchemaVersionNumber.HasValue)
            {
                throw new InvalidOperationException(
                    "Custom field values cannot be written until the definition schema has been published.");
            }

            var schemaVersion =
                await _db
                    .DefinitionSchemaVersions
                    .SingleOrDefaultAsync(
                        x =>
                            x.DefinitionSchemaRegistryId ==
                                registry.Id &&
                            x.VersionNumber ==
                                currentSchemaVersionNumber.Value,
                        cancellationToken);

            if (schemaVersion is null)
            {
                throw new InvalidOperationException(
                    "The registry references a published schema version that does not exist.");
            }

            var schema =
                DeserializeSchema(
                    schemaVersion.SchemaJson);

            var validation =
                CustomFieldValueValidator.Validate(
                    schema,
                    command.Values,
                    rejectUnknownFields:
                        true,
                    allowReadOnlyValues:
                        false);

            if (!validation.IsValid)
            {
                throw new DefinitionSchemaValidationException(
                    validation.Errors);
            }

            var valuesJson =
                CanonicalizeValues(
                    command.Values);

            var valuesHash =
                ComputeSha256(
                    valuesJson);

            var containsSensitiveValues =
                ContainsSensitiveValues(
                    schema,
                    command.Values);

            var valueSet =
                await _db
                    .CustomFieldValueSets
                    .SingleOrDefaultAsync(
                        x =>
                            x.DefinitionSchemaRegistryId ==
                                registry.Id &&
                            x.TargetType ==
                                registry.TargetType &&
                            x.TargetId ==
                                command.TargetId,
                        cancellationToken);

            var now =
                DateTime.UtcNow;

            if (valueSet is null)
            {
                if (command.ExpectedRevisionNumber
                        .HasValue &&
                    command.ExpectedRevisionNumber
                        .Value != 0)
                {
                    throw new DefinitionSchemaConcurrencyException(
                        "The expected custom field revision does not exist.");
                }

                if (command.ExpectedConcurrencyToken
                    .HasValue)
                {
                    throw new DefinitionSchemaConcurrencyException(
                        "A concurrency token cannot be supplied when creating a new custom field value set.");
                }

                valueSet =
                    new CustomFieldValueSet
                    {
                        DefinitionSchemaRegistryId =
                            registry.Id,

                        TargetType =
                            registry.TargetType,

                        TargetId =
                            command.TargetId,

                        CurrentRevisionNumber =
                            0,

                        ConcurrencyToken =
                            Guid.NewGuid(),

                        CreatedByUserId =
                            command.Actor.UserId,

                        UpdatedByUserId =
                            command.Actor.UserId,

                        CreatedAtUtc =
                            now,

                        UpdatedAtUtc =
                            now
                    };

                _db.CustomFieldValueSets.Add(
                    valueSet);
            }
            else
            {
                if (!command.ExpectedRevisionNumber
                        .HasValue ||
                    command.ExpectedRevisionNumber
                        .Value !=
                            valueSet.CurrentRevisionNumber)
                {
                    throw new DefinitionSchemaConcurrencyException(
                        "The custom field value revision has changed.");
                }

                if (!command.ExpectedConcurrencyToken
                        .HasValue ||
                    command.ExpectedConcurrencyToken
                        .Value !=
                            valueSet.ConcurrencyToken)
                {
                    throw new DefinitionSchemaConcurrencyException(
                        "The custom field value set was modified by another operation.");
                }

                if (valueSet.CurrentRevisionNumber >
                    0)
                {
                    var currentRevision =
                        await _db
                            .CustomFieldValueRevisions
                            .SingleOrDefaultAsync(
                                x =>
                                    x.CustomFieldValueSetId ==
                                        valueSet.Id &&
                                    x.RevisionNumber ==
                                        valueSet.CurrentRevisionNumber,
                                cancellationToken);

                    if (currentRevision is null)
                    {
                        throw new InvalidOperationException(
                            "The custom field value set references a revision that does not exist.");
                    }

                    if (string.Equals(
                            currentRevision.ValuesHash,
                            valuesHash,
                            StringComparison.Ordinal))
                    {
                        if (transaction is not null)
                        {
                            await transaction.CommitAsync(
                                cancellationToken);
                        }

                        return
                            new CustomFieldValueWriteResult(
                                ValueSetId:
                                    valueSet.Id,

                                RevisionId:
                                    currentRevision.Id,

                                RevisionNumber:
                                    currentRevision
                                        .RevisionNumber,

                                SchemaVersionId:
                                    currentRevision
                                        .DefinitionSchemaVersionId,

                                SchemaVersionNumber:
                                    schemaVersion
                                        .VersionNumber,

                                ConcurrencyToken:
                                    valueSet
                                        .ConcurrencyToken,

                                CreatedNewRevision:
                                    false);
                    }
                }
            }

            var nextRevisionNumber =
                checked(
                    valueSet
                        .CurrentRevisionNumber +
                    1);

            var revision =
                new CustomFieldValueRevision
                {
                    CustomFieldValueSetId =
                        valueSet.Id,

                    DefinitionSchemaRegistryId =
                        registry.Id,

                    DefinitionSchemaVersionId =
                        schemaVersion.Id,

                    RevisionNumber =
                        nextRevisionNumber,

                    ValuesJson =
                        valuesJson,

                    ValuesHash =
                        valuesHash,

                    ContainsSensitiveValues =
                        containsSensitiveValues,

                    ChangeReason =
                        NormalizeOptional(
                            command.ChangeReason),

                    ChangedByUserId =
                        command.Actor.UserId,

                    ActorOrganizationId =
                        command.Actor
                            .ActorOrganizationId,

                    AccessPath =
                        NormalizeOptional(
                            command.Actor.AccessPath),

                    Designation =
                        NormalizeOptional(
                            command.Actor.Designation),

                    AccessGrantId =
                        command.Actor.AccessGrantId,

                    CreatedAtUtc =
                        now
                };

            _db.CustomFieldValueRevisions.Add(
                revision);

            valueSet.CurrentRevisionNumber =
                nextRevisionNumber;

            valueSet.UpdatedByUserId =
                command.Actor.UserId;

            valueSet.UpdatedAtUtc =
                now;

            valueSet.ConcurrencyToken =
                Guid.NewGuid();

            await SaveChangesWithConcurrencyTranslationAsync(
                cancellationToken);

            if (transaction is not null)
            {
                await transaction.CommitAsync(
                    cancellationToken);
            }

            return
                new CustomFieldValueWriteResult(
                    ValueSetId:
                        valueSet.Id,

                    RevisionId:
                        revision.Id,

                    RevisionNumber:
                        revision.RevisionNumber,

                    SchemaVersionId:
                        schemaVersion.Id,

                    SchemaVersionNumber:
                        schemaVersion.VersionNumber,

                    ConcurrencyToken:
                        valueSet.ConcurrencyToken,

                    CreatedNewRevision:
                        true);
        }
        finally
        {
            if (transaction is not null)
            {
                await transaction.DisposeAsync();
            }
        }
    }

    private async Task<DefinitionSchemaRegistry>
        GetRegistryAsync(
            Guid registryId,
            CancellationToken cancellationToken)
    {
        var registry =
            await _db
                .DefinitionSchemaRegistries
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            registryId,
                    cancellationToken);

        if (registry is null)
        {
            throw new DefinitionSchemaNotFoundException(
                registryId);
        }

        return registry;
    }

    private async Task
        SaveChangesWithConcurrencyTranslationAsync(
            CancellationToken cancellationToken)
    {
        try
        {
            await _db.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new DefinitionSchemaConcurrencyException(
                "The definition data changed during the operation.")
            {
                Source =
                    exception.Source
            };
        }
    }

    private static void EnsureExpectedToken(
        Guid actual,
        Guid expected,
        string message)
    {
        if (actual != expected)
        {
            throw new DefinitionSchemaConcurrencyException(
                message);
        }
    }

    private static void EnsureRegistryWritable(
        DefinitionSchemaRegistry registry)
    {
        if (string.Equals(
                registry.Status,
                DefinitionLifecycleStatuses.Retired,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Retired definition schema registries are read only.");
        }
    }

    private static void ThrowIfSchemaInvalid(
        SharedDefinitionSchema schema)
    {
        var validation =
            SharedDefinitionSchemaValidator
                .Validate(schema);

        if (!validation.IsValid)
        {
            throw new DefinitionSchemaValidationException(
                validation.Errors);
        }
    }

    private static DefinitionSchemaValidationException
        ValidationFailure(
            string code,
            string path,
            string message)
    {
        return
            new DefinitionSchemaValidationException(
                new[]
                {
                    new SchemaValidationError(
                        code,
                        path,
                        message)
                });
    }

    private static string SerializeSchema(
        SharedDefinitionSchema schema)
    {
        return
            JsonSerializer.Serialize(
                schema,
                SchemaJsonOptions);
    }

    private static SharedDefinitionSchema
        DeserializeSchema(
            string json)
    {
        try
        {
            var schema =
                JsonSerializer.Deserialize<
                    SharedDefinitionSchema>(
                    json,
                    SchemaJsonOptions);

            if (schema is null)
            {
                throw new JsonException(
                    "Schema payload was null.");
            }

            return schema;
        }
        catch (JsonException)
        {
            throw ValidationFailure(
                "schema.json.invalid",
                "$",
                "Stored schema JSON is invalid.");
        }
    }

    private static bool ContainsSensitiveValues(
        SharedDefinitionSchema schema,
        IReadOnlyDictionary<string, JsonElement> values)
    {
        var sensitiveKeys =
            schema.Fields
                .Where(
                    x =>
                        x.IsSensitive)
                .Select(
                    x =>
                        x.Key)
                .ToHashSet(
                    StringComparer.Ordinal);

        return
            values.Any(
                x =>
                    sensitiveKeys.Contains(
                        x.Key) &&
                    x.Value.ValueKind !=
                        JsonValueKind.Null);
    }

    private static string CanonicalizeValues(
        IReadOnlyDictionary<string, JsonElement> values)
    {
        using var stream =
            new MemoryStream();

        using (
            var writer =
                new Utf8JsonWriter(
                    stream,
                    new JsonWriterOptions
                    {
                        Indented =
                            false
                    }))
        {
            writer.WriteStartObject();

            foreach (
                var pair
                in values.OrderBy(
                    x =>
                        x.Key,
                    StringComparer.Ordinal))
            {
                writer.WritePropertyName(
                    pair.Key);

                WriteCanonicalElement(
                    writer,
                    pair.Value);
            }

            writer.WriteEndObject();
        }

        return
            Encoding.UTF8.GetString(
                stream.ToArray());
    }

    private static void WriteCanonicalElement(
        Utf8JsonWriter writer,
        JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                writer.WriteStartObject();

                foreach (
                    var property
                    in element
                        .EnumerateObject()
                        .OrderBy(
                            x =>
                                x.Name,
                            StringComparer.Ordinal))
                {
                    writer.WritePropertyName(
                        property.Name);

                    WriteCanonicalElement(
                        writer,
                        property.Value);
                }

                writer.WriteEndObject();
                break;

            case JsonValueKind.Array:
                writer.WriteStartArray();

                foreach (
                    var item
                    in element.EnumerateArray())
                {
                    WriteCanonicalElement(
                        writer,
                        item);
                }

                writer.WriteEndArray();
                break;

            default:
                element.WriteTo(
                    writer);
                break;
        }
    }

    private static string ComputeSha256(
        string value)
    {
        var bytes =
            SHA256.HashData(
                Encoding.UTF8.GetBytes(
                    value));

        return
            Convert
                .ToHexString(bytes)
                .ToLowerInvariant();
    }

    private static DefinitionSchemaRegistryState
        ToRegistryState(
            DefinitionSchemaRegistry registry)
    {
        return
            new DefinitionSchemaRegistryState(
                RegistryId:
                    registry.Id,

                Key:
                    registry.Key,

                Name:
                    registry.Name,

                TargetType:
                    registry.TargetType,

                Status:
                    registry.Status,

                CurrentPublishedVersionNumber:
                    registry
                        .CurrentPublishedVersionNumber,

                DraftBaseVersionNumber:
                    registry
                        .DraftBaseVersionNumber,

                ConcurrencyToken:
                    registry.ConcurrencyToken);
    }

    private static void ValidateStableKey(
        string? value,
        string path)
    {
        if (string.IsNullOrWhiteSpace(
                value) ||
            !StableKeyPattern.IsMatch(
                value))
        {
            throw ValidationFailure(
                "definition.key.invalid",
                path,
                "Value must use the stable lowercase key format.");
        }
    }

    private static void ValidateName(
        string? name)
    {
        if (string.IsNullOrWhiteSpace(
                name) ||
            name.Trim().Length >
                200)
        {
            throw ValidationFailure(
                "registry.name.invalid",
                "$.name",
                "Registry name is required and may not exceed 200 characters.");
        }
    }

    private static void ValidateDescription(
        string? description)
    {
        if (description?.Length >
            2000)
        {
            throw ValidationFailure(
                "registry.description.too_long",
                "$.description",
                "Registry description may not exceed 2000 characters.");
        }
    }

    private static void ValidateChangeReason(
        string? changeReason)
    {
        if (changeReason?.Length >
            2000)
        {
            throw ValidationFailure(
                "values.change_reason.too_long",
                "$.changeReason",
                "Change reason may not exceed 2000 characters.");
        }
    }

    private static void ValidateActor(
        DefinitionActorContext actor)
    {
        ArgumentNullException.ThrowIfNull(
            actor);

        if (string.IsNullOrWhiteSpace(
                actor.AccessPath))
        {
            throw ValidationFailure(
                "actor.access_path.required",
                "$.actor.accessPath",
                "Actor access path is required.");
        }

        if (actor.AccessPath.Length >
            50)
        {
            throw ValidationFailure(
                "actor.access_path.too_long",
                "$.actor.accessPath",
                "Actor access path may not exceed 50 characters.");
        }

        if (actor.Designation?.Length >
            50)
        {
            throw ValidationFailure(
                "actor.designation.too_long",
                "$.actor.designation",
                "Actor designation may not exceed 50 characters.");
        }

        if (!Enum.TryParse<
                Arty.Domain.Security.AccessPath>(
                    actor.AccessPath,
                    ignoreCase:
                        false,
                    out var accessPath))
        {
            throw ValidationFailure(
                "actor.access_path.invalid",
                "$.actor.accessPath",
                "Actor access path is not recognized.");
        }

        switch (accessPath)
        {
            case Arty.Domain.Security.AccessPath
                .DirectMember:

                if (!actor.ActorOrganizationId
                        .HasValue)
                {
                    throw ValidationFailure(
                        "actor.direct_context.invalid",
                        "$.actor.actorOrganizationId",
                        "Direct member access requires an actor organization.");
                }

                if (actor.AccessGrantId.HasValue)
                {
                    throw ValidationFailure(
                        "actor.direct_context.invalid",
                        "$.actor.accessGrantId",
                        "Direct member access cannot contain an access grant.");
                }

                if (!string.IsNullOrWhiteSpace(
                        actor.Designation))
                {
                    throw ValidationFailure(
                        "actor.direct_context.invalid",
                        "$.actor.designation",
                        "Direct member access cannot contain an external designation.");
                }

                break;

            case Arty.Domain.Security.AccessPath
                .ProviderDelegated:

                if (!actor.ActorOrganizationId
                        .HasValue ||
                    !actor.AccessGrantId
                        .HasValue)
                {
                    throw ValidationFailure(
                        "actor.provider_context.invalid",
                        "$.actor",
                        "Provider delegated access requires an actor organization and access grant.");
                }

                break;

            case Arty.Domain.Security.AccessPath
                .ExternalGrant:

                if (!actor.AccessGrantId
                        .HasValue)
                {
                    throw ValidationFailure(
                        "actor.external_context.invalid",
                        "$.actor.accessGrantId",
                        "External grant access requires an access grant.");
                }

                break;

            default:
                throw ValidationFailure(
                    "actor.access_path.invalid",
                    "$.actor.accessPath",
                    "Actor access path is not supported.");
        }
    }
    private static string? NormalizeOptional(
        string? value)
    {
        return
            string.IsNullOrWhiteSpace(
                value)
                ? null
                : value.Trim();
    }
}