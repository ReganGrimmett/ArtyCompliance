using System.Text.Json;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed class ArtifactLifecycleTenantService
{
    private readonly TenantDbContext _db;

    public ArtifactLifecycleTenantService(
        TenantDbContext db)
    {
        _db =
            db ??
            throw new ArgumentNullException(
                nameof(db));
    }

    public async Task<ArtifactLifecycleResult>
        TransitionAsync(
            ArtifactLifecycleTransitionCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateActor(
            command.Actor);

        var artifact =
            await GetArtifactAsync(
                command.AssessmentId,
                command.ArtifactId,
                includeArchived:
                    false,
                cancellationToken);

        EnsureToken(
            artifact,
            command.ExpectedConcurrencyToken);

        if (!ArtifactLifecycleStates.All.Contains(
                command.TargetState))
        {
            throw Validation(
                "artifact.lifecycle.state_invalid",
                "Artifact lifecycle target state is invalid.");
        }

        if (
            command.TargetState ==
                ArtifactLifecycleStates.Archived ||
            command.TargetState ==
                ArtifactLifecycleStates.Finalized)
        {
            throw Validation(
                "artifact.lifecycle.special_transition_required",
                "Archive and finalization require their dedicated lifecycle operations.");
        }

        if (!ArtifactLifecycleStateMachine.CanTransition(
                artifact.Status,
                command.TargetState))
        {
            throw Validation(
                "artifact.lifecycle.transition_invalid",
                $"Artifact cannot transition from '{artifact.Status}' to '{command.TargetState}'.");
        }

        var previousState =
            artifact.Status;

        artifact.Status =
            command.TargetState;

        Touch(
            artifact);

        AddEvent(
            command.AssessmentId,
            artifact,
            null,
            "artifact.state_changed",
            previousState,
            artifact.Status,
            command.Reason,
            command.Actor,
            new
            {
                PreviousState =
                    previousState,
                TargetState =
                    command.TargetState
            });

        await SaveAsync(
            cancellationToken);

        return Result(
            artifact);
    }

    public async Task<ArtifactVersionResult>
        SetFreshnessAsync(
            ArtifactVersionFreshnessCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateActor(
            command.Actor);

        var artifact =
            await GetArtifactAsync(
                command.AssessmentId,
                command.ArtifactId,
                false,
                cancellationToken);

        var version =
            await GetVersionAsync(
                artifact.Id,
                command.ArtifactVersionId,
                cancellationToken);

        EnsureDraftVersion(
            version);

        var window =
            new ArtifactFreshnessWindow(
                command.EvidenceObservedAtUtc,
                command.FreshUntilUtc,
                command.ExpiresAtUtc);

        var errors =
            ArtifactFreshnessEvaluator.Validate(
                window);

        if (errors.Count > 0)
        {
            throw Validation(
                errors[0].Code,
                errors[0].Message);
        }

        version.EvidenceObservedAtUtc =
            command.EvidenceObservedAtUtc;

        version.FreshUntilUtc =
            command.FreshUntilUtc;

        version.ExpiresAtUtc =
            command.ExpiresAtUtc;

        AddEvent(
            command.AssessmentId,
            artifact,
            version.Id,
            "artifact.version_freshness_set",
            null,
            null,
            null,
            command.Actor,
            new
            {
                command.EvidenceObservedAtUtc,
                command.FreshUntilUtc,
                command.ExpiresAtUtc
            });

        await SaveAsync(
            cancellationToken);

        return VersionResult(
            version,
            DateTime.UtcNow);
    }

    public async Task<ArtifactVersionResult>
        ReplaceVersionAsync(
            ReplaceArtifactVersionCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateActor(
            command.Actor);

        ValidateReplacementInput(
            command);

        var artifact =
            await GetArtifactAsync(
                command.AssessmentId,
                command.ArtifactId,
                false,
                cancellationToken);

        EnsureToken(
            artifact,
            command.ExpectedConcurrencyToken);

        if (artifact.CurrentVersionId !=
            command.ExpectedCurrentVersionId)
        {
            throw new ArtifactLifecycleConcurrencyException(
                "The Artifact current version changed before replacement.");
        }

        _ =
            await GetVersionAsync(
                artifact.Id,
                command.ExpectedCurrentVersionId,
                cancellationToken);

        var freshness =
            new ArtifactFreshnessWindow(
                command.EvidenceObservedAtUtc,
                command.FreshUntilUtc,
                command.ExpiresAtUtc);

        var freshnessErrors =
            ArtifactFreshnessEvaluator.Validate(
                freshness);

        if (freshnessErrors.Count > 0)
        {
            throw Validation(
                freshnessErrors[0].Code,
                freshnessErrors[0].Message);
        }

        var latestVersionNumber =
            await _db.ArtifactVersions
                .Where(
                    x =>
                        x.ArtifactId ==
                            artifact.Id)
                .Select(
                    x =>
                        (int?)x.VersionNumber)
                .MaxAsync(
                    cancellationToken) ??
            0;

        var replacement =
            new ArtifactVersion
            {
                ArtifactId =
                    artifact.Id,

                VersionNumber =
                    checked(
                        latestVersionNumber +
                        1),

                LifecycleState =
                    ArtifactVersionLifecycleStates.Draft,

                FileName =
                    command.FileName.Trim(),

                StorageObjectKey =
                    command.StorageObjectKey.Trim(),

                ContentType =
                    string.IsNullOrWhiteSpace(
                        command.ContentType)
                        ? "application/octet-stream"
                        : command.ContentType.Trim(),

                FileSizeBytes =
                    command.FileSizeBytes,

                Sha256Hash =
                    command.Sha256Hash
                        .Trim()
                        .ToLowerInvariant(),

                Notes =
                    Normalize(
                        command.Notes),

                CreatedBy =
                    Normalize(
                        command.CreatedBy),

                EvidenceObservedAtUtc =
                    command.EvidenceObservedAtUtc,

                FreshUntilUtc =
                    command.FreshUntilUtc,

                ExpiresAtUtc =
                    command.ExpiresAtUtc,

                ReplacesVersionId =
                    command.ExpectedCurrentVersionId,

                ReplacementReason =
                    command.ReplacementReason.Trim(),

                CreatedAtUtc =
                    DateTime.UtcNow
            };

        _db.ArtifactVersions.Add(
            replacement);

        var previousState =
            artifact.Status;

        artifact.CurrentVersionId =
            replacement.Id;

        artifact.Status =
            ArtifactLifecycleStates.Pending;

        Touch(
            artifact);

        AddEvent(
            command.AssessmentId,
            artifact,
            replacement.Id,
            "artifact.version_replaced",
            previousState,
            artifact.Status,
            command.ReplacementReason,
            command.Actor,
            new
            {
                ReplacedVersionId =
                    command.ExpectedCurrentVersionId,
                ReplacementVersionId =
                    replacement.Id,
                replacement.VersionNumber
            });

        await SaveAsync(
            cancellationToken);

        return VersionResult(
            replacement,
            DateTime.UtcNow);
    }

    public async Task<ArtifactVersionResult>
        FinalizeVersionAsync(
            FinalizeArtifactVersionCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateActor(
            command.Actor);

        IDbContextTransaction? transaction =
            null;

        if (_db.Database.IsRelational())
        {
            transaction =
                await _db.Database
                    .BeginTransactionAsync(
                        cancellationToken);
        }

        try
        {
            var artifact =
                await GetArtifactAsync(
                    command.AssessmentId,
                    command.ArtifactId,
                    false,
                    cancellationToken);

            EnsureToken(
                artifact,
                command.ExpectedConcurrencyToken);

            var requireQaApproval =
                await ResolveRequireQaApprovalAsync(
                    command.AssessmentId,
                    cancellationToken);

            if (requireQaApproval)
            {
                if (!string.Equals(
                        artifact.Status,
                        ArtifactLifecycleStates.Approved,
                        StringComparison.Ordinal))
                {
                    throw Validation(
                        "artifact.lifecycle.approval_required",
                        "Artifact must be approved before its evidence version can be finalized because QA approval is required.");
                }
            }
            else if (
                !string.Equals(
                    artifact.Status,
                    ArtifactLifecycleStates.Pending,
                    StringComparison.Ordinal) &&
                !string.Equals(
                    artifact.Status,
                    ArtifactLifecycleStates.Approved,
                    StringComparison.Ordinal))
            {
                throw Validation(
                    "artifact.lifecycle.governed_state_required",
                    "Evidence in an active or adverse review state cannot bypass that state during finalization.");
            }

            var version =
                await GetVersionAsync(
                    artifact.Id,
                    command.ArtifactVersionId,
                    cancellationToken);

            EnsureDraftVersion(
                version);

            if (artifact.CurrentVersionId !=
                version.Id)
            {
                throw Validation(
                    "artifact.lifecycle.current_version_required",
                    "Only the current Artifact version can be finalized.");
            }

            if (!string.Equals(
                    version.StorageState,
                    ArtifactStorageStates.Released,
                    StringComparison.Ordinal))
            {
                throw Validation(
                    "artifact.lifecycle.storage_release_required",
                    "Artifact evidence must pass the storage quarantine boundary before finalization.");
            }

            var freshness =
                ArtifactFreshnessEvaluator.Evaluate(
                    Window(
                        version),
                    DateTime.UtcNow);

            if (freshness ==
                ArtifactFreshnessStates.Expired)
            {
                throw Validation(
                    "artifact.lifecycle.expired_version",
                    "Expired evidence cannot be finalized.");
            }

            version.LifecycleState =
                ArtifactVersionLifecycleStates.Finalized;

            version.FinalizedAtUtc =
                DateTime.UtcNow;

            version.FinalizedByUserId =
                command.Actor.UserId;

            var previousState =
                artifact.Status;

            artifact.Status =
                ArtifactLifecycleStates.Finalized;

            artifact.CurrentFinalizedVersionId =
                version.Id;

            Touch(
                artifact);

            AddEvent(
                command.AssessmentId,
                artifact,
                version.Id,
                "artifact.version_finalized",
                previousState,
                artifact.Status,
                null,
                command.Actor,
                new
                {
                    version.VersionNumber,
                    FreshnessState =
                        freshness,
                    version.Sha256Hash,
                    RequireQaApproval =
                        requireQaApproval,
                    FinalizedWithoutQaApproval =
                        !requireQaApproval &&
                        !string.Equals(
                            previousState,
                            ArtifactLifecycleStates.Approved,
                            StringComparison.Ordinal)
                });

            await SaveAsync(
                cancellationToken);

            if (transaction is not null)
            {
                await transaction.CommitAsync(
                    cancellationToken);
            }

            return VersionResult(
                version,
                DateTime.UtcNow);
        }
        finally
        {
            if (transaction is not null)
            {
                await transaction.DisposeAsync();
            }
        }
    }

    public async Task<ArtifactLifecycleResult>
        ArchiveAsync(
            ArchiveArtifactCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateActor(
            command.Actor);

        var artifact =
            await GetArtifactAsync(
                command.AssessmentId,
                command.ArtifactId,
                true,
                cancellationToken);

        EnsureToken(
            artifact,
            command.ExpectedConcurrencyToken);

        if (artifact.IsDeleted)
        {
            return Result(
                artifact);
        }

        var previousState =
            artifact.Status;

        artifact.ArchivedFromStatus =
            artifact.Status;

        artifact.Status =
            ArtifactLifecycleStates.Archived;

        artifact.IsDeleted =
            true;

        artifact.DeletedAtUtc =
            DateTime.UtcNow;

        artifact.ArchiveReason =
            Normalize(
                command.Reason);

        Touch(
            artifact);

        AddEvent(
            command.AssessmentId,
            artifact,
            artifact.CurrentVersionId,
            "artifact.archived",
            previousState,
            artifact.Status,
            command.Reason,
            command.Actor,
            null);

        await SaveAsync(
            cancellationToken);

        return Result(
            artifact);
    }

    public async Task<ArtifactLifecycleResult>
        RestoreAsync(
            RestoreArtifactCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateActor(
            command.Actor);

        var artifact =
            await GetArtifactAsync(
                command.AssessmentId,
                command.ArtifactId,
                true,
                cancellationToken);

        EnsureToken(
            artifact,
            command.ExpectedConcurrencyToken);

        if (!artifact.IsDeleted)
        {
            return Result(
                artifact);
        }

        var previousState =
            artifact.Status;

        artifact.Status =
            string.IsNullOrWhiteSpace(
                artifact.ArchivedFromStatus)
                ? ArtifactLifecycleStates.Pending
                : artifact.ArchivedFromStatus;

        artifact.IsDeleted =
            false;

        artifact.DeletedAtUtc =
            null;

        artifact.RestoredAtUtc =
            DateTime.UtcNow;

        artifact.ArchivedFromStatus =
            null;

        artifact.ArchiveReason =
            null;

        Touch(
            artifact);

        AddEvent(
            command.AssessmentId,
            artifact,
            artifact.CurrentVersionId,
            "artifact.restored",
            previousState,
            artifact.Status,
            null,
            command.Actor,
            null);

        await SaveAsync(
            cancellationToken);

        return Result(
            artifact);
    }

    public async Task<Guid>
        BindVersionAsync(
            BindArtifactVersionCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateActor(
            command.Actor);

        if (
            !string.Equals(
                command.BindingType,
                ArtifactBindingTypes.AssessmentEvidence,
                StringComparison.Ordinal) &&
            !string.Equals(
                command.BindingType,
                ArtifactBindingTypes.RequirementSatisfaction,
                StringComparison.Ordinal))
        {
            throw Validation(
                "artifact.binding.type_invalid",
                "Artifact binding type is invalid.");
        }

        var artifact =
            await GetArtifactAsync(
                command.AssessmentId,
                command.ArtifactId,
                false,
                cancellationToken);

        var version =
            await GetVersionAsync(
                artifact.Id,
                command.ArtifactVersionId,
                cancellationToken);

        if (
            version.FinalizedAtUtc is null ||
            !string.Equals(
                version.LifecycleState,
                ArtifactVersionLifecycleStates.Finalized,
                StringComparison.Ordinal))
        {
            throw Validation(
                "artifact.binding.finalized_version_required",
                "Only finalized Artifact versions can be bound to an assessment.");
        }

        var freshness =
            ArtifactFreshnessEvaluator.Evaluate(
                Window(version),
                DateTime.UtcNow);

        if (freshness ==
            ArtifactFreshnessStates.Expired)
        {
            throw Validation(
                "artifact.binding.expired_version",
                "Expired evidence cannot satisfy an assessment binding.");
        }

        AssessmentArtifactRequirement? requirement =
            null;

        if (command.AssessmentArtifactRequirementId.HasValue)
        {
            requirement =
                await _db.AssessmentArtifactRequirements
                    .SingleOrDefaultAsync(
                        x =>
                            x.Id ==
                                command.AssessmentArtifactRequirementId.Value &&
                            x.AssessmentId ==
                                command.AssessmentId,
                        cancellationToken);

            if (requirement is null)
            {
                throw Validation(
                    "artifact.binding.requirement_not_found",
                    "Assessment Artifact Requirement was not found.");
            }

            if (
                requirement.ArtifactId.HasValue &&
                requirement.ArtifactId.Value !=
                    artifact.Id)
            {
                throw Validation(
                    "artifact.binding.requirement_artifact_mismatch",
                    "Assessment Artifact Requirement is already associated with another Artifact.");
            }

            requirement.ArtifactId =
                artifact.Id;

            requirement.Status =
                AssessmentArtifactRequirementStatuses.Satisfied;

            requirement.SatisfiedAtUtc =
                DateTime.UtcNow;

            requirement.UpdatedAtUtc =
                DateTime.UtcNow;

            requirement.ConcurrencyToken =
                Guid.NewGuid();
        }

        var existing =
            await _db.AssessmentArtifactVersionBindings
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.AssessmentId ==
                            command.AssessmentId &&
                        x.ArtifactId ==
                            artifact.Id &&
                        x.ArtifactVersionId ==
                            version.Id &&
                        x.BindingType ==
                            command.BindingType &&
                        x.AssessmentArtifactRequirementId ==
                            command.AssessmentArtifactRequirementId,
                    cancellationToken);

        if (existing is not null)
        {
            return existing.Id;
        }

        var binding =
            new AssessmentArtifactVersionBinding
            {
                AssessmentId =
                    command.AssessmentId,

                AssessmentArtifactRequirementId =
                    command.AssessmentArtifactRequirementId,

                ArtifactId =
                    artifact.Id,

                ArtifactVersionId =
                    version.Id,

                BindingType =
                    command.BindingType,

                BoundByUserId =
                    command.Actor.UserId,

                ActorOrganizationId =
                    command.Actor.ActorOrganizationId,

                AccessPath =
                    command.Actor.AccessPath,

                Designation =
                    command.Actor.Designation,

                AccessGrantId =
                    command.Actor.AccessGrantId,

                BoundAtUtc =
                    DateTime.UtcNow
            };

        _db.AssessmentArtifactVersionBindings.Add(
            binding);

        AddEvent(
            command.AssessmentId,
            artifact,
            version.Id,
            "artifact.version_bound",
            null,
            null,
            null,
            command.Actor,
            new
            {
                command.BindingType,
                command.AssessmentArtifactRequirementId,
                FreshnessState =
                    freshness
            });

        await SaveAsync(
            cancellationToken);

        return binding.Id;
    }

    private async Task<Artifact>
        GetArtifactAsync(
            Guid assessmentId,
            Guid artifactId,
            bool includeArchived,
            CancellationToken cancellationToken)
    {
        var query =
            _db.Artifacts
                .ForAssessment(
                    _db,
                    assessmentId)
                .Where(
                    artifact =>
                        artifact.Id ==
                            artifactId);

        if (!includeArchived)
        {
            query =
                query.Where(
                    artifact =>
                        !artifact.IsDeleted);
        }

        return
            await query.SingleOrDefaultAsync(
                cancellationToken)
            ??
            throw Validation(
                "artifact.not_found",
                "Artifact was not found.");
    }

    private async Task<ArtifactVersion>
        GetVersionAsync(
            Guid artifactId,
            Guid versionId,
            CancellationToken cancellationToken)
    {
        return
            await _db.ArtifactVersions
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            versionId &&
                        x.ArtifactId ==
                            artifactId,
                    cancellationToken)
            ??
            throw Validation(
                "artifact.version.not_found",
                "Artifact version was not found.");
    }

    private void AddEvent(
        Guid assessmentId,
        Artifact artifact,
        Guid? versionId,
        string eventType,
        string? previousState,
        string? newState,
        string? reason,
        DefinitionActorContext actor,
        object? metadata)
    {
        _db.ArtifactLifecycleEvents.Add(
            new ArtifactLifecycleEvent
            {
                AssessmentId =
                    assessmentId,

                ArtifactId =
                    artifact.Id,

                ArtifactVersionId =
                    versionId,

                EventType =
                    eventType,

                PreviousState =
                    previousState,

                NewState =
                    newState,

                Reason =
                    Normalize(
                        reason),

                UserId =
                    actor.UserId,

                ActorOrganizationId =
                    actor.ActorOrganizationId,

                AccessPath =
                    actor.AccessPath,

                Designation =
                    actor.Designation,

                AccessGrantId =
                    actor.AccessGrantId,

                MetadataJson =
                    metadata is null
                        ? "{}"
                        : JsonSerializer.Serialize(
                            metadata),

                OccurredAtUtc =
                    DateTime.UtcNow
            });
    }

    private async Task SaveAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            await _db.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ArtifactLifecycleConcurrencyException(
                "Artifact lifecycle data changed during the operation.");
        }
    }

    private static void Touch(
        Artifact artifact)
    {
        artifact.UpdatedAtUtc =
            DateTime.UtcNow;

        artifact.ConcurrencyToken =
            Guid.NewGuid();
    }

    private static void EnsureToken(
        Artifact artifact,
        Guid expectedToken)
    {
        if (artifact.ConcurrencyToken !=
            expectedToken)
        {
            throw new ArtifactLifecycleConcurrencyException(
                "Artifact was modified by another operation.");
        }
    }

    private static void EnsureDraftVersion(
        ArtifactVersion version)
    {
        if (
            version.FinalizedAtUtc.HasValue ||
            string.Equals(
                version.LifecycleState,
                ArtifactVersionLifecycleStates.Finalized,
                StringComparison.Ordinal))
        {
            throw Validation(
                "artifact.version.finalized_immutable",
                "Finalized Artifact versions cannot be modified.");
        }
    }

    private async Task<bool>
        ResolveRequireQaApprovalAsync(
            Guid assessmentId,
            CancellationToken cancellationToken)
    {
        var assessmentOverride =
            await _db.Assessments
                .AsNoTracking()
                .Where(
                    x =>
                        x.Id ==
                            assessmentId)
                .Select(
                    x =>
                        x.RequireArtifactQaApproval)
                .SingleAsync(
                    cancellationToken);

        var organizationDefault =
            await _db
                .Set<
                    Arty.Api.Data.Tenant.Entities.ArtifactEvidenceGovernanceSettings>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.Id ==
                        Arty.Api.Data.Tenant.Entities.ArtifactEvidenceGovernanceSettings
                            .SingletonId)
                .Select(
                    x =>
                        (bool?)
                        x.RequireArtifactQaApproval)
                .SingleOrDefaultAsync(
                    cancellationToken);

        return Arty.Application.Artifacts
            .ArtifactEvidenceQaPolicy
            .ResolveRequireQaApproval(
                assessmentOverride,
                organizationDefault);
    }
    private static void ValidateActor(
        DefinitionActorContext actor)
    {
        ArgumentNullException.ThrowIfNull(
            actor);

        if (string.IsNullOrWhiteSpace(
                actor.AccessPath))
        {
            throw Validation(
                "artifact.actor.invalid",
                "Artifact lifecycle operations require an actor access path.");
        }
    }

    private static void ValidateReplacementInput(
        ReplaceArtifactVersionCommand command)
    {
        if (string.IsNullOrWhiteSpace(
                command.FileName))
        {
            throw Validation(
                "artifact.version.file_name_required",
                "File name is required.");
        }

        if (string.IsNullOrWhiteSpace(
                command.StorageObjectKey))
        {
            throw Validation(
                "artifact.version.storage_key_required",
                "Storage object key is required.");
        }

        if (
            string.IsNullOrWhiteSpace(
                command.Sha256Hash) ||
            command.Sha256Hash.Trim().Length !=
                64)
        {
            throw Validation(
                "artifact.version.sha256_invalid",
                "A 64-character SHA-256 hash is required.");
        }

        if (command.FileSizeBytes < 0)
        {
            throw Validation(
                "artifact.version.file_size_invalid",
                "File size cannot be negative.");
        }

        if (string.IsNullOrWhiteSpace(
                command.ReplacementReason))
        {
            throw Validation(
                "artifact.version.replacement_reason_required",
                "Artifact version replacement requires a reason.");
        }
    }

    private static ArtifactFreshnessWindow Window(
        ArtifactVersion version)
    {
        return new ArtifactFreshnessWindow(
            version.EvidenceObservedAtUtc,
            version.FreshUntilUtc,
            version.ExpiresAtUtc);
    }

    private static ArtifactLifecycleValidationException
        Validation(
            string code,
            string message)
    {
        return new ArtifactLifecycleValidationException(
            code,
            message);
    }

    private static string? Normalize(
        string? value)
    {
        return string.IsNullOrWhiteSpace(
                value)
            ? null
            : value.Trim();
    }

    private static ArtifactLifecycleResult Result(
        Artifact artifact)
    {
        return new ArtifactLifecycleResult(
            artifact.Id,
            artifact.Status,
            artifact.CurrentVersionId,
            artifact.CurrentFinalizedVersionId,
            artifact.ConcurrencyToken,
            artifact.IsDeleted);
    }

    private static ArtifactVersionResult VersionResult(
        ArtifactVersion version,
        DateTime asOfUtc)
    {
        return new ArtifactVersionResult(
            version.Id,
            version.VersionNumber,
            version.LifecycleState,
            ArtifactFreshnessEvaluator.Evaluate(
                Window(version),
                asOfUtc),
            version.ReplacesVersionId);
    }
}
