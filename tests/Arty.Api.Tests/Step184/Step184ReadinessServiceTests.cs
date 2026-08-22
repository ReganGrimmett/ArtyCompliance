using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Readiness;
using Arty.Application.Readiness;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Step184;

public sealed class Step184ReadinessServiceTests
{
    [Fact]
    public async Task Wrong_target_organization_fails_closed()
    {
        var organizationId =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        var service =
            CreateService(
                organizationId);

        var exception =
            await Assert.ThrowsAsync<
                ReadinessTenantException>(
                () =>
                    service.GetLatestAsync(
                        db,
                        Guid.NewGuid(),
                        Guid.NewGuid()));

        Assert.Equal(
            403,
            exception.StatusCode);

        Assert.Equal(
            "readiness.context.target_mismatch",
            exception.Code);
    }

    [Fact]
    public async Task Assessment_scoped_context_cannot_cross_assessment()
    {
        var organizationId =
            Guid.NewGuid();

        var allowedAssessmentId =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        var service =
            CreateService(
                organizationId,
                allowedAssessmentId);

        var exception =
            await Assert.ThrowsAsync<
                ReadinessTenantException>(
                () =>
                    service.GetLatestAsync(
                        db,
                        organizationId,
                        Guid.NewGuid()));

        Assert.Equal(
            403,
            exception.StatusCode);

        Assert.Equal(
            "readiness.context.assessment_mismatch",
            exception.Code);
    }

    [Fact]
    public async Task Finalized_assessment_cannot_be_recalculated()
    {
        var organizationId =
            Guid.NewGuid();

        var assessment =
            NewAssessment();

        assessment.IsFinalized =
            true;

        await using var db =
            CreateDb();

        db.Assessments.Add(
            assessment);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                organizationId);

        var exception =
            await Assert.ThrowsAsync<
                ReadinessTenantException>(
                () =>
                    service.CalculateAsync(
                        db,
                        organizationId,
                        assessment.Id));

        Assert.Equal(
            409,
            exception.StatusCode);

        Assert.Equal(
            "readiness.assessment.finalized",
            exception.Code);

        Assert.Empty(
            await db
                .Set<AssessmentReadinessSnapshot>()
                .ToListAsync());
    }

    [Fact]
    public async Task V2_uses_only_assessable_nodes_and_updates_projection()
    {
        var organizationId =
            Guid.NewGuid();

        var assessment =
            NewAssessment();

        await using var db =
            CreateDb();

        db.Assessments.Add(
            assessment);

        db.AssessmentFrameworkNodes.AddRange(
            NewNode(
                assessment.Id,
                isAssessable: true,
                determination: "MET"),
            NewNode(
                assessment.Id,
                isAssessable: false,
                determination: null));

        await db.SaveChangesAsync();

        var service =
            CreateService(
                organizationId);

        var result =
            await service.CalculateAsync(
                db,
                organizationId,
                assessment.Id);

        Assert.Equal(
            ReadinessPolicyProfiles.DefaultV2,
            result.PolicyProfile);

        Assert.Equal(
            100m,
            result.CompletionPercent);

        Assert.True(
            result.IsCurrent);

        Assert.Equal(
            result.OverallPercent,
            assessment.ReadinessPercent);

        var snapshot =
            Assert.Single(
                await db
                    .Set<AssessmentReadinessSnapshot>()
                    .ToListAsync());

        Assert.Equal(
            1,
            snapshot.TotalAssessmentNodes);

        Assert.Equal(
            1,
            snapshot.DeterminedAssessmentNodes);
    }

    [Fact]
    public async Task Same_input_and_policy_are_idempotent()
    {
        var organizationId =
            Guid.NewGuid();

        var assessment =
            NewAssessment();

        await using var db =
            CreateDb();

        db.Assessments.Add(
            assessment);

        db.AssessmentFrameworkNodes.Add(
            NewNode(
                assessment.Id,
                true,
                "MET"));

        await db.SaveChangesAsync();

        var service =
            CreateService(
                organizationId);

        var first =
            await service.CalculateAsync(
                db,
                organizationId,
                assessment.Id);

        var second =
            await service.CalculateAsync(
                db,
                organizationId,
                assessment.Id);

        Assert.Equal(
            first.SnapshotId,
            second.SnapshotId);

        Assert.Single(
            await db
                .Set<AssessmentReadinessSnapshot>()
                .ToListAsync());

        Assert.Single(
            await db
                .Set<AssessmentReadinessHistory>()
                .ToListAsync());
    }

    [Fact]
    public async Task Canonical_input_change_makes_snapshot_stale()
    {
        var organizationId =
            Guid.NewGuid();

        var assessment =
            NewAssessment();

        var node =
            NewNode(
                assessment.Id,
                true,
                "MET");

        await using var db =
            CreateDb();

        db.Assessments.Add(
            assessment);

        db.AssessmentFrameworkNodes.Add(
            node);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                organizationId);

        var calculated =
            await service.CalculateAsync(
                db,
                organizationId,
                assessment.Id);

        Assert.True(
            calculated.IsCurrent);

        node.Determination =
            "NOT MET";

        await db.SaveChangesAsync();

        Assert.Null(
            assessment.ReadinessPercent);

        var latest =
            await service.GetLatestAsync(
                db,
                organizationId,
                assessment.Id);

        Assert.NotNull(latest);

        Assert.False(
            latest!.IsCurrent);

        Assert.Equal(
            calculated.SnapshotId,
            latest.SnapshotId);
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    "step184-readiness-" +
                    Guid.NewGuid())
                .Options;

        return new TenantDbContext(
            options);
    }

    private static Assessment NewAssessment() =>
        new()
        {
            Name =
                "Step 184 Assessment",

            Framework =
                "CMMC",

            Level =
                "Level 2",

            Revision =
                "2.0",

            AssessmentType =
                "Readiness",

            FrameworkVersionId =
                Guid.NewGuid()
        };

    private static AssessmentFrameworkNode
        NewNode(
            Guid assessmentId,
            bool isAssessable,
            string? determination) =>
        new()
        {
            AssessmentId =
                assessmentId,

            FrameworkNodeId =
                Guid.NewGuid(),

            FrameworkVersionId =
                Guid.NewGuid(),

            LogicalNodeId =
                Guid.NewGuid(),

            NodeKey =
                "node-" +
                Guid.NewGuid()
                    .ToString("N"),

            CanonicalType =
                isAssessable
                    ? "Objective"
                    : "Domain",

            DisplayType =
                isAssessable
                    ? "Objective"
                    : "Domain",

            Code =
                "TEST",

            Title =
                "Step 184 node",

            IsAssessable =
                isAssessable,

            Determination =
                determination,

            WorkflowState =
                string.IsNullOrWhiteSpace(
                    determination)
                    ? "InProgress"
                    : "Determined"
        };

    private static ReadinessTenantService
        CreateService(
            Guid organizationId,
            Guid? assessmentId = null)
    {
        var permissions =
            new HashSet<string>(
                StringComparer.Ordinal)
            {
                ArtyPermissions.Readiness.View,
                ArtyPermissions.Readiness.Recalculate
            };

        var current =
            new ActiveSecurityContext(
                Guid.NewGuid(),
                organizationId,
                organizationId,
                assessmentId,
                AccessPath.DirectMember,
                null,
                null,
                permissions);

        return new ReadinessTenantService(
            new FakeSecurityContext(
                current));
    }

    private sealed class FakeSecurityContext
        : ICurrentSecurityContext
    {
        private readonly ActiveSecurityContext
            _current;

        public FakeSecurityContext(
            ActiveSecurityContext current)
        {
            _current =
                current;
        }

        public Task<ActiveSecurityContext?>
            GetCurrentAsync(
                CancellationToken cancellationToken =
                    default)
        {
            return Task.FromResult<
                ActiveSecurityContext?>(
                    _current);
        }
    }
}