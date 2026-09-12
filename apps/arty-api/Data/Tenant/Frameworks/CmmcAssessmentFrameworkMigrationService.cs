using Arty.Application.Artimation.Evidence;
using Arty.Application.Artimation;
using System.Data;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Application.Artimation.Orchestration;
using System.Text.Json;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Frameworks.Reconciliation;
using Arty.Application.Frameworks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Arty.Api.Data.Tenant.Frameworks;

public sealed record
    CmmcAssessmentFrameworkMigrationActor(
        Guid UserId,
        Guid? ActorOrganizationId,
        string AccessPath,
        string? Designation,
        Guid? AccessGrantId);

public sealed record
    CmmcAssessmentFrameworkMigrationCommand(
        Guid OrganizationId,
        Guid AssessmentId,
        Guid ExpectedConcurrencyToken,
        string Reason,
        CmmcAssessmentFrameworkMigrationActor Actor);

public sealed record
    CmmcAssessmentFrameworkMigrationResult(
        Guid AssessmentId,
        Guid FrameworkId,
        Guid PreviousFrameworkVersionId,
        Guid CurrentFrameworkVersionId,
        int MigratedNodeCount,
        int PreservedAssessmentFrameworkNodeIdCount,
        int VersionNumber,
        Guid ConcurrencyToken,
        string SemanticFingerprint,
        bool Migrated);

public sealed class
    CmmcAssessmentFrameworkMigrationValidationException
    : Exception
{
    public CmmcAssessmentFrameworkMigrationValidationException(
        string code,
        string message)
        : base(message)
    {
        Code = code;
    }

    public string Code { get; }
}

public sealed class
    CmmcAssessmentFrameworkMigrationConcurrencyException
    : Exception
{
    public CmmcAssessmentFrameworkMigrationConcurrencyException(
        string message,
        Exception? innerException = null)
        : base(
            message,
            innerException)
    {
    }
}

public static class
    CmmcAssessmentFrameworkMigrationService
{
    private const string RevisionEventType =
        "FrameworkVersionMigrated";

    public static async Task<
        CmmcAssessmentFrameworkMigrationResult>
        MigrateAsync(
            TenantDbContext db,
            CmmcAssessmentFrameworkMigrationCommand command,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        ArgumentNullException.ThrowIfNull(
            command);

        ValidateCommand(
            command);

        IDbContextTransaction? transaction =
            null;

        if (db.Database.IsRelational())
        {
            transaction =
                /*
                 * STEP238GE_SERIALIZABLE_MIGRATION_TRANSACTION
                 *
                 * Prevent an Artimation execution authorization/job
                 * from racing into the source-version Assessment
                 * while its Framework Version is being migrated.
                 */
                await db.Database
                    .BeginTransactionAsync(
                        IsolationLevel.Serializable,
                        cancellationToken);
        }

        try
        {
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
                    .SingleOrDefaultAsync(
                        value =>
                            value.Id ==
                                CmmcCorrectedFrameworkCandidateStager
                                    .CanonicalFrameworkId &&
                            value.Code ==
                                CmmcCorrectedFrameworkCandidateStager
                                    .FrameworkCode,
                        cancellationToken)
                ??
                throw Validation(
                    "cmmc_assessment_migration.framework_not_found",
                    "The canonical CMMC Level 2 Rev 2 Framework was not found.");

            ValidateFrameworkBoundary(
                framework,
                command.OrganizationId);

            var targetVersion =
                framework.Versions
                    .SingleOrDefault(
                        value =>
                            value.Id ==
                            CmmcCorrectedFrameworkCandidateStager
                                .CandidateVersionId)
                ??
                throw Validation(
                    "cmmc_assessment_migration.target_not_found",
                    "The corrected CMMC Framework Version was not found.");

            if (
                framework.CurrentPublishedVersionId !=
                    targetVersion.Id ||
                !string.Equals(
                    targetVersion.Status,
                    FrameworkVersionStatuses.Published,
                    StringComparison.Ordinal) ||
                framework.ConcurrencyToken !=
                    CmmcCorrectedFrameworkActivationService
                        .ActivatedFrameworkToken ||
                targetVersion.ConcurrencyToken !=
                    CmmcCorrectedFrameworkActivationService
                        .ActivatedCandidateVersionToken)
            {
                throw Validation(
                    "cmmc_assessment_migration.activation_required",
                    "The corrected CMMC Framework Version must complete governed activation before an Assessment can migrate.");
            }

            var bridges =
                await db.Set<
                        FrameworkVersionSemanticBridge>()
                    .AsNoTracking()
                    .Where(
                        bridge =>
                            bridge.FrameworkId ==
                                framework.Id &&
                            bridge.TargetFrameworkVersionId ==
                                targetVersion.Id &&
                            bridge.RelationshipType ==
                                FrameworkVersionSemanticRelationshipTypes
                                    .SemanticEquivalent)
                    .ToArrayAsync(
                        cancellationToken);

            if (bridges.Length != 1)
            {
                throw Validation(
                    "cmmc_assessment_migration.semantic_bridge_invalid",
                    "Exactly one validated semantic source-to-target Framework Version bridge is required.");
            }

            var bridge =
                bridges[0];

            ValidateBridge(
                bridge);

            var sourceVersion =
                framework.Versions
                    .SingleOrDefault(
                        value =>
                            value.Id ==
                            bridge.SourceFrameworkVersionId)
                ??
                throw Validation(
                    "cmmc_assessment_migration.source_not_found",
                    "The semantic source Framework Version was not found.");

            if (
                !string.Equals(
                    sourceVersion.Status,
                    FrameworkVersionStatuses.Published,
                    StringComparison.Ordinal))
            {
                throw Validation(
                    "cmmc_assessment_migration.source_not_published",
                    "The Assessment migration source Framework Version must remain Published for historical continuity.");
            }

            CmmcCorrectedFrameworkCandidateStager
                .ValidateCandidateContentForLifecycle(
                    sourceVersion,
                    targetVersion);

            var assessment =
                await db.Assessments
                    .SingleOrDefaultAsync(
                        value =>
                            value.Id ==
                                command.AssessmentId,
                        cancellationToken)
                ??
                throw Validation(
                    "cmmc_assessment_migration.assessment_not_found",
                    "The Assessment was not found.");

            ValidateAssessmentBoundary(
                assessment,
                framework.Id,
                command);

            var hasClosureSnapshot =
                await db.AssessmentClosureSnapshots
                    .AsNoTracking()
                    .AnyAsync(
                        value =>
                            value.AssessmentId ==
                                assessment.Id,
                        cancellationToken);

            if (hasClosureSnapshot)
            {
                throw Validation(
                    "cmmc_assessment_migration.historical_assessment",
                    "Assessments with an immutable closure snapshot cannot migrate Framework Versions.");
            }

            if (
                assessment.FrameworkVersionId ==
                    targetVersion.Id)
            {
                /*
                 * Idempotent retry after a successful migration.
                 * Concurrency has already been checked above.
                 */
                var currentNodes =
                    await db.AssessmentFrameworkNodes
                        .AsNoTracking()
                        .Where(
                            value =>
                                value.AssessmentId ==
                                    assessment.Id)
                        .ToArrayAsync(
                            cancellationToken);

                ValidateAlreadyMigratedState(
                    assessment,
                    currentNodes,
                    targetVersion);

                if (transaction is not null)
                {
                    await transaction.CommitAsync(
                        cancellationToken);
                }

                return new(
                    assessment.Id,
                    framework.Id,
                    bridge.SourceFrameworkVersionId,
                    targetVersion.Id,
                    0,
                    currentNodes.Length,
                    assessment.VersionNumber,
                    assessment.ConcurrencyToken,
                    bridge.SemanticFingerprint,
                    Migrated: false);
            }

            if (
                assessment.FrameworkVersionId !=
                    sourceVersion.Id)
            {
                throw Validation(
                    "cmmc_assessment_migration.source_version_mismatch",
                    "Only Assessments pinned to the validated semantic source Framework Version are eligible for this migration.");
            }

            /*
             * STEP238GE_ARTIMATION_MIGRATION_SAFETY_GATE
             *
             * Immutable source-version execution bindings must be
             * fully exhausted before the Assessment version pointer
             * moves. This prevents old Framework-Version automation
             * from creating new evidence after migration.
             */
            await ValidateArtimationMigrationSafetyAsync(
                db,
                assessment,
                framework,
                sourceVersion,
                cancellationToken);

            var assessmentNodes =
                await db.AssessmentFrameworkNodes
                    .Where(
                        value =>
                            value.AssessmentId ==
                                assessment.Id)
                    .ToArrayAsync(
                        cancellationToken);

            ValidateAssessmentNodeSet(
                assessmentNodes,
                sourceVersion,
                targetVersion);

            var sourceNodes =
                sourceVersion.Nodes
                    .ToDictionary(
                        value =>
                            value.LogicalNodeId);

            var targetNodes =
                targetVersion.Nodes
                    .ToDictionary(
                        value =>
                            value.LogicalNodeId);

            var assessmentNodesByLogicalId =
                assessmentNodes
                    .ToDictionary(
                        value =>
                            value.LogicalNodeId);

            var preservedOperationalState =
                assessmentNodes
                    .ToDictionary(
                        value =>
                            value.Id,
                        value =>
                            CaptureOperationalState(
                                value));

            var bindingHistory =
                assessmentNodes
                    .OrderBy(
                        value =>
                            value.NodeKey,
                        StringComparer.Ordinal)
                    .ThenBy(
                        value =>
                            value.Code,
                        StringComparer.Ordinal)
                    .Select(
                        value =>
                        {
                            var target =
                                targetNodes[
                                    value.LogicalNodeId];

                            return new
                            {
                                AssessmentFrameworkNodeId =
                                    value.Id,

                                value.LogicalNodeId,

                                PreviousFrameworkNodeId =
                                    value.FrameworkNodeId,

                                TargetFrameworkNodeId =
                                    target.Id,

                                PreviousFrameworkVersionId =
                                    value.FrameworkVersionId,

                                TargetFrameworkVersionId =
                                    targetVersion.Id,

                                PreviousNodeKey =
                                    value.NodeKey,

                                TargetNodeKey =
                                    target.Key,

                                PreviousCode =
                                    value.Code,

                                TargetCode =
                                    target.Code,

                                PreviousTitle =
                                    value.Title,

                                TargetTitle =
                                    target.Title
                            };
                        })
                    .ToArray();

            foreach (
                var assessmentNode
                in assessmentNodes)
            {
                var sourceNode =
                    sourceNodes[
                        assessmentNode.LogicalNodeId];

                var targetNode =
                    targetNodes[
                        assessmentNode.LogicalNodeId];

                ValidateCurrentBinding(
                    assessmentNode,
                    sourceNode);

                ValidateAssessmentParentIdentity(
                    assessmentNode,
                    targetNode,
                    targetVersion,
                    assessmentNodesByLogicalId);

                /*
                 * Preserve AssessmentFrameworkNode.Id and every
                 * operational field. Only the version-specific
                 * Framework binding and structural snapshots move.
                 */
                assessmentNode.FrameworkVersionId =
                    targetVersion.Id;

                assessmentNode.FrameworkNodeId =
                    targetNode.Id;

                assessmentNode.NodeKey =
                    targetNode.Key;

                assessmentNode.CanonicalType =
                    targetNode.CanonicalType;

                assessmentNode.DisplayType =
                    targetNode.DisplayType;

                assessmentNode.Code =
                    targetNode.Code;

                assessmentNode.Title =
                    targetNode.Title;

                assessmentNode.SortOrder =
                    targetNode.SortOrder;

                assessmentNode.IsAssessable =
                    targetNode.IsAssessable;

                assessmentNode.IsScoreBearing =
                    targetNode.IsScoreBearing;

                assessmentNode.AllowNotApplicable =
                    targetNode.AllowNotApplicable;

                assessmentNode.RollupFromChildren =
                    targetNode.RollupFromChildren;

                assessmentNode.InheritanceAllowed =
                    targetNode.InheritanceAllowed;
            }

            foreach (
                var assessmentNode
                in assessmentNodes)
            {
                var before =
                    preservedOperationalState[
                        assessmentNode.Id];

                var after =
                    CaptureOperationalState(
                        assessmentNode);

                if (before != after)
                {
                    throw Validation(
                        "cmmc_assessment_migration.operational_state_changed",
                        $"Assessment operational state changed unexpectedly for node '{assessmentNode.Code}'.");
                }
            }

            var now =
                DateTime.UtcNow;

            var previousFrameworkVersionId =
                sourceVersion.Id;

            assessment.FrameworkVersionId =
                targetVersion.Id;

            assessment.VersionNumber =
                checked(
                    assessment.VersionNumber +
                    1);

            assessment.ConcurrencyToken =
                Guid.NewGuid();

            assessment.UpdatedByUserId =
                command.Actor.UserId;

            assessment.UpdatedAtUtc =
                now;

            db.AssessmentRevisions.Add(
                new AssessmentRevision
                {
                    AssessmentId =
                        assessment.Id,

                    VersionNumber =
                        assessment.VersionNumber,

                    EventType =
                        RevisionEventType,

                    SnapshotJson =
                        JsonSerializer.Serialize(
                            new
                            {
                                assessment.Id,
                                assessment.FrameworkId,

                                PreviousFrameworkVersionId =
                                    previousFrameworkVersionId,

                                CurrentFrameworkVersionId =
                                    targetVersion.Id,

                                assessment.VersionNumber,

                                SemanticFingerprint =
                                    bridge.SemanticFingerprint,

                                MigratedNodeCount =
                                    assessmentNodes.Length,

                                PreservedAssessmentFrameworkNodeIds =
                                    true,

                                PreservedParentAssessmentNodeIds =
                                    true,

                                PreservedOperationalState =
                                    true,

                                HistoricalDownstreamSnapshotsRewritten =
                                    false,

                                NodeBindings =
                                    bindingHistory
                            }),

                    ChangedByUserId =
                        command.Actor.UserId,

                    TargetOrganizationId =
                        command.OrganizationId,

                    ActorOrganizationId =
                        command.Actor.ActorOrganizationId,

                    AccessPath =
                        command.Actor.AccessPath,

                    Designation =
                        command.Actor.Designation,

                    AccessGrantId =
                        command.Actor.AccessGrantId,

                    Reason =
                        command.Reason.Trim(),

                    OccurredAtUtc =
                        now
                });

            try
            {
                await db.SaveChangesAsync(
                    cancellationToken);
            }
            catch (
                DbUpdateConcurrencyException exception)
            {
                throw new
                    CmmcAssessmentFrameworkMigrationConcurrencyException(
                        "The Assessment changed concurrently. Reload it before retrying the Framework Version migration.",
                        exception);
            }

            var persisted =
                await db.Assessments
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.Id ==
                                assessment.Id)
                    .Select(
                        value =>
                            new
                            {
                                value.FrameworkVersionId,
                                value.VersionNumber,
                                value.ConcurrencyToken
                            })
                    .SingleAsync(
                        cancellationToken);

            if (
                persisted.FrameworkVersionId !=
                    targetVersion.Id ||
                persisted.VersionNumber !=
                    assessment.VersionNumber ||
                persisted.ConcurrencyToken !=
                    assessment.ConcurrencyToken)
            {
                throw Validation(
                    "cmmc_assessment_migration.persistence_verification_failed",
                    "The migrated Assessment did not persist the expected Framework Version and concurrency state.");
            }

            var persistedNodeBindings =
                await db.AssessmentFrameworkNodes
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.AssessmentId ==
                                assessment.Id)
                    .Select(
                        value =>
                            new
                            {
                                value.Id,
                                value.FrameworkVersionId,
                                value.FrameworkNodeId,
                                value.LogicalNodeId,
                                value.ParentAssessmentNodeId
                            })
                    .ToArrayAsync(
                        cancellationToken);

            if (
                persistedNodeBindings.Length !=
                    assessmentNodes.Length ||
                persistedNodeBindings.Any(
                    value =>
                        value.FrameworkVersionId !=
                            targetVersion.Id ||
                        !targetNodes.TryGetValue(
                            value.LogicalNodeId,
                            out var target) ||
                        value.FrameworkNodeId !=
                            target.Id)
            )
            {
                throw Validation(
                    "cmmc_assessment_migration.node_persistence_verification_failed",
                    "The migrated Assessment node bindings did not persist the expected target Framework Version identities.");
            }

            if (transaction is not null)
            {
                await transaction.CommitAsync(
                    cancellationToken);
            }

            return new(
                assessment.Id,
                framework.Id,
                previousFrameworkVersionId,
                targetVersion.Id,
                assessmentNodes.Length,
                persistedNodeBindings.Length,
                assessment.VersionNumber,
                assessment.ConcurrencyToken,
                bridge.SemanticFingerprint,
                Migrated: true);
        }
        catch
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(
                    cancellationToken);
            }

            throw;
        }
        finally
        {
            if (transaction is not null)
            {
                await transaction.DisposeAsync();
            }
        }
    }

    private static void ValidateCommand(
        CmmcAssessmentFrameworkMigrationCommand command)
    {
        if (
            command.OrganizationId ==
                Guid.Empty ||
            command.AssessmentId ==
                Guid.Empty ||
            command.ExpectedConcurrencyToken ==
                Guid.Empty)
        {
            throw Validation(
                "cmmc_assessment_migration.identifier_required",
                "Target Organization, Assessment, and expected concurrency identifiers are required.");
        }

        if (
            command.Actor is null ||
            command.Actor.UserId ==
                Guid.Empty)
        {
            throw Validation(
                "cmmc_assessment_migration.actor_required",
                "An attributed user is required for Assessment Framework Version migration.");
        }

        if (
            string.IsNullOrWhiteSpace(
                command.Actor.AccessPath) ||
            command.Actor.AccessPath.Length >
                50)
        {
            throw Validation(
                "cmmc_assessment_migration.access_path_invalid",
                "A valid migration access path is required.");
        }

        if (
            command.Actor.Designation is not null &&
            command.Actor.Designation.Length >
                50)
        {
            throw Validation(
                "cmmc_assessment_migration.designation_invalid",
                "Migration designation exceeds the supported length.");
        }

        if (
            string.IsNullOrWhiteSpace(
                command.Reason) ||
            command.Reason.Trim().Length >
                4000)
        {
            throw Validation(
                "cmmc_assessment_migration.reason_required",
                "A migration reason is required and must not exceed 4000 characters.");
        }
    }

    private static void ValidateFrameworkBoundary(
        FrameworkDefinition framework,
        Guid organizationId)
    {
        if (
            framework.Id !=
                CmmcCorrectedFrameworkCandidateStager
                    .CanonicalFrameworkId ||
            !string.Equals(
                framework.Code,
                CmmcCorrectedFrameworkCandidateStager
                    .FrameworkCode,
                StringComparison.Ordinal) ||
            !string.Equals(
                framework.Layer,
                FrameworkLayers.Authoritative,
                StringComparison.Ordinal) ||
            framework.OriginOrganizationId !=
                organizationId ||
            framework.IsArchived)
        {
            throw Validation(
                "cmmc_assessment_migration.framework_boundary_invalid",
                "Assessment migration failed the authoritative CMMC Framework boundary.");
        }
    }

    private static void ValidateBridge(
        FrameworkVersionSemanticBridge bridge)
    {
        if (
            bridge.SourceFrameworkVersionId ==
                Guid.Empty ||
            bridge.TargetFrameworkVersionId ==
                Guid.Empty ||
            bridge.SourceFrameworkVersionId ==
                bridge.TargetFrameworkVersionId ||
            bridge.SourceNodeCount !=
                444 ||
            bridge.TargetNodeCount !=
                444 ||
            bridge.MatchedLogicalNodeCount !=
                444 ||
            bridge.SemanticFingerprint.Length !=
                64)
        {
            throw Validation(
                "cmmc_assessment_migration.semantic_bridge_invalid",
                "The persisted CMMC semantic bridge does not satisfy the controlled migration contract.");
        }
    }

    private static void ValidateAssessmentBoundary(
        Assessment assessment,
        Guid frameworkId,
        CmmcAssessmentFrameworkMigrationCommand command)
    {
        if (
            assessment.FrameworkId !=
                frameworkId ||
            !assessment.FrameworkVersionId.HasValue)
        {
            throw Validation(
                "cmmc_assessment_migration.assessment_framework_invalid",
                "The Assessment is not pinned to the canonical CMMC Framework.");
        }

        if (
            assessment.ConcurrencyToken !=
                command.ExpectedConcurrencyToken)
        {
            throw new
                CmmcAssessmentFrameworkMigrationConcurrencyException(
                    "The Assessment changed since it was loaded. Reload before retrying the Framework Version migration.");
        }

        if (assessment.IsFinalized)
        {
            throw Validation(
                "cmmc_assessment_migration.finalized_assessment",
                "Finalized Assessments remain pinned to their exact historical Framework Version.");
        }

        if (
            string.Equals(
                assessment.WorkflowState,
                "Archived",
                StringComparison.Ordinal))
        {
            throw Validation(
                "cmmc_assessment_migration.archived_assessment",
                "Archived Assessments remain pinned to their exact historical Framework Version.");
        }
    }

    private static async Task
        ValidateArtimationMigrationSafetyAsync(
            TenantDbContext db,
            Assessment assessment,
            FrameworkDefinition framework,
            FrameworkVersion sourceVersion,
            CancellationToken cancellationToken)
    {
        var bindingIds =
            await db.ArtimationExecutionBindings
                .AsNoTracking()
                .Where(
                    value =>
                        value.AssessmentId ==
                            assessment.Id &&
                        value.FrameworkId ==
                            framework.Id &&
                        value.FrameworkVersionId ==
                            sourceVersion.Id)
                .Select(
                    value =>
                        value.Id)
                .ToArrayAsync(
                    cancellationToken);

        if (bindingIds.Length == 0)
        {
            return;
        }

        var jobs =
            await db.ArtimationJobs
                .AsNoTracking()
                .Where(
                    value =>
                        bindingIds.Contains(
                            value.ExecutionBindingId))
                .Select(
                    value =>
                        new
                        {
                            value.Id,
                            value.ExecutionBindingId,
                            value.State,
                            value.CompletedAtUtc
                        })
                .ToArrayAsync(
                    cancellationToken);

        var materializations =
            await db.ArtimationEvidenceMaterializations
                .AsNoTracking()
                .Where(
                    value =>
                        bindingIds.Contains(
                            value.ExecutionBindingId))
                .Select(
                    value =>
                        new
                        {
                            value.Id,
                            value.JobId,
                            value.ExecutionBindingId,
                            value.AssessmentId,
                            value.FrameworkId,
                            value.FrameworkVersionId,
                            value.State,
                            value.OutputCount,
                            value.CompletedOutputCount,
                            value.CompletedAtUtc
                        })
                .ToArrayAsync(
                    cancellationToken);

        foreach (var bindingId in bindingIds)
        {
            var bindingJobs =
                jobs
                    .Where(
                        value =>
                            value.ExecutionBindingId ==
                                bindingId)
                    .ToArray();

            /*
             * A binding without a job is still an authorized
             * execution envelope and can be queued later.
             */
            if (bindingJobs.Length == 0)
            {
                throw Validation(
                    "cmmc_assessment_migration.artimation_binding_unresolved",
                    "Assessment migration is blocked because a source-version Artimation execution binding has not yet been consumed by a terminal job.");
            }

            if (bindingJobs.Length != 1)
            {
                throw Validation(
                    "cmmc_assessment_migration.artimation_history_inconsistent",
                    "Assessment migration detected multiple Artimation jobs for one immutable execution binding.");
            }

            var job =
                bindingJobs[0];

            var bindingMaterializations =
                materializations
                    .Where(
                        value =>
                            value.ExecutionBindingId ==
                                bindingId)
                    .ToArray();

            if (
                bindingMaterializations.Any(
                    value =>
                        value.JobId !=
                            job.Id))
            {
                throw Validation(
                    "cmmc_assessment_migration.artimation_history_inconsistent",
                    "Assessment migration detected Artimation evidence history that does not belong to the binding's immutable job.");
            }

            if (
                !ArtimationJobStates.IsTerminal(
                    job.State))
            {
                throw Validation(
                    "cmmc_assessment_migration.artimation_job_active",
                    $"Assessment migration is blocked while Artimation job '{job.Id}' remains in state '{job.State}'.");
            }

            if (
                string.Equals(
                    job.State,
                    ArtimationJobStates.Succeeded,
                    StringComparison.Ordinal))
            {
                /*
                 * A successful terminal job can still call
                 * PrepareAsync and create evidence. Require the
                 * one permitted materialization to have already
                 * reached its immutable completed boundary.
                 */
                if (
                    bindingMaterializations.Length !=
                        1)
                {
                    throw Validation(
                        "cmmc_assessment_migration.artimation_evidence_pending",
                        "Assessment migration is blocked because a successful source-version Artimation job has not completed its evidence materialization.");
                }

                var materialization =
                    bindingMaterializations[0];

                if (
                    materialization.AssessmentId !=
                        assessment.Id ||
                    materialization.FrameworkId !=
                        framework.Id ||
                    materialization.FrameworkVersionId !=
                        sourceVersion.Id ||
                    !string.Equals(
                        materialization.State,
                        ArtimationEvidenceMaterializationStates
                            .Quarantined,
                        StringComparison.Ordinal) ||
                    !materialization.CompletedAtUtc.HasValue ||
                    materialization.OutputCount <=
                        0 ||
                    materialization.CompletedOutputCount !=
                        materialization.OutputCount)
                {
                    throw Validation(
                        "cmmc_assessment_migration.artimation_evidence_pending",
                        "Assessment migration is blocked until successful source-version Artimation evidence reaches its immutable completed materialization boundary.");
                }

                continue;
            }

            /*
             * Failed, Cancelled, and TimedOut jobs cannot legally
             * materialize evidence. Any materialization attached
             * to such a job is therefore historical corruption and
             * must fail closed.
             */
            if (bindingMaterializations.Length != 0)
            {
                throw Validation(
                    "cmmc_assessment_migration.artimation_history_inconsistent",
                    $"Terminal Artimation job '{job.Id}' has evidence materialization history that is incompatible with state '{job.State}'.");
            }

            if (!job.CompletedAtUtc.HasValue)
            {
                throw Validation(
                    "cmmc_assessment_migration.artimation_history_inconsistent",
                    $"Terminal Artimation job '{job.Id}' does not have a completion timestamp.");
            }
        }
    }
    private static void ValidateAssessmentNodeSet(
        IReadOnlyCollection<
            AssessmentFrameworkNode> assessmentNodes,
        FrameworkVersion sourceVersion,
        FrameworkVersion targetVersion)
    {
        if (
            sourceVersion.Nodes.Count !=
                444 ||
            targetVersion.Nodes.Count !=
                444 ||
            assessmentNodes.Count !=
                444)
        {
            throw Validation(
                "cmmc_assessment_migration.node_count_invalid",
                $"Controlled CMMC migration requires complete 444-node topology. Assessment={assessmentNodes.Count}, Source={sourceVersion.Nodes.Count}, Target={targetVersion.Nodes.Count}.");
        }

        var assessmentLogicalIds =
            assessmentNodes
                .Select(
                    value =>
                        value.LogicalNodeId)
                .ToHashSet();

        var sourceLogicalIds =
            sourceVersion.Nodes
                .Select(
                    value =>
                        value.LogicalNodeId)
                .ToHashSet();

        var targetLogicalIds =
            targetVersion.Nodes
                .Select(
                    value =>
                        value.LogicalNodeId)
                .ToHashSet();

        if (
            assessmentLogicalIds.Count !=
                444 ||
            !assessmentLogicalIds.SetEquals(
                sourceLogicalIds) ||
            !assessmentLogicalIds.SetEquals(
                targetLogicalIds))
        {
            throw Validation(
                "cmmc_assessment_migration.semantic_identity_mismatch",
                "Assessment, source, and target Framework Versions do not share the exact governed LogicalNodeId set.");
        }
    }

    private static void ValidateCurrentBinding(
        AssessmentFrameworkNode assessmentNode,
        FrameworkNode sourceNode)
    {
        if (
            assessmentNode.FrameworkVersionId !=
                sourceNode.FrameworkVersionId ||
            assessmentNode.FrameworkNodeId !=
                sourceNode.Id ||
            assessmentNode.LogicalNodeId !=
                sourceNode.LogicalNodeId ||
            !Equal(
                assessmentNode.NodeKey,
                sourceNode.Key) ||
            !Equal(
                assessmentNode.CanonicalType,
                sourceNode.CanonicalType) ||
            !Equal(
                assessmentNode.DisplayType,
                sourceNode.DisplayType) ||
            !Equal(
                assessmentNode.Code,
                sourceNode.Code) ||
            !Equal(
                assessmentNode.Title,
                sourceNode.Title) ||
            assessmentNode.SortOrder !=
                sourceNode.SortOrder ||
            assessmentNode.IsAssessable !=
                sourceNode.IsAssessable ||
            assessmentNode.IsScoreBearing !=
                sourceNode.IsScoreBearing ||
            assessmentNode.AllowNotApplicable !=
                sourceNode.AllowNotApplicable ||
            assessmentNode.RollupFromChildren !=
                sourceNode.RollupFromChildren ||
            assessmentNode.InheritanceAllowed !=
                sourceNode.InheritanceAllowed)
        {
            throw Validation(
                "cmmc_assessment_migration.source_binding_drift",
                $"Assessment Framework binding drift was detected at LogicalNodeId '{assessmentNode.LogicalNodeId}'.");
        }
    }

    private static void ValidateAssessmentParentIdentity(
        AssessmentFrameworkNode assessmentNode,
        FrameworkNode targetNode,
        FrameworkVersion targetVersion,
        IReadOnlyDictionary<
            Guid,
            AssessmentFrameworkNode>
            assessmentNodesByLogicalId)
    {
        if (!targetNode.ParentNodeId.HasValue)
        {
            if (assessmentNode.ParentAssessmentNodeId.HasValue)
            {
                throw Validation(
                    "cmmc_assessment_migration.parent_identity_mismatch",
                    $"Assessment root node '{assessmentNode.Code}' unexpectedly has a parent.");
            }

            return;
        }

        var targetParent =
            targetVersion.Nodes
                .Single(
                    value =>
                        value.Id ==
                        targetNode.ParentNodeId.Value);

        if (
            !assessmentNodesByLogicalId.TryGetValue(
                targetParent.LogicalNodeId,
                out var assessmentParent) ||
            assessmentNode.ParentAssessmentNodeId !=
                assessmentParent.Id)
        {
            throw Validation(
                "cmmc_assessment_migration.parent_identity_mismatch",
                $"Assessment parent identity does not match the target semantic hierarchy for '{assessmentNode.Code}'.");
        }
    }

    private static void ValidateAlreadyMigratedState(
        Assessment assessment,
        IReadOnlyCollection<
            AssessmentFrameworkNode> assessmentNodes,
        FrameworkVersion targetVersion)
    {
        if (
            assessment.FrameworkVersionId !=
                targetVersion.Id ||
            assessmentNodes.Count !=
                444)
        {
            throw Validation(
                "cmmc_assessment_migration.idempotent_state_invalid",
                "The already-migrated Assessment does not satisfy the expected corrected CMMC topology.");
        }

        var targetNodes =
            targetVersion.Nodes
                .ToDictionary(
                    value =>
                        value.LogicalNodeId);

        foreach (
            var node
            in assessmentNodes)
        {
            if (
                !targetNodes.TryGetValue(
                    node.LogicalNodeId,
                    out var target) ||
                node.FrameworkVersionId !=
                    targetVersion.Id ||
                node.FrameworkNodeId !=
                    target.Id)
            {
                throw Validation(
                    "cmmc_assessment_migration.idempotent_state_invalid",
                    "The already-migrated Assessment contains a stale Framework node binding.");
            }
        }
    }

    private static NodeOperationalState
        CaptureOperationalState(
            AssessmentFrameworkNode node) =>
        new(
            node.Id,
            node.ParentAssessmentNodeId,
            node.LogicalNodeId,
            node.Determination,
            node.WorkflowState,
            node.ResponsibilityType,
            node.InheritedFromOrganizationId,
            node.SharedResponsibilityNotes,
            node.ScoreContribution,
            node.UpdatedByUserId,
            node.CreatedAtUtc,
            node.UpdatedAtUtc);

    private static bool Equal(
        string? left,
        string? right) =>
        string.Equals(
            left,
            right,
            StringComparison.Ordinal);

    private static
        CmmcAssessmentFrameworkMigrationValidationException
        Validation(
            string code,
            string message) =>
        new(
            code,
            message);

    private sealed record NodeOperationalState(
        Guid AssessmentFrameworkNodeId,
        Guid? ParentAssessmentNodeId,
        Guid LogicalNodeId,
        string? Determination,
        string WorkflowState,
        string ResponsibilityType,
        Guid? InheritedFromOrganizationId,
        string? SharedResponsibilityNotes,
        decimal ScoreContribution,
        Guid? UpdatedByUserId,
        DateTime CreatedAtUtc,
        DateTime? UpdatedAtUtc);
}