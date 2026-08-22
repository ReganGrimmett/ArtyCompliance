using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Readiness;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Step184;

public sealed class Step184ReadinessPersistenceTests
{
    [Fact]
    public void V2_snapshot_fields_are_in_tenant_model()
    {
        using var db =
            CreateDb();

        var entity =
            db.Model.FindEntityType(
                typeof(
                    AssessmentReadinessSnapshot));

        Assert.NotNull(entity);

        foreach (
            var property
            in new[]
            {
                "EvidenceHealthPercent",
                "DocumentHealthPercent",
                "SspHealthPercent",
                "RequiredArtifactRequirements",
                "SatisfiedArtifactRequirements",
                "InputFingerprint",
                "IssuesJson",
                "AssessmentVersionNumberSnapshot",
                "AssessmentConcurrencyTokenSnapshot"
            })
        {
            Assert.NotNull(
                entity!.FindProperty(
                    property));
        }
    }

    [Fact]
    public async Task Readiness_snapshot_is_immutable()
    {
        await using var db =
            CreateDb();

        var snapshot =
            NewSnapshot();

        db.Set<AssessmentReadinessSnapshot>()
            .Add(snapshot);

        await db.SaveChangesAsync();

        snapshot.OverallPercent =
            1m;

        await Assert.ThrowsAsync<
            InvalidOperationException>(
                () =>
                    db.SaveChangesAsync());
    }

    [Fact]
    public async Task Readiness_history_is_immutable()
    {
        await using var db =
            CreateDb();

        var snapshot =
            NewSnapshot();

        var history =
            new AssessmentReadinessHistory
            {
                AssessmentId =
                    snapshot.AssessmentId,

                ReadinessSnapshotId =
                    snapshot.Id,

                Action =
                    "CalculatedV2",

                SnapshotJson =
                    "{}",

                ActorUserId =
                    Guid.NewGuid(),

                TargetOrganizationId =
                    Guid.NewGuid(),

                AccessPath =
                    "DirectMember"
            };

        db.Set<AssessmentReadinessSnapshot>()
            .Add(snapshot);

        db.Set<AssessmentReadinessHistory>()
            .Add(history);

        await db.SaveChangesAsync();

        history.Action =
            "Mutated";

        await Assert.ThrowsAsync<
            InvalidOperationException>(
                () =>
                    db.SaveChangesAsync());
    }

    [Fact]
    public async Task Readiness_input_change_invalidates_projection()
    {
        await using var db =
            CreateDb();

        var assessment =
            new Assessment
            {
                Name =
                    "Projection",

                Framework =
                    "CMMC",

                Level =
                    "Level 2",

                Revision =
                    "2.0",

                AssessmentType =
                    "Readiness"
            };

        db.Assessments.Add(
            assessment);

        await db.SaveChangesAsync();

        var node =
            new AssessmentFrameworkNode
            {
                AssessmentId =
                    assessment.Id,

                FrameworkNodeId =
                    Guid.NewGuid(),

                FrameworkVersionId =
                    Guid.NewGuid(),

                LogicalNodeId =
                    Guid.NewGuid(),

                NodeKey =
                    "step184",

                CanonicalType =
                    "Objective",

                DisplayType =
                    "Objective",

                Code =
                    "TEST",

                Title =
                    "Test",

                IsAssessable =
                    true,

                WorkflowState =
                    "InProgress"
            };

        db.AssessmentFrameworkNodes.Add(
            node);

        await db.SaveChangesAsync();

        assessment.ReadinessPercent =
            88m;

        await db.SaveChangesAsync();

        Assert.Equal(
            88m,
            assessment.ReadinessPercent);

        node.Determination =
            "MET";

        node.WorkflowState =
            "Determined";

        await db.SaveChangesAsync();

        Assert.Null(
            assessment.ReadinessPercent);
    }

    private static AssessmentReadinessSnapshot
        NewSnapshot() =>
        new()
        {
            AssessmentId =
                Guid.NewGuid(),

            Sequence =
                1,

            PolicyProfile =
                "ARTY-READINESS-V2",

            StatusKey =
                "Ready",

            CalculationSnapshotJson =
                "{}",

            CalculatedByUserId =
                Guid.NewGuid()
        };

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    "step184-persistence-" +
                    Guid.NewGuid())
                .Options;

        return new TenantDbContext(
            options);
    }
}