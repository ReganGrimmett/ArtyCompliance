using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Data.Tenant.Findings;
using Arty.Api.Data.Tenant.Poam;
using Arty.Api.Data.Tenant.WorkManagement;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class TargetFriendlyNumberFoundationTests
{
    [Theory]
    [InlineData(TargetFriendlyNumberPrefixes.Task, "T-000001")]
    [InlineData(TargetFriendlyNumberPrefixes.Finding, "F-000001")]
    [InlineData(TargetFriendlyNumberPrefixes.Poam, "P-000001")]
    [InlineData(TargetFriendlyNumberPrefixes.Risk, "R-000001")]
    [InlineData(TargetFriendlyNumberPrefixes.Vulnerability, "V-000001")]
    [InlineData(TargetFriendlyNumberPrefixes.ChangeReview, "CR-000001")]
    public void FormatsCanonicalPrefixes(
        string prefix,
        string expected)
    {
        Assert.Equal(
            expected,
            TargetFriendlyNumberAllocator.Format(
                prefix,
                1));
    }

    [Fact]
    public void UsesSixDigitMinimumWidth()
    {
        Assert.Equal(
            "F-000042",
            TargetFriendlyNumberAllocator.Format(
                TargetFriendlyNumberPrefixes.Finding,
                42));
    }

    [Fact]
    public void AllowsSequenceGrowthWithoutRenumbering()
    {
        Assert.Equal(
            "T-1000000",
            TargetFriendlyNumberAllocator.Format(
                TargetFriendlyNumberPrefixes.Task,
                1_000_000));
    }

    [Fact]
    public void RejectsNonPositiveSequenceValues()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () =>
                TargetFriendlyNumberAllocator.Format(
                    TargetFriendlyNumberPrefixes.Task,
                    0));
    }

    [Fact]
    public void RejectsUnknownPrefixes()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () =>
                TargetFriendlyNumberAllocator.Format(
                    "UNKNOWN",
                    1));
    }

    [Fact]
    public void RegistryContainsExactlyTheSevenCanonicalPrefixes()
    {
        Assert.Equal(
            7,
            TargetFriendlyNumberPrefixes.All.Count);

        Assert.Equal(
            new[]
            {
                "CR",
                "F",
                "P",
                "R",
                "SR",
                "T",
                "V"
            },
            TargetFriendlyNumberPrefixes.All
                .OrderBy(
                    value => value,
                    StringComparer.Ordinal)
                .ToArray());
    }

    [Fact]
    public void TenantModelContainsTargetFriendlyNumberSequence()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(TargetFriendlyNumberSequence));

        Assert.NotNull(entity);
        Assert.Equal(
            "Prefix",
            Assert.Single(
                entity!.FindPrimaryKey()!
                    .Properties)
                .Name);

        Assert.NotNull(
            entity.FindProperty(
                nameof(
                    TargetFriendlyNumberSequence
                        .NextValue)));
    }

    [Fact]
    public void FindingReferenceIsTargetUnique()
    {
        using var db =
            CreateDbContext();

        AssertTargetUniqueIndex(
            db,
            typeof(AssessmentFinding),
            nameof(AssessmentFinding.ReferenceCode),
            "UX_target_finding_reference");
    }

    [Fact]
    public void PoamPlanKeyIsTargetUnique()
    {
        using var db =
            CreateDbContext();

        AssertTargetUniqueIndex(
            db,
            typeof(AssessmentPoamPlan),
            nameof(AssessmentPoamPlan.PlanKey),
            "UX_target_poam_plan_key");
    }

    [Fact]
    public void WorkItemKeyIsTargetUnique()
    {
        using var db =
            CreateDbContext();

        AssertTargetUniqueIndex(
            db,
            typeof(AssessmentWorkItem),
            nameof(AssessmentWorkItem.WorkItemKey),
            "UX_target_work_item_key");
    }

    private static void AssertTargetUniqueIndex(
        TenantDbContext db,
        Type entityType,
        string propertyName,
        string databaseName)
    {
        var entity =
            db.Model.FindEntityType(
                entityType);

        Assert.NotNull(entity);

        var index =
            Assert.Single(
                entity!.GetIndexes(),
                candidate =>
                    candidate.Properties.Count == 1 &&
                    candidate.Properties[0].Name ==
                        propertyName);

        Assert.True(
            index.IsUnique);

        Assert.Equal(
            databaseName,
            index.GetDatabaseName());
    }

    private static TenantDbContext CreateDbContext()
    {
        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase(
                    $"target-friendly-number-{Guid.NewGuid():N}")
                .Options;

        return new TenantDbContext(
            options);
    }
}