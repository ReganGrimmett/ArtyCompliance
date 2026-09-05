using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Arty.Api.Tests;

public sealed class
    OrganizationArtifactApplicabilitySelectionModelTests
{
    [Fact]
    public void
        SelectionPersistence_IsUniqueIndexedAndNonDestructive()
    {
        using var db =
            CreateDb();

        var entity =
            db.Model.FindEntityType(
                typeof(
                    OrganizationArtifactApplicabilitySelection));

        Assert.NotNull(
            entity);

        Assert.Equal(
            "organization_artifact_applicability_selections",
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
                                OrganizationArtifactApplicabilitySelection
                                    .ArtifactId),

                            nameof(
                                OrganizationArtifactApplicabilitySelection
                                    .ArtifactApplicabilityDefinitionId),

                            nameof(
                                OrganizationArtifactApplicabilitySelection
                                    .ArtifactApplicabilityValueId)
                        }));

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
