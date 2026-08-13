using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests;

public sealed class DefinitionSchemaTenantModelTests
{
    [Fact]
    public void RegistryKey_IsUniqueWithinTenant()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(DefinitionSchemaRegistry))!;

        Assert.Contains(
            entity.GetIndexes(),
            index =>
                index.IsUnique &&
                index.Properties
                    .Select(x => x.Name)
                    .SequenceEqual(
                        new[]
                        {
                            nameof(
                                DefinitionSchemaRegistry.Key)
                        }));
    }

    [Fact]
    public void PublishedVersionNumber_IsUniqueWithinRegistry()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(DefinitionSchemaVersion))!;

        Assert.Contains(
            entity.GetIndexes(),
            index =>
                index.IsUnique &&
                index.Properties
                    .Select(x => x.Name)
                    .SequenceEqual(
                        new[]
                        {
                            nameof(
                                DefinitionSchemaVersion
                                    .DefinitionSchemaRegistryId),

                            nameof(
                                DefinitionSchemaVersion
                                    .VersionNumber)
                        }));
    }

    [Fact]
    public void CustomFieldTarget_IsUniqueWithinRegistry()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(CustomFieldValueSet))!;

        Assert.Contains(
            entity.GetIndexes(),
            index =>
                index.IsUnique &&
                index.Properties
                    .Select(x => x.Name)
                    .SequenceEqual(
                        new[]
                        {
                            nameof(
                                CustomFieldValueSet
                                    .DefinitionSchemaRegistryId),

                            nameof(
                                CustomFieldValueSet
                                    .TargetType),

                            nameof(
                                CustomFieldValueSet
                                    .TargetId)
                        }));
    }

    [Fact]
    public void RevisionNumber_IsUniqueWithinValueSet()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(CustomFieldValueRevision))!;

        Assert.Contains(
            entity.GetIndexes(),
            index =>
                index.IsUnique &&
                index.Properties
                    .Select(x => x.Name)
                    .SequenceEqual(
                        new[]
                        {
                            nameof(
                                CustomFieldValueRevision
                                    .CustomFieldValueSetId),

                            nameof(
                                CustomFieldValueRevision
                                    .RevisionNumber)
                        }));
    }

    [Fact]
    public void PublishedSchemaVersion_CannotBeModified()
    {
        using var db =
            CreateDbContext();

        var registry =
            CreateRegistry();

        var version =
            CreateVersion(
                registry);

        db.Add(registry);
        db.Add(version);

        db.SaveChanges();

        version.Fingerprint =
            new string('b', 64);

        var exception =
            Assert.Throws<InvalidOperationException>(
                () => db.SaveChanges());

        Assert.Contains(
            "immutable",
            exception.Message,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CustomFieldRevision_CannotBeModified()
    {
        using var db =
            CreateDbContext();

        var graph =
            CreateValueGraph();

        db.Add(graph.Registry);
        db.Add(graph.Version);
        db.Add(graph.ValueSet);
        db.Add(graph.Revision);

        db.SaveChanges();

        graph.Revision.ChangeReason =
            "Rewritten history";

        var exception =
            Assert.Throws<InvalidOperationException>(
                () => db.SaveChanges());

        Assert.Contains(
            "immutable",
            exception.Message,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Registry_CannotBeDeleted()
    {
        using var db =
            CreateDbContext();

        var registry =
            CreateRegistry();

        db.Add(registry);
        db.SaveChanges();

        db.Remove(registry);

        var exception =
            Assert.Throws<InvalidOperationException>(
                () => db.SaveChanges());

        Assert.Contains(
            "cannot be deleted",
            exception.Message,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void PublishedRegistryIdentity_CannotChange()
    {
        using var db =
            CreateDbContext();

        var registry =
            CreateRegistry();

        registry.CurrentPublishedVersionNumber =
            1;

        db.Add(registry);
        db.SaveChanges();

        registry.Key =
            "changed.key";

        var exception =
            Assert.Throws<InvalidOperationException>(
                () => db.SaveChanges());

        Assert.Contains(
            "identity",
            exception.Message,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ValueSet_CannotBeRetargeted()
    {
        using var db =
            CreateDbContext();

        var graph =
            CreateValueGraph();

        db.Add(graph.Registry);
        db.Add(graph.Version);
        db.Add(graph.ValueSet);
        db.Add(graph.Revision);

        db.SaveChanges();

        graph.ValueSet.TargetId =
            Guid.NewGuid();

        var exception =
            Assert.Throws<InvalidOperationException>(
                () => db.SaveChanges());

        Assert.Contains(
            "another schema or target",
            exception.Message,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void RetiredRegistry_CannotBeReactivated()
    {
        using var db =
            CreateDbContext();

        var registry =
            CreateRegistry();

        registry.Status =
            "Retired";

        db.Add(registry);
        db.SaveChanges();

        registry.Status =
            "Published";

        var exception =
            Assert.Throws<InvalidOperationException>(
                () => db.SaveChanges());

        Assert.Contains(
            "cannot be reactivated",
            exception.Message,
            StringComparison.OrdinalIgnoreCase);
    }

    private static TenantDbContext CreateDbContext()
    {
        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid().ToString())
                .Options;

        return new TenantDbContext(options);
    }

    private static DefinitionSchemaRegistry
        CreateRegistry()
    {
        return
            new DefinitionSchemaRegistry
            {
                Key =
                    "compliance.record",

                Name =
                    "Compliance Record",

                TargetType =
                    "compliance.record",

                Status =
                    "Draft",

                DraftSchemaJson =
                    """
                    {
                      "targetType": "compliance.record",
                      "versionNumber": 1,
                      "fields": []
                    }
                    """
            };
    }

    private static DefinitionSchemaVersion
        CreateVersion(
            DefinitionSchemaRegistry registry)
    {
        return
            new DefinitionSchemaVersion
            {
                DefinitionSchemaRegistryId =
                    registry.Id,

                VersionNumber =
                    1,

                TargetType =
                    registry.TargetType,

                SchemaJson =
                    """
                    {
                      "targetType": "compliance.record",
                      "versionNumber": 1,
                      "fields": []
                    }
                    """,

                Fingerprint =
                    new string('a', 64)
            };
    }

    private static TestValueGraph
        CreateValueGraph()
    {
        var registry =
            CreateRegistry();

        var version =
            CreateVersion(
                registry);

        var valueSet =
            new CustomFieldValueSet
            {
                DefinitionSchemaRegistryId =
                    registry.Id,

                TargetType =
                    registry.TargetType,

                TargetId =
                    Guid.NewGuid(),

                CurrentRevisionNumber =
                    1
            };

        var revision =
            new CustomFieldValueRevision
            {
                CustomFieldValueSetId =
                    valueSet.Id,

                DefinitionSchemaRegistryId =
                    registry.Id,

                DefinitionSchemaVersionId =
                    version.Id,

                RevisionNumber =
                    1,

                ValuesJson =
                    """
                    {
                      "system.name": "Production enclave"
                    }
                    """,

                ValuesHash =
                    new string('c', 64)
            };

        return
            new TestValueGraph(
                registry,
                version,
                valueSet,
                revision);
    }

    private sealed record TestValueGraph(
        DefinitionSchemaRegistry Registry,
        DefinitionSchemaVersion Version,
        CustomFieldValueSet ValueSet,
        CustomFieldValueRevision Revision);
}