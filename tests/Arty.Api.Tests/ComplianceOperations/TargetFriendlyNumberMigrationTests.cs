using Arty.Api.Data.Tenant.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Xunit;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class TargetFriendlyNumberMigrationTests
{
    [Fact]
    public void Up_HasExpectedHardenedOperationOrder()
    {
        var operations =
            new Step240B3TargetFriendlyNumberFoundation()
                .UpOperations;

        Assert.Equal(
            9,
            operations.Count);

        Assert.IsType<SqlOperation>(operations[0]);
        Assert.IsType<DropIndexOperation>(operations[1]);
        Assert.IsType<DropIndexOperation>(operations[2]);
        Assert.IsType<DropIndexOperation>(operations[3]);
        Assert.IsType<CreateTableOperation>(operations[4]);
        Assert.IsType<SqlOperation>(operations[5]);
        Assert.IsType<CreateIndexOperation>(operations[6]);
        Assert.IsType<CreateIndexOperation>(operations[7]);
        Assert.IsType<CreateIndexOperation>(operations[8]);
    }

    [Fact]
    public void HardenedSql_RemainsTransactional()
    {
        var operations =
            new Step240B3TargetFriendlyNumberFoundation()
                .UpOperations
                .OfType<SqlOperation>()
                .ToArray();

        Assert.Equal(
            2,
            operations.Length);

        Assert.All(
            operations,
            operation =>
                Assert.False(
                    operation.SuppressTransaction));
    }

    [Fact]
    public void CollisionGuard_CoversAllThreeIdentifierDomains()
    {
        var sql =
            Assert.IsType<SqlOperation>(
                new Step240B3TargetFriendlyNumberFoundation()
                    .UpOperations[0])
                .Sql;

        Assert.Contains(
            "GROUP BY \"ReferenceCode\"",
            sql);

        Assert.Contains(
            "GROUP BY \"PlanKey\"",
            sql);

        Assert.Contains(
            "GROUP BY \"WorkItemKey\"",
            sql);
    }

    [Fact]
    public void CollisionGuard_FailsClosedWithUniqueViolation()
    {
        var sql =
            Assert.IsType<SqlOperation>(
                new Step240B3TargetFriendlyNumberFoundation()
                    .UpOperations[0])
                .Sql;

        Assert.Equal(
            3,
            CountOccurrences(
                sql,
                "ERRCODE = '23505'"));

        Assert.Contains(
            "duplicate ReferenceCode values exist",
            sql);

        Assert.Contains(
            "duplicate PlanKey values exist",
            sql);

        Assert.Contains(
            "duplicate WorkItemKey values exist",
            sql);
    }

    [Fact]
    public void SequenceBackfill_InitializesTaskFindingAndPoamOnly()
    {
        var sql =
            Assert.IsType<SqlOperation>(
                new Step240B3TargetFriendlyNumberFoundation()
                    .UpOperations[5])
                .Sql;

        Assert.Contains("'T'", sql);
        Assert.Contains("'F'", sql);
        Assert.Contains("'P'", sql);

        Assert.DoesNotContain("'R'", sql);
        Assert.DoesNotContain("'V'", sql);
        Assert.DoesNotContain("'CR'", sql);
    }

    [Fact]
    public void SequenceBackfill_UsesExistingNumericMaxima()
    {
        var sql =
            Assert.IsType<SqlOperation>(
                new Step240B3TargetFriendlyNumberFoundation()
                    .UpOperations[5])
                .Sql;

        Assert.Contains(
            "WHERE \"WorkItemKey\" ~ '^T-[0-9]+$'",
            sql);

        Assert.Contains(
            "WHERE \"ReferenceCode\" ~ '^F-[0-9]+$'",
            sql);

        Assert.Contains(
            "WHERE \"PlanKey\" ~ '^P-[0-9]+$'",
            sql);

        Assert.Contains(
            "::numeric > 0",
            sql);
    }

    [Fact]
    public void SequenceBackfill_DoesNotRenumberHistoricalObjects()
    {
        var sql =
            Assert.IsType<SqlOperation>(
                new Step240B3TargetFriendlyNumberFoundation()
                    .UpOperations[5])
                .Sql;

        Assert.DoesNotContain(
            "UPDATE assessment_work_items",
            sql);

        Assert.DoesNotContain(
            "UPDATE assessment_findings",
            sql);

        Assert.DoesNotContain(
            "UPDATE assessment_poam_plans",
            sql);
    }

    [Fact]
    public void Up_CreatesTargetGlobalUniqueIndexes()
    {
        var indexes =
            new Step240B3TargetFriendlyNumberFoundation()
                .UpOperations
                .OfType<CreateIndexOperation>()
                .OrderBy(
                    operation =>
                        operation.Name,
                    StringComparer.Ordinal)
                .ToArray();

        Assert.Equal(
            3,
            indexes.Length);

        Assert.All(
            indexes,
            operation =>
            {
                Assert.True(
                    operation.IsUnique);

                Assert.Single(
                    operation.Columns);
            });

        Assert.Equal(
            new[]
            {
                "UX_target_finding_reference",
                "UX_target_poam_plan_key",
                "UX_target_work_item_key"
            },
            indexes
                .Select(
                    operation =>
                        operation.Name)
                .ToArray());
    }

    [Fact]
    public void Down_RestoresAssessmentScopedIdentifierIndexes()
    {
        var indexes =
            new Step240B3TargetFriendlyNumberFoundation()
                .DownOperations
                .OfType<CreateIndexOperation>()
                .OrderBy(
                    operation =>
                        operation.Name,
                    StringComparer.Ordinal)
                .ToArray();

        Assert.Equal(
            3,
            indexes.Length);

        Assert.All(
            indexes,
            operation =>
            {
                Assert.True(
                    operation.IsUnique);

                Assert.Equal(
                    2,
                    operation.Columns.Length);

                Assert.Equal(
                    "AssessmentId",
                    operation.Columns[0]);
            });

        Assert.Equal(
            new[]
            {
                "PlanKey",
                "ReferenceCode",
                "WorkItemKey"
            },
            indexes
                .Select(
                    operation =>
                        operation.Columns[1])
                .OrderBy(
                    value =>
                        value,
                    StringComparer.Ordinal)
                .ToArray());
    }

    private static int CountOccurrences(
        string value,
        string marker)
    {
        var count = 0;
        var offset = 0;

        while (true)
        {
            var found =
                value.IndexOf(
                    marker,
                    offset,
                    StringComparison.Ordinal);

            if (found < 0)
            {
                return count;
            }

            count++;

            offset =
                found +
                marker.Length;
        }
    }
}