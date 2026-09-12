using Arty.Application.Artimation.Evidence;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Frameworks;
using Arty.Api.Data.Tenant.Frameworks.Reconciliation;
using Arty.Api.Services;
using Arty.Application.Frameworks;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Frameworks;

public sealed class
    CmmcAssessmentFrameworkMigrationTests
{
    [Fact]
    public async Task
        Eligible_assessment_migrates_without_replacing_assessment_node_ids()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var state =
            await SeedActivatedAssessmentAsync(
                db,
                organizationId);

        var nodeBefore =
            state.Assessment.FrameworkNodes
                .First(
                    value =>
                        value.CanonicalType ==
                        FrameworkNodeTypes.Objective);

        var nodeId =
            nodeBefore.Id;

        var logicalNodeId =
            nodeBefore.LogicalNodeId;

        var previousFrameworkNodeId =
            nodeBefore.FrameworkNodeId;

        var operationalUpdatedBy =
            Guid.NewGuid();

        var operationalUpdatedAt =
            DateTime.UtcNow.AddMinutes(-10);

        nodeBefore.Determination =
            "Met";

        nodeBefore.WorkflowState =
            "Met";

        nodeBefore.ResponsibilityType =
            "Customer";

        nodeBefore.SharedResponsibilityNotes =
            "Preserve this operational state.";

        nodeBefore.ScoreContribution =
            1m;

        nodeBefore.UpdatedByUserId =
            operationalUpdatedBy;

        nodeBefore.UpdatedAtUtc =
            operationalUpdatedAt;

        await db.SaveChangesAsync();

        var result =
            await CmmcAssessmentFrameworkMigrationService
                .MigrateAsync(
                    db,
                    Command(
                        organizationId,
                        state.Assessment));

        Assert.True(
            result.Migrated);

        Assert.Equal(
            444,
            result.MigratedNodeCount);

        Assert.Equal(
            444,
            result.PreservedAssessmentFrameworkNodeIdCount);

        var assessmentAfter =
            await db.Assessments
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                        state.Assessment.Id);

        Assert.Equal(
            CmmcCorrectedFrameworkCandidateStager
                .CandidateVersionId,
            assessmentAfter.FrameworkVersionId);

        var nodeAfter =
            await db.AssessmentFrameworkNodes
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                        nodeId);

        Assert.Equal(
            nodeId,
            nodeAfter.Id);

        Assert.Equal(
            logicalNodeId,
            nodeAfter.LogicalNodeId);

        Assert.NotEqual(
            previousFrameworkNodeId,
            nodeAfter.FrameworkNodeId);

        Assert.Equal(
            CmmcCorrectedFrameworkCandidateStager
                .CandidateVersionId,
            nodeAfter.FrameworkVersionId);

        Assert.Equal(
            "Met",
            nodeAfter.Determination);

        Assert.Equal(
            "Met",
            nodeAfter.WorkflowState);

        Assert.Equal(
            "Customer",
            nodeAfter.ResponsibilityType);

        Assert.Equal(
            "Preserve this operational state.",
            nodeAfter.SharedResponsibilityNotes);

        Assert.Equal(
            1m,
            nodeAfter.ScoreContribution);

        Assert.Equal(
            operationalUpdatedBy,
            nodeAfter.UpdatedByUserId);

        Assert.Equal(
            operationalUpdatedAt,
            nodeAfter.UpdatedAtUtc);

        var targetNode =
            await db.FrameworkNodes
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.FrameworkVersionId ==
                            CmmcCorrectedFrameworkCandidateStager
                                .CandidateVersionId &&
                        value.LogicalNodeId ==
                            logicalNodeId);

        Assert.Equal(
            targetNode.Id,
            nodeAfter.FrameworkNodeId);

        Assert.Equal(
            targetNode.Title,
            nodeAfter.Title);

        Assert.Equal(
            1,
            await db.AssessmentRevisions
                .CountAsync(
                    value =>
                        value.AssessmentId ==
                            state.Assessment.Id &&
                        value.EventType ==
                            "FrameworkVersionMigrated"));
    }

    [Fact]
    public async Task
        Finalized_assessment_remains_exact_version_pinned()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var state =
            await SeedActivatedAssessmentAsync(
                db,
                organizationId);

        /*
         * Test-only tracked lifecycle state. Do not call SaveChanges
         * here: persisted finalization is governed by the existing
         * Assessment workflow transition/revision contract.
         */
        state.Assessment.IsFinalized =
            true;

        state.Assessment.Status =
            "Completed";

        var exception =
            await Assert.ThrowsAsync<
                CmmcAssessmentFrameworkMigrationValidationException>(
                    () =>
                        CmmcAssessmentFrameworkMigrationService
                            .MigrateAsync(
                                db,
                                Command(
                                    organizationId,
                                    state.Assessment)));

        Assert.Equal(
            "cmmc_assessment_migration.finalized_assessment",
            exception.Code);

        Assert.Equal(
            state.SourceFrameworkVersionId,
            state.Assessment.FrameworkVersionId);
    }

    [Fact]
    public async Task
        Archived_assessment_remains_exact_version_pinned()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var state =
            await SeedActivatedAssessmentAsync(
                db,
                organizationId);

        /*
         * Test-only tracked lifecycle state. Persisted archive
         * transitions remain owned by AssessmentWorkflowTenantService.
         */
        state.Assessment.WorkflowState =
            "Archived";

        var exception =
            await Assert.ThrowsAsync<
                CmmcAssessmentFrameworkMigrationValidationException>(
                    () =>
                        CmmcAssessmentFrameworkMigrationService
                            .MigrateAsync(
                                db,
                                Command(
                                    organizationId,
                                    state.Assessment)));

        Assert.Equal(
            "cmmc_assessment_migration.archived_assessment",
            exception.Code);

        Assert.Equal(
            state.SourceFrameworkVersionId,
            state.Assessment.FrameworkVersionId);
    }

    [Fact]
    public async Task
        Stale_assessment_concurrency_token_is_rejected()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var state =
            await SeedActivatedAssessmentAsync(
                db,
                organizationId);

        var command =
            Command(
                organizationId,
                state.Assessment) with
            {
                ExpectedConcurrencyToken =
                    Guid.NewGuid()
            };

        await Assert.ThrowsAsync<
            CmmcAssessmentFrameworkMigrationConcurrencyException>(
                () =>
                    CmmcAssessmentFrameworkMigrationService
                        .MigrateAsync(
                            db,
                            command));

        Assert.Equal(
            state.SourceFrameworkVersionId,
            state.Assessment.FrameworkVersionId);
    }

    [Fact]
    public async Task
        Assessment_cannot_migrate_before_corrected_framework_activation()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var state =
            await SeedStagedAssessmentAsync(
                db,
                organizationId);

        var exception =
            await Assert.ThrowsAsync<
                CmmcAssessmentFrameworkMigrationValidationException>(
                    () =>
                        CmmcAssessmentFrameworkMigrationService
                            .MigrateAsync(
                                db,
                                Command(
                                    organizationId,
                                    state.Assessment)));

        Assert.Equal(
            "cmmc_assessment_migration.activation_required",
            exception.Code);

        Assert.Equal(
            state.SourceFrameworkVersionId,
            state.Assessment.FrameworkVersionId);
    }

    [Fact]
    public async Task
        Migration_is_idempotent_with_current_concurrency_token()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var state =
            await SeedActivatedAssessmentAsync(
                db,
                organizationId);

        var first =
            await CmmcAssessmentFrameworkMigrationService
                .MigrateAsync(
                    db,
                    Command(
                        organizationId,
                        state.Assessment));

        var assessmentAfter =
            await db.Assessments
                .SingleAsync(
                    value =>
                        value.Id ==
                        state.Assessment.Id);

        var versionAfterFirst =
            assessmentAfter.VersionNumber;

        var second =
            await CmmcAssessmentFrameworkMigrationService
                .MigrateAsync(
                    db,
                    Command(
                        organizationId,
                        assessmentAfter));

        Assert.True(
            first.Migrated);

        Assert.False(
            second.Migrated);

        Assert.Equal(
            versionAfterFirst,
            second.VersionNumber);

        Assert.Equal(
            1,
            await db.AssessmentRevisions
                .CountAsync(
                    value =>
                        value.AssessmentId ==
                            state.Assessment.Id &&
                        value.EventType ==
                            "FrameworkVersionMigrated"));
    }
    [Fact]
    public async Task
        Dormant_source_version_artimation_binding_blocks_migration()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var state =
            await SeedActivatedAssessmentAsync(
                db,
                organizationId);

        _ =
            AddSourceBinding(
                db,
                state,
                organizationId);

        await db.SaveChangesAsync();

        var exception =
            await Assert.ThrowsAsync<
                CmmcAssessmentFrameworkMigrationValidationException>(
                    () =>
                        CmmcAssessmentFrameworkMigrationService
                            .MigrateAsync(
                                db,
                                Command(
                                    organizationId,
                                    state.Assessment)));

        Assert.Equal(
            "cmmc_assessment_migration.artimation_binding_unresolved",
            exception.Code);
    }

    [Fact]
    public async Task
        Active_source_version_artimation_job_blocks_migration()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var state =
            await SeedActivatedAssessmentAsync(
                db,
                organizationId);

        var binding =
            AddSourceBinding(
                db,
                state,
                organizationId);

        _ =
            AddJob(
                db,
                binding,
                ArtimationJobStates.Running);

        await db.SaveChangesAsync();

        var exception =
            await Assert.ThrowsAsync<
                CmmcAssessmentFrameworkMigrationValidationException>(
                    () =>
                        CmmcAssessmentFrameworkMigrationService
                            .MigrateAsync(
                                db,
                                Command(
                                    organizationId,
                                    state.Assessment)));

        Assert.Equal(
            "cmmc_assessment_migration.artimation_job_active",
            exception.Code);
    }

    [Fact]
    public async Task
        Successful_unmaterialized_artimation_job_blocks_migration()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var state =
            await SeedActivatedAssessmentAsync(
                db,
                organizationId);

        var binding =
            AddSourceBinding(
                db,
                state,
                organizationId);

        _ =
            AddJob(
                db,
                binding,
                ArtimationJobStates.Succeeded);

        await db.SaveChangesAsync();

        var exception =
            await Assert.ThrowsAsync<
                CmmcAssessmentFrameworkMigrationValidationException>(
                    () =>
                        CmmcAssessmentFrameworkMigrationService
                            .MigrateAsync(
                                db,
                                Command(
                                    organizationId,
                                    state.Assessment)));

        Assert.Equal(
            "cmmc_assessment_migration.artimation_evidence_pending",
            exception.Code);
    }

    [Fact]
    public async Task
        Failed_terminal_artimation_job_does_not_block_migration()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var state =
            await SeedActivatedAssessmentAsync(
                db,
                organizationId);

        var binding =
            AddSourceBinding(
                db,
                state,
                organizationId);

        _ =
            AddJob(
                db,
                binding,
                ArtimationJobStates.Failed);

        await db.SaveChangesAsync();

        var result =
            await CmmcAssessmentFrameworkMigrationService
                .MigrateAsync(
                    db,
                    Command(
                        organizationId,
                        state.Assessment));

        Assert.True(
            result.Migrated);
    }

    [Fact]
    public async Task
        Completed_successful_artimation_evidence_preserves_history_and_allows_migration()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var state =
            await SeedActivatedAssessmentAsync(
                db,
                organizationId);

        var binding =
            AddSourceBinding(
                db,
                state,
                organizationId);

        var job =
            AddJob(
                db,
                binding,
                ArtimationJobStates.Succeeded);

        var materialization =
            AddCompletedMaterialization(
                db,
                state,
                binding,
                job,
                organizationId);

        await db.SaveChangesAsync();

        var materializationId =
            materialization.Id;

        var result =
            await CmmcAssessmentFrameworkMigrationService
                .MigrateAsync(
                    db,
                    Command(
                        organizationId,
                        state.Assessment));

        Assert.True(
            result.Migrated);

        var preserved =
            await db.ArtimationEvidenceMaterializations
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                            materializationId);

        Assert.Equal(
            state.SourceFrameworkVersionId,
            preserved.FrameworkVersionId);

        Assert.Equal(
            ArtimationEvidenceMaterializationStates.Quarantined,
            preserved.State);

        Assert.True(
            preserved.CompletedAtUtc.HasValue);
    }


    private static async Task<SeededAssessment>
        SeedActivatedAssessmentAsync(
            TenantDbContext db,
            Guid organizationId)
    {
        var state =
            await SeedStagedAssessmentAsync(
                db,
                organizationId);

        await CmmcCorrectedFrameworkActivationService
            .ActivateAsync(
                db,
                organizationId,
                new CmmcCorrectedFrameworkActivationActor(
                    Guid.NewGuid(),
                    organizationId,
                    "DirectMember",
                    null,
                    null));

        return state;
    }

    private static async Task<SeededAssessment>
        SeedStagedAssessmentAsync(
            TenantDbContext db,
            Guid organizationId)
    {
        await BuiltInCmmcFrameworkSynchronizer
            .SynchronizeAsync(
                db,
                organizationId);

        var framework =
            await db.Frameworks
                .Include(
                    value =>
                        value.Versions)
                    .ThenInclude(
                        value =>
                            value.Nodes)
                .Include(
                    value =>
                        value.Versions)
                    .ThenInclude(
                        value =>
                            value.ScoringProfile)
                        .ThenInclude(
                            value =>
                                value!.Rules)
                .SingleAsync(
                    value =>
                        value.Code ==
                            CmmcCorrectedFrameworkCandidateStager
                                .FrameworkCode);

        var sourceFrameworkVersionId =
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

        var sourceVersion =
            await db.FrameworkVersions
                .Include(
                    value =>
                        value.Nodes)
                .Include(
                    value =>
                        value.ScoringProfile)
                    .ThenInclude(
                        value =>
                            value!.Rules)
                .SingleAsync(
                    value =>
                        value.Id ==
                            sourceFrameworkVersionId);

        var assessment =
            new Assessment
            {
                Name =
                    "Step 238G controlled migration test",

                FrameworkId =
                    framework.Id,

                FrameworkVersionId =
                    sourceFrameworkVersionId,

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

                WorkflowState =
                    "InProgress",

                IsFinalized =
                    false,

                VersionNumber =
                    1,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        AssessmentFrameworkMaterializer
            .Materialize(
                assessment,
                sourceVersion,
                DateTime.UtcNow);

        db.Assessments.Add(
            assessment);

        await db.SaveChangesAsync();

        return new(
            assessment,
            framework.Id,
            sourceFrameworkVersionId);
    }
    private static ArtimationExecutionBinding
        AddSourceBinding(
            TenantDbContext db,
            SeededAssessment state,
            Guid organizationId)
    {
        var binding =
            new ArtimationExecutionBinding
            {
                ExecutionId =
                    Guid.NewGuid(),

                CorrelationId =
                    Guid.NewGuid(),

                RequestedByUserId =
                    Guid.NewGuid(),

                ActorOrganizationId =
                    organizationId,

                TargetOrganizationId =
                    organizationId,

                AccessPath =
                    "DirectMember",

                AssessmentId =
                    state.Assessment.Id,

                FrameworkId =
                    state.FrameworkId,

                FrameworkVersionId =
                    state.SourceFrameworkVersionId,

                ArtifactDefinitionId =
                    Guid.NewGuid(),

                ArtifactDefinitionVersionId =
                    Guid.NewGuid(),

                ArtifactDefinitionFingerprint =
                    new string('a', 64),

                ArtifactMappingFingerprint =
                    new string('b', 64),

                ArtimationDefinitionId =
                    Guid.NewGuid(),

                ArtimationVersionId =
                    Guid.NewGuid(),

                RunnerType =
                    "Web",

                CloudEnvironment =
                    "Commercial",

                BindingFingerprint =
                    new string('f', 64),

                AuthorizedAtUtc =
                    DateTime.UtcNow.AddMinutes(-10)
            };

        db.ArtimationExecutionBindings.Add(
            binding);

        return binding;
    }

    private static ArtimationJob
        AddJob(
            TenantDbContext db,
            ArtimationExecutionBinding binding,
            string state)
    {
        var now =
            DateTime.UtcNow;

        var terminal =
            ArtimationJobStates.IsTerminal(
                state);

        var job =
            new ArtimationJob
            {
                ExecutionBindingId =
                    binding.Id,

                ExecutionId =
                    binding.ExecutionId,

                CorrelationId =
                    binding.CorrelationId,

                TargetOrganizationId =
                    binding.TargetOrganizationId,

                AssessmentId =
                    binding.AssessmentId,

                IdempotencyKey =
                    $"step238ge-{Guid.NewGuid():N}",

                BindingFingerprint =
                    binding.BindingFingerprint,

                RunnerType =
                    binding.RunnerType,

                CloudEnvironment =
                    binding.CloudEnvironment,

                State =
                    state,

                MaxAttempts =
                    3,

                AttemptCount =
                    terminal
                        ? 1
                        : 0,

                RetryBaseDelaySeconds =
                    30,

                TimeoutSeconds =
                    120,

                NextAttemptAtUtc =
                    terminal
                        ? null
                        : now,

                CreatedAtUtc =
                    now.AddMinutes(-5),

                QueuedAtUtc =
                    now.AddMinutes(-5),

                StartedAtUtc =
                    (
                        string.Equals(
                            state,
                            ArtimationJobStates.Running,
                            StringComparison.Ordinal) ||
                        terminal
                    )
                        ? now.AddMinutes(-4)
                        : null,

                CompletedAtUtc =
                    terminal
                        ? now.AddMinutes(-1)
                        : null,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.ArtimationJobs.Add(
            job);

        return job;
    }

    private static ArtimationEvidenceMaterialization
        AddCompletedMaterialization(
            TenantDbContext db,
            SeededAssessment state,
            ArtimationExecutionBinding binding,
            ArtimationJob job,
            Guid organizationId)
    {
        var now =
            DateTime.UtcNow;

        var materialization =
            new ArtimationEvidenceMaterialization
            {
                JobId =
                    job.Id,

                AttemptId =
                    Guid.NewGuid(),

                ExecutionBindingId =
                    binding.Id,

                ExecutionId =
                    binding.ExecutionId,

                CorrelationId =
                    binding.CorrelationId,

                JobIdempotencyKey =
                    job.IdempotencyKey,

                AttemptNumber =
                    1,

                RequestedByUserId =
                    binding.RequestedByUserId,

                ActorOrganizationId =
                    organizationId,

                TargetOrganizationId =
                    organizationId,

                AccessPath =
                    binding.AccessPath,

                AssessmentId =
                    state.Assessment.Id,

                AssessmentArtifactRequirementId =
                    Guid.NewGuid(),

                FrameworkId =
                    state.FrameworkId,

                FrameworkVersionId =
                    state.SourceFrameworkVersionId,

                ArtifactDefinitionId =
                    binding.ArtifactDefinitionId,

                ArtifactDefinitionVersionId =
                    binding.ArtifactDefinitionVersionId,

                ArtifactDefinitionFingerprint =
                    binding.ArtifactDefinitionFingerprint,

                ArtifactMappingFingerprint =
                    binding.ArtifactMappingFingerprint,

                ArtimationDefinitionId =
                    binding.ArtimationDefinitionId,

                ArtimationVersionId =
                    binding.ArtimationVersionId,

                State =
                    ArtimationEvidenceMaterializationStates.Quarantined,

                OutputCount =
                    1,

                CompletedOutputCount =
                    1,

                AuthorizedAtUtc =
                    binding.AuthorizedAtUtc,

                QueuedAtUtc =
                    job.QueuedAtUtc,

                ExecutionStartedAtUtc =
                    job.StartedAtUtc,

                ExecutionCompletedAtUtc =
                    job.CompletedAtUtc!.Value,

                CreatedAtUtc =
                    now.AddMinutes(-2),

                CompletedAtUtc =
                    now.AddMinutes(-1),

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.ArtimationEvidenceMaterializations.Add(
            materialization);

        return materialization;
    }


    private static
        CmmcAssessmentFrameworkMigrationCommand
        Command(
            Guid organizationId,
            Assessment assessment) =>
        new(
            organizationId,
            assessment.Id,
            assessment.ConcurrencyToken,
            "Migrate active Assessment to the validated corrected CMMC authoritative Framework Version.",
            new CmmcAssessmentFrameworkMigrationActor(
                Guid.NewGuid(),
                organizationId,
                "DirectMember",
                null,
                null));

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

    private sealed record SeededAssessment(
        Assessment Assessment,
        Guid FrameworkId,
        Guid SourceFrameworkVersionId);
}