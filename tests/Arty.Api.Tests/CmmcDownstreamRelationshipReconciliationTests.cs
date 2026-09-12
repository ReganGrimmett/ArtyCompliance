using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Frameworks;
using Arty.Api.Data.Tenant.Frameworks.Reconciliation;
using Arty.Application.Frameworks;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Frameworks;

public sealed class
    CmmcDownstreamRelationshipReconciliationTests
{
    [Fact]
    public async Task
        Reconcile_creates_semantic_bridge_without_activation()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        await SeedCandidateAsync(
            db,
            organizationId);

        var frameworkBefore =
            await db.Frameworks
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Code ==
                        "CMMC-L2-R2");

        var sourceVersionId =
            Assert.IsType<Guid>(
                frameworkBefore
                    .CurrentPublishedVersionId);

        var result =
            await CmmcDownstreamRelationshipReconciliationService
                .ReconcileAsync(
                    db,
                    organizationId);

        Assert.True(
            result.BridgeCreated);

        Assert.Equal(
            sourceVersionId,
            result.SourceFrameworkVersionId);

        Assert.Equal(
            CmmcCorrectedFrameworkCandidateStager
                .CandidateVersionId,
            result.TargetFrameworkVersionId);

        Assert.Equal(
            444,
            result.SourceNodeCount);

        Assert.Equal(
            444,
            result.TargetNodeCount);

        Assert.Equal(
            444,
            result.MatchedLogicalNodeCount);

        Assert.Equal(
            64,
            result.SemanticFingerprint.Length);

        var bridge =
            await db.Set<
                    FrameworkVersionSemanticBridge>()
                .SingleAsync();

        Assert.Equal(
            FrameworkVersionSemanticRelationshipTypes
                .SemanticEquivalent,
            bridge.RelationshipType);

        Assert.Equal(
            result.SemanticFingerprint,
            bridge.SemanticFingerprint);

        var frameworkAfter =
            await db.Frameworks
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                        result.FrameworkId);

        Assert.Equal(
            sourceVersionId,
            frameworkAfter
                .CurrentPublishedVersionId);

        var target =
            await db.FrameworkVersions
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                        CmmcCorrectedFrameworkCandidateStager
                            .CandidateVersionId);

        Assert.Equal(
            FrameworkVersionStatuses.Draft,
            target.Status);
    }

    [Fact]
    public async Task
        Reconcile_is_idempotent()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        await SeedCandidateAsync(
            db,
            organizationId);

        var first =
            await CmmcDownstreamRelationshipReconciliationService
                .ReconcileAsync(
                    db,
                    organizationId);

        var second =
            await CmmcDownstreamRelationshipReconciliationService
                .ReconcileAsync(
                    db,
                    organizationId);

        Assert.True(
            first.BridgeCreated);

        Assert.False(
            second.BridgeCreated);

        Assert.Equal(
            first.SemanticFingerprint,
            second.SemanticFingerprint);

        Assert.Equal(
            1,
            await db.Set<
                    FrameworkVersionSemanticBridge>()
                .CountAsync());

        Assert.Equal(
            1,
            await db.FrameworkAuditEvents
                .CountAsync(
                    value =>
                        value.EventType ==
                        "framework.version.downstream_reconciliation_validated"));
    }

    [Fact]
    public async Task
        Reconcile_fails_closed_on_semantic_node_drift()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        await SeedCandidateAsync(
            db,
            organizationId);

        var targetNode =
            await db.FrameworkNodes
                .SingleAsync(
                    node =>
                        node.FrameworkVersionId ==
                            CmmcCorrectedFrameworkCandidateStager
                                .CandidateVersionId &&
                        node.Code ==
                            "AC.L2-3.1.1[a]");

        targetNode.IsAssessable =
            !targetNode.IsAssessable;

        await db.SaveChangesAsync();

        var exception =
            await Assert.ThrowsAsync<
                InvalidOperationException>(
                    () =>
                        CmmcDownstreamRelationshipReconciliationService
                            .ReconcileAsync(
                                db,
                                organizationId));

        Assert.Contains(
            "semantic drift",
            exception.Message,
            StringComparison.OrdinalIgnoreCase);

        Assert.Equal(
            0,
            await db.Set<
                    FrameworkVersionSemanticBridge>()
                .CountAsync());
    }

    [Fact]
    public async Task
        Reconcile_preserves_source_pinned_assessment()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        await SeedCandidateAsync(
            db,
            organizationId);

        var framework =
            await db.Frameworks
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Code ==
                        "CMMC-L2-R2");

        var sourceVersionId =
            Assert.IsType<Guid>(
                framework
                    .CurrentPublishedVersionId);

        var assessment =
            new Assessment
            {
                Name =
                    "Step 238F pinned assessment",

                FrameworkId =
                    framework.Id,

                FrameworkVersionId =
                    sourceVersionId,

                Framework =
                    "CMMC",

                Level =
                    "L2",

                Revision =
                    "Rev 2",

                AssessmentType =
                    "Internal",

                Status =
                    "In Progress",

                IsFinalized =
                    false
            };

        db.Assessments.Add(
            assessment);

        await db.SaveChangesAsync();

        var result =
            await CmmcDownstreamRelationshipReconciliationService
                .ReconcileAsync(
                    db,
                    organizationId);

        Assert.Equal(
            1,
            result.SourceAssessmentCount);

        Assert.Equal(
            1,
            result.MutableSourceAssessmentCount);

        Assert.Equal(
            0,
            result.FinalizedSourceAssessmentCount);

        Assert.Equal(
            0,
            result.CandidateAssessmentCount);

        var persisted =
            await db.Assessments
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                        assessment.Id);

        Assert.Equal(
            sourceVersionId,
            persisted.FrameworkVersionId);
    }

    [Fact]
    public async Task
        Reconcile_rejects_candidate_assessment_before_activation()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        await SeedCandidateAsync(
            db,
            organizationId);

        var framework =
            await db.Frameworks
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Code ==
                        "CMMC-L2-R2");

        db.Assessments.Add(
            new Assessment
            {
                Name =
                    "Invalid pre-activation candidate assessment",

                FrameworkId =
                    framework.Id,

                FrameworkVersionId =
                    CmmcCorrectedFrameworkCandidateStager
                        .CandidateVersionId,

                Framework =
                    "CMMC",

                Level =
                    "L2",

                Revision =
                    "Rev 2",

                AssessmentType =
                    "Internal",

                Status =
                    "In Progress"
            });

        await db.SaveChangesAsync();

        var exception =
            await Assert.ThrowsAsync<
                InvalidOperationException>(
                    () =>
                        CmmcDownstreamRelationshipReconciliationService
                            .ReconcileAsync(
                                db,
                                organizationId));

        Assert.Contains(
            "already has Assessment references",
            exception.Message,
            StringComparison.Ordinal);

        Assert.Equal(
            0,
            await db.Set<
                    FrameworkVersionSemanticBridge>()
                .CountAsync());
    }

    private static async Task SeedCandidateAsync(
        TenantDbContext db,
        Guid organizationId)
    {
        await BuiltInCmmcFrameworkSynchronizer
            .SynchronizeAsync(
                db,
                organizationId);

        await CmmcCorrectedFrameworkCandidateStager
            .StageAsync(
                db,
                organizationId);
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

        return new TenantDbContext(
            options);
    }
}