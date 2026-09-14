using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Poam;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Poam;

public sealed class PoamTenantModelTests
{
    [Fact]
    public void PlanKey_IsUniqueWithinTarget()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(AssessmentPoamPlan))!;

        var index =
            Assert.Single(
                entity.GetIndexes(),
                candidate =>
                    candidate.IsUnique &&
                    candidate.Properties.Count == 1 &&
                    candidate.Properties[0].Name ==
                        nameof(
                            AssessmentPoamPlan
                                .PlanKey));

        Assert.Equal(
            "UX_target_poam_plan_key",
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
                                AssessmentPoamPlan
                                    .AssessmentId),
                            nameof(
                                AssessmentPoamPlan
                                    .PlanKey)
                        }));
    }

    [Fact]
    public void MilestoneSequence_IsUniqueWithinPoamItem()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(AssessmentPoamMilestone))!;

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
                                AssessmentPoamMilestone
                                    .PoamItemId),

                            nameof(
                                AssessmentPoamMilestone
                                    .Sequence)
                        }));
    }

    [Fact]
    public void PoamItem_CanReferenceFindingAndAssessmentNode()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(AssessmentPoamItem))!;

        Assert.Contains(
            entity.GetForeignKeys(),
            key =>
                key.Properties.Any(
                    property =>
                        property.Name ==
                        nameof(
                            AssessmentPoamItem
                                .FindingId)));

        Assert.Contains(
            entity.GetForeignKeys(),
            key =>
                key.Properties.Any(
                    property =>
                        property.Name ==
                        nameof(
                            AssessmentPoamItem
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