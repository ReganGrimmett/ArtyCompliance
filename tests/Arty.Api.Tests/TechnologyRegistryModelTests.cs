using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests;

public sealed class TechnologyRegistryModelTests
{
    [Fact]
    public void StableKey_IsUniquePerTargetOrganization()
    {
        using var db = CreateDb();

        var entity =
            db.Model.FindEntityType(
                typeof(TechnologyDefinition))!;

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
                                TechnologyDefinition
                                    .TargetOrganizationId),

                            nameof(
                                TechnologyDefinition
                                    .StableKey)
                        }));
    }

    [Fact]
    public void VersionNumber_IsUniquePerDefinition()
    {
        using var db = CreateDb();

        var entity =
            db.Model.FindEntityType(
                typeof(
                    TechnologyDefinitionVersion))!;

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
                                TechnologyDefinitionVersion
                                    .TechnologyDefinitionId),

                            nameof(
                                TechnologyDefinitionVersion
                                    .VersionNumber)
                        }));
    }

    [Fact]
    public void AssessmentTechnology_BindsExactVersion()
    {
        using var db = CreateDb();

        var entity =
            db.Model.FindEntityType(
                typeof(AssessmentTechnology))!;

        Assert.NotNull(
            entity.FindProperty(
                nameof(
                    AssessmentTechnology
                        .TechnologyDefinitionVersionId)));
    }

    [Fact]
    public void PublishedVersion_IsImmutable()
    {
        using var db = CreateDb();

        var version =
            Version("Published");

        db.Add(version);
        db.SaveChanges();

        version.Name =
            "Changed";

        Assert.Throws<InvalidOperationException>(
            () => db.SaveChanges());
    }

    [Fact]
    public void RegistryAudit_IsImmutable()
    {
        using var db = CreateDb();

        var audit =
            new TechnologyRegistryAuditEvent
            {
                TargetOrganizationId =
                    Guid.NewGuid(),

                EventType =
                    "test",

                MetadataJson =
                    "{}"
            };

        db.Add(audit);
        db.SaveChanges();

        audit.EventType =
            "changed";

        Assert.Throws<InvalidOperationException>(
            () => db.SaveChanges());
    }

    [Fact]
    public void AssessmentTechnology_CannotBeDeleted()
    {
        using var db = CreateDb();

        var value =
            new AssessmentTechnology
            {
                AssessmentId =
                    Guid.NewGuid(),

                TechnologyDefinitionId =
                    Guid.NewGuid(),

                TechnologyDefinitionVersionId =
                    Guid.NewGuid(),

                DisplayNameSnapshot =
                    "Technology",

                VendorSnapshot =
                    "Vendor",

                CategoryKeySnapshot =
                    "security",

                TypeKeySnapshot =
                    "endpoint-security"
            };

        db.Add(value);
        db.SaveChanges();

        db.Remove(value);

        Assert.Throws<InvalidOperationException>(
            () => db.SaveChanges());
    }

    private static TechnologyDefinitionVersion Version(
        string state)
    {
        return new TechnologyDefinitionVersion
        {
            TechnologyDefinitionId =
                Guid.NewGuid(),

            VersionNumber =
                1,

            State =
                state,

            Name =
                "Technology",

            Vendor =
                "Vendor",

            Product =
                "Product",

            CategoryKey =
                "security",

            TypeKey =
                "endpoint-security",

            Fingerprint =
                new string('a', 64)
        };
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                TenantDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid().ToString())
                .Options;

        return new TenantDbContext(options);
    }
}