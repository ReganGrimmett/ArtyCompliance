using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Findings;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Findings;

public sealed class FindingTenantModelTests
{
    [Fact]
    public void FindingReference_IsUniqueWithinTarget()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(AssessmentFinding))!;

        var index =
            Assert.Single(
                entity.GetIndexes(),
                candidate =>
                    candidate.IsUnique &&
                    candidate.Properties.Count == 1 &&
                    candidate.Properties[0].Name ==
                        nameof(
                            AssessmentFinding
                                .ReferenceCode));

        Assert.Equal(
            "UX_target_finding_reference",
            index.GetDatabaseName());

        Assert.DoesNotContain(
            entity.GetIndexes(),
            candidate =>
                candidate.IsUnique &&
                candidate.Properties
                    .Select(property => property.Name)
                    .SequenceEqual(
                        new[]
                        {
                            nameof(
                                AssessmentFinding
                                    .AssessmentId),
                            nameof(
                                AssessmentFinding
                                    .ReferenceCode)
                        }));
    }

    [Fact]
    public void AssessmentNode_CanHaveMultipleFindings()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(AssessmentFinding))!;

        Assert.DoesNotContain(
            entity.GetIndexes(),
            index =>
                index.IsUnique &&
                index.Properties.Any(
                    property =>
                        property.Name ==
                        nameof(
                            AssessmentFinding
                                .AssessmentFrameworkNodeId)));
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