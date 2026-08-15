using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Readiness;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Readiness;

public sealed class ReadinessTenantModelTests
{
    [Fact]
    public void SnapshotSequence_IsUniquePerAssessment()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(
                    AssessmentReadinessSnapshot))!;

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
                                AssessmentReadinessSnapshot
                                    .AssessmentId),

                            nameof(
                                AssessmentReadinessSnapshot
                                    .Sequence)
                        }));
    }

    [Fact]
    public void HistoryReferencesSnapshot()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(
                    AssessmentReadinessHistory))!;

        Assert.Contains(
            entity.GetForeignKeys(),
            key =>
                key.Properties.Any(
                    property =>
                        property.Name ==
                        nameof(
                            AssessmentReadinessHistory
                                .ReadinessSnapshotId)));
    }

    private static TenantDbContext
        CreateDbContext()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid().ToString())
                .Options;

        return new TenantDbContext(
            options);
    }
}