using System.Text.Json;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Evidence;

public sealed class ArtifactEvidenceReuseTenantService
{
    private readonly TenantDbContext _db;

    public ArtifactEvidenceReuseTenantService(
        TenantDbContext db)
    {
        _db =
            db ??
            throw new ArgumentNullException(
                nameof(db));
    }

    public async Task<ArtifactEvidenceReuseResult>
        ReuseAsync(
            ReuseArtifactEvidenceCommand command,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateTargetOrganization(
            command.TargetOrganizationId);

        var actor =
            ValidateActor(
                command.Actor);

        if (
            command.SourceAssessmentId ==
                Guid.Empty ||
            command.SourceArtifactId ==
                Guid.Empty ||
            command.SourceArtifactVersionId ==
                Guid.Empty ||
            command.TargetAssessmentId ==
                Guid.Empty ||
            command
                .TargetAssessmentArtifactRequirementId ==
                Guid.Empty
        )
        {
            throw Validation(
                "artifact.evidence.reuse_identity_required",
                "Source and target evidence identifiers are required.");
        }

        if (
            command.SourceAssessmentId ==
                command.TargetAssessmentId
        )
        {
            throw Validation(
                "artifact.evidence.reuse_same_assessment",
                "Evidence reuse requires a different target assessment.");
        }

        var existing =
            await _db
                .Set<
                    ArtifactEvidenceReuseLineage>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.SourceArtifactVersionId ==
                            command
                                .SourceArtifactVersionId &&
                        x.TargetAssessmentArtifactRequirementId ==
                            command
                                .TargetAssessmentArtifactRequirementId,
                    cancellationToken);

        if (existing is not null)
        {
            return ToResult(
                existing,
                wasCreated:
                    false);
        }

        var targetAssessment =
            await _db.Assessments
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            command.TargetAssessmentId,
                    cancellationToken)
            ??
            throw Validation(
                "artifact.evidence.reuse_target_assessment_not_found",
                "Target assessment was not found in the active tenant.");

        if (targetAssessment.IsFinalized)
        {
            throw Validation(
                "artifact.evidence.reuse_target_finalized",
                "Evidence cannot be reused into a finalized assessment.");
        }

        var targetRequirement =
            await _db
                .Set<
                    AssessmentArtifactRequirement>()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            command
                                .TargetAssessmentArtifactRequirementId &&
                        x.AssessmentId ==
                            command.TargetAssessmentId,
                    cancellationToken)
            ??
            throw Validation(
                "artifact.evidence.reuse_target_requirement_not_found",
                "Target artifact requirement was not found in the target assessment.");

        if (targetRequirement.ArtifactId.HasValue)
        {
            throw Validation(
                "artifact.evidence.reuse_target_has_evidence",
                "Target artifact requirement already has canonical evidence.");
        }

        var sourceVersion =
            await _db.ArtifactVersions
                .AsNoTracking()
                .Where(
                    x =>
                        x.Id ==
                            command.SourceArtifactVersionId &&
                        x.ArtifactId ==
                            command.SourceArtifactId &&
                        (
                            x.Artifact.AssessmentId ==
                                command.SourceAssessmentId ||
                            _db.AssessmentArtifactAssociations
                                .Any(
                                    association =>
                                        association.AssessmentId ==
                                            command.SourceAssessmentId &&
                                        association.ArtifactId ==
                                            x.ArtifactId &&
                                        association.IsActive)
                        ) &&
                        !x.Artifact.IsDeleted)
                .Select(
                    x =>
                        new SourceEvidence(
                            x.Id,
                            x.ArtifactId,
                            command.SourceAssessmentId,
                            x.Artifact.Status,
                            x.LifecycleState,
                            x.StorageState,
                            x.FileName,
                            x.StorageObjectKey,
                            x.ContentType,
                            x.FileSizeBytes,
                            x.Sha256Hash,
                            x.Notes,
                            x.EvidenceObservedAtUtc,
                            x.FreshUntilUtc,
                            x.ExpiresAtUtc,
                            x.FinalizedAtUtc))
                .SingleOrDefaultAsync(
                    cancellationToken)
            ??
            throw Validation(
                "artifact.evidence.reuse_source_not_found",
                "Source evidence version was not found in the exact source assessment scope.");

        if (
            !string.Equals(
                sourceVersion.LifecycleState,
                ArtifactVersionLifecycleStates.Finalized,
                StringComparison.Ordinal) ||
            !sourceVersion.FinalizedAtUtc.HasValue ||
            !string.Equals(
                sourceVersion.ArtifactStatus,
                ArtifactLifecycleStates.Finalized,
                StringComparison.Ordinal)
        )
        {
            throw Validation(
                "artifact.evidence.reuse_source_not_finalized",
                "Only finalized source evidence can be reused.");
        }

        var sourceRequirements =
            await _db
                .Set<
                    AssessmentArtifactRequirement>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                            command.SourceAssessmentId &&
                        x.ArtifactId ==
                            command.SourceArtifactId)
                .Select(
                    x =>
                        new
                        {
                            x.Id,
                            x.ArtifactDefinitionVersionId
                        })
                .ToListAsync(
                    cancellationToken);

        if (sourceRequirements.Count != 1)
        {
            throw Validation(
                "artifact.evidence.reuse_source_requirement_ambiguous",
                "Source evidence must resolve to exactly one materialized artifact requirement.");
        }

        if (
            sourceRequirements[0]
                .ArtifactDefinitionVersionId !=
            targetRequirement
                .ArtifactDefinitionVersionId
        )
        {
            throw Validation(
                "artifact.evidence.reuse_definition_mismatch",
                "Source and target requirements must use the same published Artifact Definition version.");
        }

        var governance =
            new ArtifactEvidenceGovernanceTenantService(
                _db);

        var reuseDecision =
            await governance.EvaluateReuseAsync(
                command.TargetOrganizationId,
                command.SourceAssessmentId,
                command.SourceArtifactId,
                command.SourceArtifactVersionId,
                command.TargetAssessmentId,
                DateTime.UtcNow,
                cancellationToken);

        if (!reuseDecision.Allowed)
        {
            throw Validation(
                $"artifact.evidence.reuse.{reuseDecision.Code}",
                reuseDecision.Reason);
        }

        var now =
            DateTime.UtcNow;

        var targetArtifact =
            new Artifact
            {
                AssessmentId =
                    command.TargetAssessmentId,

                Name =
                    targetRequirement.Name,

                Description =
                    null,

                Status =
                    ArtifactLifecycleStates.Pending,

                IsDeleted =
                    false,

                CreatedAtUtc =
                    now,

                UpdatedAtUtc =
                    now,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        var targetVersion =
            new ArtifactVersion
            {
                ArtifactId =
                    targetArtifact.Id,

                VersionNumber =
                    1,

                FileName =
                    sourceVersion.FileName,

                StorageObjectKey =
                    sourceVersion.StorageObjectKey,

                ContentType =
                    sourceVersion.ContentType,

                FileSizeBytes =
                    sourceVersion.FileSizeBytes,

                Sha256Hash =
                    sourceVersion.Sha256Hash,

                Notes =
                    sourceVersion.Notes,

                CreatedBy =
                    actor.UserId.ToString("D"),

                CreatedAtUtc =
                    now,

                LifecycleState =
                    ArtifactVersionLifecycleStates.Draft,

                StorageState =
                    ArtifactStorageStates.Released,

                EvidenceObservedAtUtc =
                    sourceVersion.EvidenceObservedAtUtc,

                FreshUntilUtc =
                    sourceVersion.FreshUntilUtc,

                ExpiresAtUtc =
                    sourceVersion.ExpiresAtUtc
            };

        targetArtifact.CurrentVersionId =
            targetVersion.Id;

        targetArtifact.CurrentFinalizedVersionId =
            null;

        targetRequirement.ArtifactId =
            targetArtifact.Id;

        targetRequirement.Status =
            "Pending";

        targetRequirement.SatisfiedAtUtc =
            null;

        targetRequirement.UpdatedAtUtc =
            now;

        targetRequirement.ConcurrencyToken =
            Guid.NewGuid();

        var lineage =
            new ArtifactEvidenceReuseLineage
            {
                TargetOrganizationId =
                    command.TargetOrganizationId,

                SourceAssessmentId =
                    command.SourceAssessmentId,

                SourceArtifactId =
                    command.SourceArtifactId,

                SourceArtifactVersionId =
                    command.SourceArtifactVersionId,

                TargetAssessmentId =
                    command.TargetAssessmentId,

                TargetAssessmentArtifactRequirementId =
                    command
                        .TargetAssessmentArtifactRequirementId,

                TargetArtifactId =
                    targetArtifact.Id,

                TargetArtifactVersionId =
                    targetVersion.Id,

                SourceStorageObjectKeySnapshot =
                    sourceVersion.StorageObjectKey,

                SourceSha256Snapshot =
                    sourceVersion.Sha256Hash,

                SourceFileSizeBytesSnapshot =
                    sourceVersion.FileSizeBytes,

                SourceFileNameSnapshot =
                    sourceVersion.FileName,

                SourceContentTypeSnapshot =
                    sourceVersion.ContentType,

                CreatedByUserId =
                    actor.UserId,

                ActorOrganizationId =
                    actor.ActorOrganizationId,

                AccessPath =
                    actor.AccessPath,

                Designation =
                    actor.Designation,

                AccessGrantId =
                    actor.AccessGrantId,

                CreatedAtUtc =
                    now
            };

        var settings =
            await _db
                .Set<
                    ArtifactEvidenceGovernanceSettings>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                        ArtifactEvidenceGovernanceSettings
                            .SingletonId,
                    cancellationToken);

        var retentionDays =
            settings?.DefaultRetentionDays;

        if (
            retentionDays.HasValue &&
            (
                retentionDays.Value <= 0 ||
                retentionDays.Value > 36500
            )
        )
        {
            throw Validation(
                "artifact.evidence.retention_default_invalid",
                "Persisted evidence retention defaults are invalid.");
        }

        var targetRetention =
            new ArtifactEvidenceRetentionPolicy
            {
                AssessmentId =
                    command.TargetAssessmentId,

                ArtifactId =
                    targetArtifact.Id,

                ArtifactVersionId =
                    targetVersion.Id,

                RetainUntilUtc =
                    retentionDays.HasValue
                        ? now.AddDays(
                            retentionDays.Value)
                        : null,

                LegalHold =
                    false,

                ConcurrencyToken =
                    Guid.NewGuid(),

                UpdatedByUserId =
                    actor.UserId,

                UpdatedAtUtc =
                    now
            };

        _db.Artifacts.Add(
            targetArtifact);

        _db.ArtifactVersions.Add(
            targetVersion);

        _db.Set<
                ArtifactEvidenceReuseLineage>()
            .Add(
                lineage);

        _db.Set<
                ArtifactEvidenceRetentionPolicy>()
            .Add(
                targetRetention);

        _db.Set<
                ArtifactEvidenceGovernanceAuditEvent>()
            .Add(
                new ArtifactEvidenceGovernanceAuditEvent
                {
                    EventType =
                        ArtifactEvidenceGovernanceEventTypes
                            .EvidenceReused,

                    AssessmentId =
                        command.TargetAssessmentId,

                    ArtifactId =
                        targetArtifact.Id,

                    ArtifactVersionId =
                        targetVersion.Id,

                    UserId =
                        actor.UserId,

                    ActorOrganizationId =
                        actor.ActorOrganizationId,

                    TargetOrganizationId =
                        command.TargetOrganizationId,

                    AccessPath =
                        actor.AccessPath,

                    Designation =
                        actor.Designation,

                    AccessGrantId =
                        actor.AccessGrantId,

                    DetailsJson =
                        JsonSerializer.Serialize(
                            new
                            {
                                command
                                    .SourceAssessmentId,
                                command
                                    .SourceArtifactId,
                                command
                                    .SourceArtifactVersionId,
                                command
                                    .TargetAssessmentArtifactRequirementId,
                                targetArtifact.Id,
                                TargetArtifactVersionId =
                                    targetVersion.Id,
                                sourceVersion
                                    .Sha256Hash
                            }),

                    OccurredAtUtc =
                        now
                });

        try
        {
            await _db.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateException)
        {
            /*
             * Unique lineage constraints provide
             * idempotency across concurrent requests.
             */
            _db.ChangeTracker.Clear();

            var concurrent =
                await _db
                    .Set<
                        ArtifactEvidenceReuseLineage>()
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        x =>
                            x.SourceArtifactVersionId ==
                                command
                                    .SourceArtifactVersionId &&
                            x.TargetAssessmentArtifactRequirementId ==
                                command
                                    .TargetAssessmentArtifactRequirementId,
                        cancellationToken);

            if (concurrent is not null)
            {
                return ToResult(
                    concurrent,
                    wasCreated:
                        false);
            }

            throw;
        }

        return ToResult(
            lineage,
            wasCreated:
                true);
    }

    public async Task<
        IReadOnlyList<ArtifactEvidenceReuseResult>>
        ListForTargetAssessmentAsync(
            Guid targetOrganizationId,
            Guid targetAssessmentId,
            CancellationToken cancellationToken =
                default)
    {
        ValidateTargetOrganization(
            targetOrganizationId);

        if (targetAssessmentId == Guid.Empty)
        {
            throw Validation(
                "artifact.evidence.reuse_target_assessment_required",
                "Target assessment identifier is required.");
        }

        return await _db
            .Set<
                ArtifactEvidenceReuseLineage>()
            .AsNoTracking()
            .Where(
                x =>
                    x.TargetOrganizationId ==
                        targetOrganizationId &&
                    x.TargetAssessmentId ==
                        targetAssessmentId)
            .OrderByDescending(
                x => x.CreatedAtUtc)
            .Select(
                x =>
                    new ArtifactEvidenceReuseResult(
                        x.Id,
                        x.SourceAssessmentId,
                        x.SourceArtifactId,
                        x.SourceArtifactVersionId,
                        x.TargetAssessmentId,
                        x.TargetAssessmentArtifactRequirementId,
                        x.TargetArtifactId,
                        x.TargetArtifactVersionId,
                        x.SourceSha256Snapshot,
                        false))
            .ToListAsync(
                cancellationToken);
    }

    private static ActorIdentity ValidateActor(
        DefinitionActorContext actor)
    {
        ArgumentNullException.ThrowIfNull(
            actor);

        var userId =
            actor.UserId ??
            throw Validation(
                "artifact.evidence.actor_invalid",
                "Evidence reuse requires an attributed user.");

        var actorOrganizationId =
            actor.ActorOrganizationId ??
            throw Validation(
                "artifact.evidence.actor_invalid",
                "Evidence reuse requires an attributed actor organization.");

        if (
            userId == Guid.Empty ||
            actorOrganizationId == Guid.Empty ||
            string.IsNullOrWhiteSpace(
                actor.AccessPath)
        )
        {
            throw Validation(
                "artifact.evidence.actor_invalid",
                "Evidence reuse requires a complete attributed actor security context.");
        }

        return new ActorIdentity(
            userId,
            actorOrganizationId,
            actor.AccessPath!,
            actor.Designation,
            actor.AccessGrantId);
    }

    private static void ValidateTargetOrganization(
        Guid targetOrganizationId)
    {
        if (targetOrganizationId == Guid.Empty)
        {
            throw Validation(
                "artifact.evidence.target_required",
                "Target organization identifier is required.");
        }
    }

    private static ArtifactEvidenceReuseResult ToResult(
        ArtifactEvidenceReuseLineage lineage,
        bool wasCreated)
    {
        return new(
            lineage.Id,
            lineage.SourceAssessmentId,
            lineage.SourceArtifactId,
            lineage.SourceArtifactVersionId,
            lineage.TargetAssessmentId,
            lineage.TargetAssessmentArtifactRequirementId,
            lineage.TargetArtifactId,
            lineage.TargetArtifactVersionId,
            lineage.SourceSha256Snapshot,
            wasCreated);
    }

    private static ArtifactEvidenceReuseValidationException
        Validation(
            string code,
            string message)
    {
        return new(
            code,
            message);
    }

    private sealed record ActorIdentity(
        Guid UserId,
        Guid ActorOrganizationId,
        string AccessPath,
        string? Designation,
        Guid? AccessGrantId);

    private sealed record SourceEvidence(
        Guid Id,
        Guid ArtifactId,
        Guid AssessmentId,
        string ArtifactStatus,
        string LifecycleState,
        string StorageState,
        string FileName,
        string StorageObjectKey,
        string ContentType,
        long FileSizeBytes,
        string Sha256Hash,
        string? Notes,
        DateTime? EvidenceObservedAtUtc,
        DateTime? FreshUntilUtc,
        DateTime? ExpiresAtUtc,
        DateTime? FinalizedAtUtc);
}