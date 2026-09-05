using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;


namespace Arty.Api.Tests;


public sealed class ArtifactTypeTenantModelTests
{
    [Fact]
    public void
        ArtifactTypeDefinition_ModelEnforcesCanonicalIdentityAndConcurrency()
    {
        using var db =
            CreateDb();


        var entity =
            db.Model.FindEntityType(
                typeof(
                    ArtifactTypeDefinition));


        Assert.NotNull(
            entity);

        Assert.Equal(
            "artifact_type_definitions",
            entity!.GetTableName());


        var concurrency =
            entity.FindProperty(
                nameof(
                    ArtifactTypeDefinition
                        .ConcurrencyToken));


        Assert.NotNull(
            concurrency);

        Assert.True(
            concurrency!.IsConcurrencyToken);


        var stableKey =
            entity.FindProperty(
                nameof(
                    ArtifactTypeDefinition
                        .StableKey));


        Assert.NotNull(
            stableKey);

        Assert.Equal(
            128,
            stableKey!.GetMaxLength());


        var identityIndex =
            entity.GetIndexes()
                .SingleOrDefault(
                    index =>
                        index.Properties
                            .Select(
                                property =>
                                    property.Name)
                            .SequenceEqual(
                                new[]
                                {
                                    nameof(
                                        ArtifactTypeDefinition
                                            .TargetOrganizationId),

                                    nameof(
                                        ArtifactTypeDefinition
                                            .StableKey)
                                }));


        Assert.NotNull(
            identityIndex);

        Assert.True(
            identityIndex!.IsUnique);
    }


    [Fact]
    public void
        ArtifactTypeAudit_ModelUsesRestrictRelationshipAndAttributionIndexes()
    {
        using var db =
            CreateDb();


        var audit =
            db.Model.FindEntityType(
                typeof(
                    ArtifactTypeAuditEvent));


        Assert.NotNull(
            audit);

        Assert.Equal(
            "artifact_type_audit_events",
            audit!.GetTableName());


        var foreignKey =
            audit.GetForeignKeys()
                .SingleOrDefault(
                    value =>
                        value.PrincipalEntityType
                            .ClrType ==
                        typeof(
                            ArtifactTypeDefinition));


        Assert.NotNull(
            foreignKey);

        Assert.Equal(
            DeleteBehavior.Restrict,
            foreignKey!.DeleteBehavior);


        Assert.Contains(
            audit.GetIndexes(),
            index =>
                index.Properties
                    .Select(
                        property =>
                            property.Name)
                    .SequenceEqual(
                        new[]
                        {
                            nameof(
                                ArtifactTypeAuditEvent
                                    .TargetOrganizationId),

                            nameof(
                                ArtifactTypeAuditEvent
                                    .OccurredAtUtc)
                        }));


        Assert.Contains(
            audit.GetIndexes(),
            index =>
                index.Properties
                    .Select(
                        property =>
                            property.Name)
                    .SequenceEqual(
                        new[]
                        {
                            nameof(
                                ArtifactTypeAuditEvent
                                    .ArtifactTypeDefinitionId),

                            nameof(
                                ArtifactTypeAuditEvent
                                    .OccurredAtUtc)
                        }));
    }


    private static TenantDbContext
        CreateDb()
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
