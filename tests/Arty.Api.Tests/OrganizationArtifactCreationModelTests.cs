using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Arty.Api.Tests;

public sealed class OrganizationArtifactCreationModelTests
{
    [Fact]
    public void
        ObjectiveMapping_HasStableUniqueSemanticBoundary()
    {
        using var db =
            CreateDb();

        var entity =
            db.Model.FindEntityType(
                typeof(
                    OrganizationArtifactObjectiveMapping));

        Assert.NotNull(
            entity);

        Assert.Equal(
            "organization_artifact_objective_mappings",
            entity!.GetTableName());

        Assert.Contains(
            entity.GetIndexes(),
            index =>
                index.IsUnique &&
                index.Properties
                    .Select(
                        property =>
                            property.Name)
                    .SequenceEqual(
                        new[]
                        {
                            nameof(
                                OrganizationArtifactObjectiveMapping
                                    .ArtifactId),

                            nameof(
                                OrganizationArtifactObjectiveMapping
                                    .FrameworkVersionId),

                            nameof(
                                OrganizationArtifactObjectiveMapping
                                    .LogicalNodeId)
                        }));

        Assert.All(
            entity.GetForeignKeys(),
            foreignKey =>
                Assert.Equal(
                    DeleteBehavior.Restrict,
                    foreignKey.DeleteBehavior));
    }

    [Fact]
    public void
        ArtifactConfiguration_IsOneToOneAndNonDestructive()
    {
        using var db =
            CreateDb();

        var entity =
            db.Model.FindEntityType(
                typeof(
                    OrganizationArtifactConfiguration));

        Assert.NotNull(
            entity);

        Assert.Equal(
            "organization_artifact_configurations",
            entity!.GetTableName());

        Assert.Equal(
            new[]
            {
                nameof(
                    OrganizationArtifactConfiguration
                        .ArtifactId)
            },
            entity.FindPrimaryKey()!
                .Properties
                .Select(
                    property =>
                        property.Name)
                .ToArray());

        Assert.All(
            entity.GetForeignKeys(),
            foreignKey =>
                Assert.Equal(
                    DeleteBehavior.Restrict,
                    foreignKey.DeleteBehavior));
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid()
                        .ToString())
                .Options;

        return new(
            options);
    }
}
