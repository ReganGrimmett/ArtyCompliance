using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Poam;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Poam;

public sealed class PoamLineageModelTests
{
    [Fact]
    public void CloseoutAttempt_IsUniqueWithinPlan()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(
                    AssessmentPoamCloseoutAssessment))!;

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
                                AssessmentPoamCloseoutAssessment
                                    .PlanId),
                            nameof(
                                AssessmentPoamCloseoutAssessment
                                    .AttemptNumber)
                        }));
    }

    [Fact]
    public void CloseoutItem_IsUniqueWithinAttempt()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(
                    AssessmentPoamCloseoutItemResult))!;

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
                                AssessmentPoamCloseoutItemResult
                                    .CloseoutAssessmentId),
                            nameof(
                                AssessmentPoamCloseoutItemResult
                                    .PoamItemId)
                        }));
    }

    [Fact]
    public void EvidenceLink_PinsTargetVersion()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(
                    AssessmentPoamEvidenceLink))!;

        Assert.NotNull(
            entity.FindProperty(
                nameof(
                    AssessmentPoamEvidenceLink
                        .TargetVersionId)));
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