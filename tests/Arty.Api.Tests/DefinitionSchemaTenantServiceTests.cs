using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Definitions;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests;

public sealed class DefinitionSchemaTenantServiceTests
{
    private static readonly Guid NameFieldId =
        Guid.Parse(
            "11111111-1111-1111-1111-111111111111");

    private static readonly Guid ScoreFieldId =
        Guid.Parse(
            "22222222-2222-2222-2222-222222222222");

    [Fact]
    public async Task CreateRegistry_PersistsDraftRegistry()
    {
        await using var db =
            CreateDbContext();

        var service =
            new DefinitionSchemaTenantService(
                db);

        var result =
            await service.CreateRegistryAsync(
                new CreateDefinitionSchemaRegistryCommand(
                    "compliance.record",
                    "Compliance Record",
                    "compliance.record",
                    "Reusable compliance record schema.",
                    Actor()));

        Assert.Equal(
            DefinitionLifecycleStatuses.Draft,
            result.Status);

        Assert.Null(
            result.CurrentPublishedVersionNumber);

        Assert.Single(
            db.DefinitionSchemaRegistries);
    }

    [Fact]
    public async Task SaveDraft_AssignsNextVersionAndRotatesToken()
    {
        await using var db =
            CreateDbContext();

        var service =
            new DefinitionSchemaTenantService(
                db);

        var registry =
            await CreateRegistryAsync(
                service);

        var saved =
            await service.SaveDraftAsync(
                new SaveDefinitionSchemaDraftCommand(
                    registry.RegistryId,
                    registry.ConcurrencyToken,
                    CreateSchema(
                        99),
                    Actor()));

        Assert.NotEqual(
            registry.ConcurrencyToken,
            saved.ConcurrencyToken);

        var persisted =
            await db.DefinitionSchemaRegistries
                .SingleAsync();

        Assert.Contains(
            "\"versionNumber\":1",
            persisted.DraftSchemaJson);

        Assert.Null(
            persisted.DraftBaseVersionNumber);
    }

    [Fact]
    public async Task SaveDraft_RejectsStaleConcurrencyToken()
    {
        await using var db =
            CreateDbContext();

        var service =
            new DefinitionSchemaTenantService(
                db);

        var registry =
            await CreateRegistryAsync(
                service);

        await Assert.ThrowsAsync<
            DefinitionSchemaConcurrencyException>(
                () =>
                    service.SaveDraftAsync(
                        new SaveDefinitionSchemaDraftCommand(
                            registry.RegistryId,
                            Guid.NewGuid(),
                            CreateSchema(1),
                            Actor())));
    }

    [Fact]
    public async Task Publish_CreatesImmutablePublishedVersion()
    {
        await using var db =
            CreateDbContext();

        var service =
            new DefinitionSchemaTenantService(
                db);

        var registry =
            await CreateRegistryAsync(
                service);

        var draft =
            await SaveDraftAsync(
                service,
                registry);

        var published =
            await service.PublishAsync(
                new PublishDefinitionSchemaCommand(
                    registry.RegistryId,
                    draft.ConcurrencyToken,
                    Actor()));

        Assert.Equal(
            1,
            published.VersionNumber);

        Assert.Equal(
            64,
            published.Fingerprint.Length);

        var persistedRegistry =
            await db.DefinitionSchemaRegistries
                .SingleAsync();

        Assert.Equal(
            DefinitionLifecycleStatuses.Published,
            persistedRegistry.Status);

        Assert.Equal(
            1,
            persistedRegistry
                .CurrentPublishedVersionNumber);

        Assert.Null(
            persistedRegistry.DraftSchemaJson);

        Assert.Single(
            db.DefinitionSchemaVersions);
    }

    [Fact]
    public async Task Publish_RejectsIncompatibleSchemaEvolution()
    {
        await using var db =
            CreateDbContext();

        var service =
            new DefinitionSchemaTenantService(
                db);

        var registry =
            await CreateAndPublishAsync(
                service);

        var incompatible =
            CreateSchema(
                2,
                scoreDataType:
                    FieldDataTypes.Text);

        var draft =
            await service.SaveDraftAsync(
                new SaveDefinitionSchemaDraftCommand(
                    registry.RegistryId,
                    registry.ConcurrencyToken,
                    incompatible,
                    Actor()));

        var exception =
            await Assert.ThrowsAsync<
                DefinitionSchemaValidationException>(
                    () =>
                        service.PublishAsync(
                            new PublishDefinitionSchemaCommand(
                                registry.RegistryId,
                                draft.ConcurrencyToken,
                                Actor())));

        Assert.Contains(
            exception.Errors,
            x =>
                x.Code ==
                "field.data_type.changed");
    }

    [Fact]
    public async Task WriteValues_CreatesRevisionOne()
    {
        await using var db =
            CreateDbContext();

        var service =
            new DefinitionSchemaTenantService(
                db);

        var registry =
            await CreateAndPublishAsync(
                service);

        var targetId =
            Guid.NewGuid();

        var result =
            await service.WriteValuesAsync(
                new WriteCustomFieldValuesCommand(
                    registry.RegistryId,
                    "compliance.record",
                    targetId,
                    null,
                    null,
                    ParseValues(
                        """
                        {
                          "system.name": "Production",
                          "risk.score": 5
                        }
                        """),
                    "Initial values",
                    Actor()));

        Assert.True(
            result.CreatedNewRevision);

        Assert.Equal(
            1,
            result.RevisionNumber);

        Assert.Single(
            db.CustomFieldValueSets);

        Assert.Single(
            db.CustomFieldValueRevisions);
    }

    [Fact]
    public async Task WriteValues_RequiresCurrentConcurrencyState()
    {
        await using var db =
            CreateDbContext();

        var service =
            new DefinitionSchemaTenantService(
                db);

        var registry =
            await CreateAndPublishAsync(
                service);

        var targetId =
            Guid.NewGuid();

        await service.WriteValuesAsync(
            new WriteCustomFieldValuesCommand(
                registry.RegistryId,
                "compliance.record",
                targetId,
                null,
                null,
                ParseValues(
                    """
                    {
                      "system.name": "Production",
                      "risk.score": 5
                    }
                    """),
                null,
                Actor()));

        await Assert.ThrowsAsync<
            DefinitionSchemaConcurrencyException>(
                () =>
                    service.WriteValuesAsync(
                        new WriteCustomFieldValuesCommand(
                            registry.RegistryId,
                            "compliance.record",
                            targetId,
                            1,
                            Guid.NewGuid(),
                            ParseValues(
                                """
                                {
                                  "system.name": "Production",
                                  "risk.score": 6
                                }
                                """),
                            null,
                            Actor())));
    }

    [Fact]
    public async Task WriteValues_CreatesRevisionTwo()
    {
        await using var db =
            CreateDbContext();

        var service =
            new DefinitionSchemaTenantService(
                db);

        var registry =
            await CreateAndPublishAsync(
                service);

        var targetId =
            Guid.NewGuid();

        var first =
            await service.WriteValuesAsync(
                new WriteCustomFieldValuesCommand(
                    registry.RegistryId,
                    "compliance.record",
                    targetId,
                    null,
                    null,
                    ParseValues(
                        """
                        {
                          "system.name": "Production",
                          "risk.score": 5
                        }
                        """),
                    null,
                    Actor()));

        var second =
            await service.WriteValuesAsync(
                new WriteCustomFieldValuesCommand(
                    registry.RegistryId,
                    "compliance.record",
                    targetId,
                    first.RevisionNumber,
                    first.ConcurrencyToken,
                    ParseValues(
                        """
                        {
                          "system.name": "Production",
                          "risk.score": 6
                        }
                        """),
                    "Score updated",
                    Actor()));

        Assert.True(
            second.CreatedNewRevision);

        Assert.Equal(
            2,
            second.RevisionNumber);

        Assert.Equal(
            2,
            await db.CustomFieldValueRevisions
                .CountAsync());
    }

    [Fact]
    public async Task IdenticalWrite_IsIdempotent()
    {
        await using var db =
            CreateDbContext();

        var service =
            new DefinitionSchemaTenantService(
                db);

        var registry =
            await CreateAndPublishAsync(
                service);

        var targetId =
            Guid.NewGuid();

        var values =
            ParseValues(
                """
                {
                  "system.name": "Production",
                  "risk.score": 5
                }
                """);

        var first =
            await service.WriteValuesAsync(
                new WriteCustomFieldValuesCommand(
                    registry.RegistryId,
                    "compliance.record",
                    targetId,
                    null,
                    null,
                    values,
                    null,
                    Actor()));

        var second =
            await service.WriteValuesAsync(
                new WriteCustomFieldValuesCommand(
                    registry.RegistryId,
                    "compliance.record",
                    targetId,
                    first.RevisionNumber,
                    first.ConcurrencyToken,
                    values,
                    "Duplicate retry",
                    Actor()));

        Assert.False(
            second.CreatedNewRevision);

        Assert.Equal(
            first.RevisionId,
            second.RevisionId);

        Assert.Single(
            db.CustomFieldValueRevisions);
    }

    [Fact]
    public async Task WriteValues_RejectsUnknownField()
    {
        await using var db =
            CreateDbContext();

        var service =
            new DefinitionSchemaTenantService(
                db);

        var registry =
            await CreateAndPublishAsync(
                service);

        var exception =
            await Assert.ThrowsAsync<
                DefinitionSchemaValidationException>(
                    () =>
                        service.WriteValuesAsync(
                            new WriteCustomFieldValuesCommand(
                                registry.RegistryId,
                                "compliance.record",
                                Guid.NewGuid(),
                                null,
                                null,
                                ParseValues(
                                    """
                                    {
                                      "system.name": "Production",
                                      "unknown.field": true
                                    }
                                    """),
                                null,
                                Actor())));

        Assert.Contains(
            exception.Errors,
            x =>
                x.Code ==
                "value.field.unknown");
    }

    [Fact]
    public async Task RetiredRegistry_RejectsDraftChanges()
    {
        await using var db =
            CreateDbContext();

        var service =
            new DefinitionSchemaTenantService(
                db);

        var registry =
            await CreateRegistryAsync(
                service);

        var entity =
            await db.DefinitionSchemaRegistries
                .SingleAsync();

        entity.Status =
            DefinitionLifecycleStatuses.Retired;

        entity.ConcurrencyToken =
            Guid.NewGuid();

        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<
            InvalidOperationException>(
                () =>
                    service.SaveDraftAsync(
                        new SaveDefinitionSchemaDraftCommand(
                            registry.RegistryId,
                            entity.ConcurrencyToken,
                            CreateSchema(1),
                            Actor())));
    }

    [Fact]
    public async Task RetiredRegistry_RejectsValueWrites()
    {
        await using var db =
            CreateDbContext();

        var service =
            new DefinitionSchemaTenantService(
                db);

        var registry =
            await CreateAndPublishAsync(
                service);

        var entity =
            await db.DefinitionSchemaRegistries
                .SingleAsync();

        entity.Status =
            DefinitionLifecycleStatuses.Retired;

        entity.ConcurrencyToken =
            Guid.NewGuid();

        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<
            InvalidOperationException>(
                () =>
                    service.WriteValuesAsync(
                        new WriteCustomFieldValuesCommand(
                            registry.RegistryId,
                            "compliance.record",
                            Guid.NewGuid(),
                            null,
                            null,
                            ParseValues(
                                """
                                {
                                  "system.name": "Production"
                                }
                                """),
                            null,
                            Actor())));
    }

    [Fact]
    public async Task SaveDraft_AfterPublication_PreservesPublishedStatus()
    {
        await using var db =
            CreateDbContext();

        var service =
            new DefinitionSchemaTenantService(
                db);

        var published =
            await CreateAndPublishAsync(
                service);

        var saved =
            await service.SaveDraftAsync(
                new SaveDefinitionSchemaDraftCommand(
                    published.RegistryId,
                    published.ConcurrencyToken,
                    CreateSchema(99),
                    Actor()));

        Assert.Equal(
            DefinitionLifecycleStatuses.Published,
            saved.Status);

        Assert.Equal(
            1,
            saved.CurrentPublishedVersionNumber);

        Assert.Equal(
            1,
            saved.DraftBaseVersionNumber);

        var persisted =
            await db.DefinitionSchemaRegistries
                .SingleAsync();

        Assert.Equal(
            DefinitionLifecycleStatuses.Published,
            persisted.Status);

        Assert.NotNull(
            persisted.DraftSchemaJson);
    }

    [Fact]
    public async Task WriteValues_PersistsProviderDelegatedAttribution()
    {
        await using var db =
            CreateDbContext();

        var service =
            new DefinitionSchemaTenantService(
                db);

        var published =
            await CreateAndPublishAsync(
                service);

        var userId =
            Guid.NewGuid();

        var actorOrganizationId =
            Guid.NewGuid();

        var accessGrantId =
            Guid.NewGuid();

        var actor =
            new DefinitionActorContext(
                UserId:
                    userId,

                ActorOrganizationId:
                    actorOrganizationId,

                AccessPath:
                    "ProviderDelegated",

                Designation:
                    "Consultant",

                AccessGrantId:
                    accessGrantId);

        await service.WriteValuesAsync(
            new WriteCustomFieldValuesCommand(
                published.RegistryId,
                "compliance.record",
                Guid.NewGuid(),
                null,
                null,
                ParseValues(
                    """
                    {
                      "system.name": "Delegated record",
                      "risk.score": 5
                    }
                    """),
                "Provider update",
                actor));

        var revision =
            await db.CustomFieldValueRevisions
                .SingleAsync();

        Assert.Equal(
            userId,
            revision.ChangedByUserId);

        Assert.Equal(
            actorOrganizationId,
            revision.ActorOrganizationId);

        Assert.Equal(
            "ProviderDelegated",
            revision.AccessPath);

        Assert.Equal(
            "Consultant",
            revision.Designation);

        Assert.Equal(
            accessGrantId,
            revision.AccessGrantId);
    }

    [Fact]
    public async Task WriteValues_SensitiveValueMarksRevision()
    {
        await using var db =
            CreateDbContext();

        var service =
            new DefinitionSchemaTenantService(
                db);

        var registry =
            await CreateRegistryAsync(
                service);

        var schema =
            CreateSchema(1);

        var fields =
            schema.Fields
                .Select(
                    x =>
                        x.Key ==
                            "system.name"
                            ? x with
                            {
                                IsSensitive =
                                    true,

                                IsSearchable =
                                    false
                            }
                            : x)
                .ToArray();

        schema =
            schema with
            {
                Fields =
                    fields
            };

        var draft =
            await service.SaveDraftAsync(
                new SaveDefinitionSchemaDraftCommand(
                    registry.RegistryId,
                    registry.ConcurrencyToken,
                    schema,
                    Actor()));

        var published =
            await service.PublishAsync(
                new PublishDefinitionSchemaCommand(
                    registry.RegistryId,
                    draft.ConcurrencyToken,
                    Actor()));

        await service.WriteValuesAsync(
            new WriteCustomFieldValuesCommand(
                registry.RegistryId,
                "compliance.record",
                Guid.NewGuid(),
                null,
                null,
                ParseValues(
                    """
                    {
                      "system.name": "Sensitive value",
                      "risk.score": 4
                    }
                    """),
                null,
                Actor()));

        var revision =
            await db.CustomFieldValueRevisions
                .SingleAsync();

        Assert.True(
            revision.ContainsSensitiveValues);

        Assert.Equal(
            published.VersionId,
            revision.DefinitionSchemaVersionId);
    }

    [Fact]
    public async Task WriteValues_PropertyOrderDoesNotCreateRevision()
    {
        await using var db =
            CreateDbContext();

        var service =
            new DefinitionSchemaTenantService(
                db);

        var published =
            await CreateAndPublishAsync(
                service);

        var targetId =
            Guid.NewGuid();

        var first =
            await service.WriteValuesAsync(
                new WriteCustomFieldValuesCommand(
                    published.RegistryId,
                    "compliance.record",
                    targetId,
                    null,
                    null,
                    ParseValues(
                        """
                        {
                          "system.name": "Canonical",
                          "risk.score": 5
                        }
                        """),
                    null,
                    Actor()));

        var second =
            await service.WriteValuesAsync(
                new WriteCustomFieldValuesCommand(
                    published.RegistryId,
                    "compliance.record",
                    targetId,
                    first.RevisionNumber,
                    first.ConcurrencyToken,
                    ParseValues(
                        """
                        {
                          "risk.score": 5,
                          "system.name": "Canonical"
                        }
                        """),
                    "Retry with reordered properties",
                    Actor()));

        Assert.False(
            second.CreatedNewRevision);

        Assert.Equal(
            first.RevisionId,
            second.RevisionId);

        Assert.Equal(
            1,
            await db.CustomFieldValueRevisions
                .CountAsync());
    }

    [Fact]
    public async Task InvalidProviderActorContext_FailsClosed()
    {
        await using var db =
            CreateDbContext();

        var service =
            new DefinitionSchemaTenantService(
                db);

        var invalidActor =
            new DefinitionActorContext(
                UserId:
                    Guid.NewGuid(),

                ActorOrganizationId:
                    null,

                AccessPath:
                    "ProviderDelegated",

                Designation:
                    "Consultant",

                AccessGrantId:
                    null);

        var exception =
            await Assert.ThrowsAsync<
                DefinitionSchemaValidationException>(
                    () =>
                        service.CreateRegistryAsync(
                            new CreateDefinitionSchemaRegistryCommand(
                                "invalid.provider.actor",
                                "Invalid Provider Actor",
                                "invalid.provider.actor",
                                null,
                                invalidActor)));

        Assert.Contains(
            exception.Errors,
            x =>
                x.Code ==
                "actor.provider_context.invalid");
    }
    private static async Task<
        DefinitionSchemaRegistryState>
        CreateRegistryAsync(
            DefinitionSchemaTenantService service)
    {
        return
            await service.CreateRegistryAsync(
                new CreateDefinitionSchemaRegistryCommand(
                    "compliance.record",
                    "Compliance Record",
                    "compliance.record",
                    null,
                    Actor()));
    }

    private static async Task<
        DefinitionSchemaRegistryState>
        SaveDraftAsync(
            DefinitionSchemaTenantService service,
            DefinitionSchemaRegistryState registry)
    {
        return
            await service.SaveDraftAsync(
                new SaveDefinitionSchemaDraftCommand(
                    registry.RegistryId,
                    registry.ConcurrencyToken,
                    CreateSchema(1),
                    Actor()));
    }

    private static async Task<
        DefinitionSchemaRegistryState>
        CreateAndPublishAsync(
            DefinitionSchemaTenantService service)
    {
        var registry =
            await CreateRegistryAsync(
                service);

        var draft =
            await SaveDraftAsync(
                service,
                registry);

        var published =
            await service.PublishAsync(
                new PublishDefinitionSchemaCommand(
                    registry.RegistryId,
                    draft.ConcurrencyToken,
                    Actor()));

        return
            new DefinitionSchemaRegistryState(
                registry.RegistryId,
                registry.Key,
                registry.Name,
                registry.TargetType,
                DefinitionLifecycleStatuses.Published,
                published.VersionNumber,
                null,
                published.ConcurrencyToken);
    }

    private static SharedDefinitionSchema
        CreateSchema(
            int versionNumber,
            string scoreDataType =
                FieldDataTypes.Integer)
    {
        return
            new SharedDefinitionSchema(
                "compliance.record",
                versionNumber,
                new SharedFieldDefinition[]
                {
                    new(
                        NameFieldId,
                        "system.name",
                        "Name",
                        FieldDataTypes.Text,
                        IsRequired:
                            true,
                        MaxLength:
                            200),

                    new(
                        ScoreFieldId,
                        "risk.score",
                        "Risk Score",
                        scoreDataType,
                        Minimum:
                            scoreDataType ==
                                FieldDataTypes.Integer
                                ? 0
                                : null,
                        Maximum:
                            scoreDataType ==
                                FieldDataTypes.Integer
                                ? 10
                                : null)
                });
    }

    private static IReadOnlyDictionary<
        string,
        JsonElement>
        ParseValues(
            string json)
    {
        using var document =
            JsonDocument.Parse(
                json);

        return
            document.RootElement
                .EnumerateObject()
                .ToDictionary(
                    x =>
                        x.Name,
                    x =>
                        x.Value.Clone(),
                    StringComparer.Ordinal);
    }

    private static DefinitionActorContext
        Actor()
    {
        return
            new DefinitionActorContext(
                UserId:
                    Guid.NewGuid(),

                ActorOrganizationId:
                    Guid.NewGuid(),

                AccessPath:
                    "DirectMember",

                Designation:
                    null,

                AccessGrantId:
                    null);
    }

    private static TenantDbContext
        CreateDbContext()
    {
        var options =
            new DbContextOptionsBuilder<
                TenantDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid()
                        .ToString())
                .Options;

        return
            new TenantDbContext(
                options);
    }
}