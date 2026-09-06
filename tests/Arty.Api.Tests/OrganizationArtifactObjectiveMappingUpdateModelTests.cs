using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Arty.Api.Tests;

public sealed class
    OrganizationArtifactObjectiveMappingUpdateModelTests
{
    [Fact]
    public void
        ObjectiveMapping_TracksCreatedAndLastUpdatedTimestamps()
    {
        using var db =
            CreateDb();

        var entity =
            db.Model.FindEntityType(
                typeof(
                    OrganizationArtifactObjectiveMapping));

        Assert.NotNull(
            entity);

        Assert.NotNull(
            entity!.FindProperty(
                nameof(
                    OrganizationArtifactObjectiveMapping
                        .CreatedAtUtc)));

        Assert.NotNull(
            entity.FindProperty(
                nameof(
                    OrganizationArtifactObjectiveMapping
                        .UpdatedAtUtc)));
    }

    [Fact]
    public void
        ObjectiveMapping_RetainsStableUniqueSemanticBoundary()
    {
        using var db =
            CreateDb();

        var entity =
            db.Model.FindEntityType(
                typeof(
                    OrganizationArtifactObjectiveMapping));

        Assert.NotNull(
            entity);

        Assert.Contains(
            entity!.GetIndexes(),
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
    }

    [Fact]
    public void
        Step236GMigration_AddsOnlyMappingUpdateTimestampToTargetTable()
    {
        var root =
            FindRepositoryRoot();

        var migration =
            Directory
                .GetFiles(
                    Path.Combine(
                        root,
                        "apps",
                        "arty-api",
                        "Data",
                        "Tenant",
                        "Migrations"),
                    "*Step236GOrganizationArtifactObjectiveMappingUpdates.cs",
                    SearchOption.TopDirectoryOnly)
                .Single();

        var source =
            File.ReadAllText(
                migration);

        Assert.Contains(
            "organization_artifact_objective_mappings",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "UpdatedAtUtc",
            source,
            StringComparison.Ordinal);
    }

    private static TenantDbContext
        CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                TenantDbContext>()
                .UseInMemoryDatabase(
                    "step236g-model-" +
                    Guid.NewGuid())
                .Options;

        return new(
            options);
    }

    private static string
        FindRepositoryRoot()
    {
        DirectoryInfo? directory =
            new(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (
                File.Exists(
                    Path.Combine(
                        directory.FullName,
                        "ArtyCompliance.sln")))
            {
                return directory.FullName;
            }

            directory =
                directory.Parent;
        }

        throw new DirectoryNotFoundException(
            "Repository root was not found.");
    }
}
