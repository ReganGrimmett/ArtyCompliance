using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Frameworks;
using Arty.Api.Data.Tenant.Frameworks.Reconciliation;
using Arty.Application.Frameworks;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Frameworks;

public sealed class
    CmmcCorrectedFrameworkActivationTests
{
    [Fact]
    public async Task
        Activate_publishes_candidate_and_moves_only_current_pointer()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var ready =
            await SeedReadyAsync(
                db,
                organizationId);

        var assessment =
            BuildAssessment(
                ready.FrameworkId,
                ready.SourceVersionId,
                finalized: false);

        db.Assessments.Add(
            assessment);

        await db.SaveChangesAsync();

        var result =
            await CmmcCorrectedFrameworkActivationService
                .ActivateAsync(
                    db,
                    organizationId,
                    Actor(
                        organizationId));

        Assert.True(
            result.Activated);

        Assert.Equal(
            ready.SourceVersionId,
            result.PreviousFrameworkVersionId);

        Assert.Equal(
            CmmcCorrectedFrameworkCandidateStager
                .CandidateVersionId,
            result.CurrentFrameworkVersionId);

        Assert.Equal(
            1,
            result.ExistingPinnedAssessmentCount);

        Assert.Equal(
            1,
            result.ExistingMutableAssessmentCount);

        var framework =
            await db.Frameworks
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                        ready.FrameworkId);

        Assert.Equal(
            CmmcCorrectedFrameworkCandidateStager
                .CandidateVersionId,
            framework.CurrentPublishedVersionId);

        Assert.Equal(
            CmmcCorrectedFrameworkActivationService
                .ActivatedFrameworkToken,
            framework.ConcurrencyToken);

        var source =
            await db.FrameworkVersions
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                        ready.SourceVersionId);

        Assert.Equal(
            FrameworkVersionStatuses.Published,
            source.Status);

        var candidate =
            await db.FrameworkVersions
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                        CmmcCorrectedFrameworkCandidateStager
                            .CandidateVersionId);

        Assert.Equal(
            FrameworkVersionStatuses.Published,
            candidate.Status);

        Assert.Equal(
            CmmcCorrectedFrameworkActivationService
                .ActivatedCandidateVersionToken,
            candidate.ConcurrencyToken);

        var persistedAssessment =
            await db.Assessments
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                        assessment.Id);

        Assert.Equal(
            ready.SourceVersionId,
            persistedAssessment.FrameworkVersionId);

        Assert.Equal(
            1,
            await db.FrameworkAuditEvents
                .CountAsync(
                    value =>
                        value.EventType ==
                        "framework.authoritative.corrected_candidate_activated"));
    }

    [Fact]
    public async Task
        Activate_is_idempotent_after_success()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        await SeedReadyAsync(
            db,
            organizationId);

        var first =
            await CmmcCorrectedFrameworkActivationService
                .ActivateAsync(
                    db,
                    organizationId,
                    Actor(
                        organizationId));

        var second =
            await CmmcCorrectedFrameworkActivationService
                .ActivateAsync(
                    db,
                    organizationId,
                    Actor(
                        organizationId));

        Assert.True(
            first.Activated);

        Assert.False(
            second.Activated);

        Assert.Equal(
            first.CurrentFrameworkVersionId,
            second.CurrentFrameworkVersionId);

        Assert.Equal(
            first.SemanticFingerprint,
            second.SemanticFingerprint);

        Assert.Equal(
            1,
            await db.FrameworkAuditEvents
                .CountAsync(
                    value =>
                        value.EventType ==
                        "framework.authoritative.corrected_candidate_activated"));
    }

    [Fact]
    public async Task
        Activate_fails_closed_when_candidate_has_assessment_reference()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var ready =
            await SeedReadyAsync(
                db,
                organizationId);

        db.Assessments.Add(
            BuildAssessment(
                ready.FrameworkId,
                CmmcCorrectedFrameworkCandidateStager
                    .CandidateVersionId,
                finalized: false));

        await db.SaveChangesAsync();

        var exception =
            await Assert.ThrowsAsync<
                InvalidOperationException>(
                    () =>
                        CmmcCorrectedFrameworkActivationService
                            .ActivateAsync(
                                db,
                                organizationId,
                                Actor(
                                    organizationId)));

        Assert.Contains(
            "already has Assessment references",
            exception.Message,
            StringComparison.Ordinal);

        var framework =
            await db.Frameworks
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                        ready.FrameworkId);

        Assert.Equal(
            ready.SourceVersionId,
            framework.CurrentPublishedVersionId);
    }

    [Fact]
    public async Task
        Synchronizer_accepts_activated_corrected_candidate()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        await SeedReadyAsync(
            db,
            organizationId);

        await CmmcCorrectedFrameworkActivationService
            .ActivateAsync(
                db,
                organizationId,
                Actor(
                    organizationId));

        var changed =
            await BuiltInCmmcFrameworkSynchronizer
                .SynchronizeAsync(
                    db,
                    organizationId);

        Assert.Equal(
            0,
            changed);

        var framework =
            await db.Frameworks
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Code ==
                        CmmcCorrectedFrameworkCandidateStager
                            .FrameworkCode);

        Assert.Equal(
            CmmcCorrectedFrameworkCandidateStager
                .CandidateVersionId,
            framework.CurrentPublishedVersionId);
    }

    [Fact]
    public async Task
        Synchronization_verifier_accepts_activated_corrected_candidate()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        await SeedReadyAsync(
            db,
            organizationId);

        await CmmcCorrectedFrameworkActivationService
            .ActivateAsync(
                db,
                organizationId,
                Actor(
                    organizationId));

        await BuiltInCmmcFrameworkSynchronizationVerifier
            .VerifyAsync(
                db,
                organizationId);
    }

    private static async Task<ReadyState>
        SeedReadyAsync(
            TenantDbContext db,
            Guid organizationId)
    {
        await BuiltInCmmcFrameworkSynchronizer
            .SynchronizeAsync(
                db,
                organizationId);

        var framework =
            await db.Frameworks
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Code ==
                        CmmcCorrectedFrameworkCandidateStager
                            .FrameworkCode);

        var sourceVersionId =
            Assert.IsType<Guid>(
                framework.CurrentPublishedVersionId);

        await CmmcCorrectedFrameworkCandidateStager
            .StageAsync(
                db,
                organizationId);

        await CmmcDownstreamRelationshipReconciliationService
            .ReconcileAsync(
                db,
                organizationId);

        return new(
            framework.Id,
            sourceVersionId);
    }

    private static Assessment BuildAssessment(
        Guid frameworkId,
        Guid frameworkVersionId,
        bool finalized) =>
        new()
        {
            Name =
                "Step 238G activation test",

            FrameworkId =
                frameworkId,

            FrameworkVersionId =
                frameworkVersionId,

            Framework =
                "CMMC",

            Level =
                "L2",

            Revision =
                "Rev 2",

            AssessmentType =
                "Internal",

            Status =
                finalized
                    ? "Completed"
                    : "In Progress",

            IsFinalized =
                finalized
        };

    private static
        CmmcCorrectedFrameworkActivationActor
        Actor(
            Guid organizationId) =>
        new(
            Guid.NewGuid(),
            organizationId,
            "DirectMember",
            null,
            null);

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

    private sealed record ReadyState(
        Guid FrameworkId,
        Guid SourceVersionId);
}