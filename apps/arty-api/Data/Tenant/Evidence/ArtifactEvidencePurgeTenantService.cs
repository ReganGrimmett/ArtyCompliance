using Arty.Api.Services.Storage;
using System.Text.Json;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Evidence;

public sealed class ArtifactEvidencePurgeTenantService
{
    private readonly TenantDbContext _db;
    private readonly IArtifactObjectStorage _storage;
    private readonly IArtifactObjectStorageBindingSessionFactory? _bindings;

    public ArtifactEvidencePurgeTenantService(
        TenantDbContext db,
        IArtifactObjectStorage storage, IArtifactObjectStorageBindingSessionFactory? bindings = null)
    {
        _bindings = bindings;
        _db =
            db ??
            throw new ArgumentNullException(
                nameof(db));

        _storage =
            storage ??
            throw new ArgumentNullException(
                nameof(storage));
    }

    public async Task<ArtifactEvidencePurgeResult>
        PurgeAsync(
            PurgeArtifactEvidenceCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateCommand(
            command);

        /*
         * ArtifactVersion becomes immutable when finalized.
         * Therefore the physical retention lifecycle is
         * represented exclusively by append-only storage
         * transitions after finalization.
         */
        var version =
            await _db.ArtifactVersions
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            command.ArtifactVersionId &&
                        x.ArtifactId ==
                            command.ArtifactId &&
                        x.Artifact.AssessmentId ==
                            command.AssessmentId,
                    cancellationToken)
            ??
            throw new ArtifactEvidencePurgeExecutionException(
                "Evidence version was not found in the exact assessment and artifact scope.");

        var effectiveStorageState =
            await ArtifactEvidenceStorageStateResolver
                .ResolveAsync(
                    _db,
                    command.TargetOrganizationId,
                    command.AssessmentId,
                    command.ArtifactId,
                    command.ArtifactVersionId,
                    version.StorageState,
                    cancellationToken);

        if (
            string.Equals(
                effectiveStorageState,
                ArtifactStorageStates.Purged,
                StringComparison.Ordinal)
        )
        {
            return Result(
                command,
                ArtifactStorageStates.Purged,
                physicalDeleteRequired:
                    false,
                providerReportedDeleted:
                    false,
                wasAlreadyPurged:
                    true);
        }

        var governance =
            new ArtifactEvidenceGovernanceTenantService(
                _db);

        var eligibility =
            await governance.EvaluateRetentionAsync(
                command.TargetOrganizationId,
                command.AssessmentId,
                command.ArtifactId,
                command.ArtifactVersionId,
                command.NowUtc,
                cancellationToken);

        var (
            isEligible,
            eligibilityCode,
            eligibilityReason
        ) = eligibility;

        if (!isEligible)
        {
            throw new ArtifactEvidencePurgeDeniedException(
                eligibilityCode,
                eligibilityReason);
        }

        var lineage =
            await _db
                .Set<ArtifactEvidenceReuseLineage>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.TargetArtifactVersionId ==
                            command.ArtifactVersionId,
                    cancellationToken);

        /*
         * A reused target shares the source physical object.
         * Purging the target is therefore a logical
         * post-finalization transition only.
         */
        if (lineage is not null)
        {
            await ValidateReuseLineageAsync(
                command,
                version,
                lineage,
                cancellationToken);

            if (
                !string.Equals(
                    effectiveStorageState,
                    ArtifactStorageStates.Released,
                    StringComparison.Ordinal)
            )
            {
                throw new ArtifactEvidencePurgeExecutionException(
                    "Reused evidence is not in a released effective storage state for logical purge.");
            }

            AddStorageTransition(
                command,
                fromState:
                    effectiveStorageState,
                toState:
                    ArtifactStorageStates.Purged,
                reasonCode:
                    "retention_reuse_logical_purge",
                metadata:
                    new
                    {
                        PhysicalObjectDeleteRequired =
                            false,

                        ReuseLineagePreserved =
                            true
                    });

            AddAudit(
                command,
                ArtifactEvidenceGovernanceEventTypes
                    .Purged,
                new
                {
                    version.FileName,
                    version.FileSizeBytes,
                    version.Sha256Hash,

                    PhysicalObjectDeleteRequired =
                        false,

                    StorageProviderReportedDeleted =
                        false,

                    ReuseLineagePreserved =
                        true
                });

            await _db.SaveChangesAsync(
                cancellationToken);

            return Result(
                command,
                ArtifactStorageStates.Purged,
                physicalDeleteRequired:
                    false,
                providerReportedDeleted:
                    false,
                wasAlreadyPurged:
                    false);
        }

        if (
            !string.Equals(
                effectiveStorageState,
                ArtifactStorageStates.Released,
                StringComparison.Ordinal) &&
            !string.Equals(
                effectiveStorageState,
                ArtifactStorageStates.PurgePending,
                StringComparison.Ordinal)
        )
        {
            throw new ArtifactEvidencePurgeExecutionException(
                "Only released evidence or a previously interrupted purge can enter physical retention purge.");
        }

        ValidateStoredObjectIdentity(
            version);

        /*
         * Persist PurgePending BEFORE crossing the provider
         * boundary. If provider deletion fails, download and
         * reuse governance see PurgePending and fail closed.
         */
        if (
            string.Equals(
                effectiveStorageState,
                ArtifactStorageStates.Released,
                StringComparison.Ordinal)
        )
        {
            AddStorageTransition(
                command,
                fromState:
                    ArtifactStorageStates.Released,
                toState:
                    ArtifactStorageStates.PurgePending,
                reasonCode:
                    "retention_purge_requested",
                metadata:
                    new
                    {
                        version.FileName,
                        version.FileSizeBytes,
                        version.Sha256Hash,

                        PhysicalObjectDeleteRequired =
                            true
                    });

            AddAudit(
                command,
                ArtifactEvidenceGovernanceEventTypes
                    .PurgeRequested,
                new
                {
                    version.FileName,
                    version.FileSizeBytes,
                    version.Sha256Hash,

                    PhysicalObjectDeleteRequired =
                        true
                });

            await _db.SaveChangesAsync(
                cancellationToken);

            effectiveStorageState =
                ArtifactStorageStates.PurgePending;
        }

        ArtifactObjectStorageDeleteResult
            providerResult;

        try
        {
            providerResult =
                await (await ArtifactEvidenceStorageRegistration.ResolveAsync(_db, command.TargetOrganizationId, version, _storage, _bindings, cancellationToken)).DeleteAsync(
                    new ArtifactObjectStorageDeleteRequest(
                        command.TargetOrganizationId,
                        version.StorageObjectKey,
                        version.FileSizeBytes,
                        version.Sha256Hash),
                    cancellationToken);
        }
        catch (OperationCanceledException)
            when (
                cancellationToken
                    .IsCancellationRequested)
        {
            throw;
        }
        catch (ArtifactObjectStorageUnavailableException)
        {
            throw;
        }
        catch (NotSupportedException)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw new ArtifactEvidencePurgeExecutionException(
                "Artifact storage deletion failed. The immutable evidence version remains purge-pending in the storage transition ledger.",
                exception);
        }

        if (
            providerResult is null ||
            !string.Equals(
                providerResult.StorageObjectKey,
                version.StorageObjectKey,
                StringComparison.Ordinal)
        )
        {
            throw new ArtifactEvidencePurgeExecutionException(
                "Storage provider deletion result did not match the exact persisted evidence object.");
        }

        AddStorageTransition(
            command,
            fromState:
                ArtifactStorageStates.PurgePending,
            toState:
                ArtifactStorageStates.Purged,
            reasonCode:
                "retention_purge_completed",
            metadata:
                new
                {
                    version.FileName,
                    version.FileSizeBytes,
                    version.Sha256Hash,

                    StorageProviderReportedDeleted =
                        providerResult.WasDeleted
                });

        AddAudit(
            command,
            ArtifactEvidenceGovernanceEventTypes
                .Purged,
            new
            {
                version.FileName,
                version.FileSizeBytes,
                version.Sha256Hash,

                PhysicalObjectDeleteRequired =
                    true,

                StorageProviderReportedDeleted =
                    providerResult.WasDeleted,

                ReuseLineagePreserved =
                    false
            });

        await _db.SaveChangesAsync(
            cancellationToken);

        return Result(
            command,
            ArtifactStorageStates.Purged,
            physicalDeleteRequired:
                true,
            providerReportedDeleted:
                providerResult.WasDeleted,
            wasAlreadyPurged:
                false);
    }

    private async Task ValidateReuseLineageAsync(
        PurgeArtifactEvidenceCommand command,
        ArtifactVersion targetVersion,
        ArtifactEvidenceReuseLineage lineage,
        CancellationToken cancellationToken)
    {
        if (
            lineage.TargetOrganizationId !=
                command.TargetOrganizationId ||
            lineage.TargetAssessmentId !=
                command.AssessmentId ||
            lineage.TargetArtifactId !=
                command.ArtifactId ||
            lineage.TargetArtifactVersionId !=
                command.ArtifactVersionId ||
            !MatchesSnapshot(
                targetVersion,
                lineage)
        )
        {
            throw LineageFailure();
        }

        var sourceVersion =
            await _db.ArtifactVersions
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            lineage.SourceArtifactVersionId &&
                        x.ArtifactId ==
                            lineage.SourceArtifactId &&
                        x.Artifact.AssessmentId ==
                            lineage.SourceAssessmentId,
                    cancellationToken);

        if (
            sourceVersion is null ||
            !MatchesSnapshot(
                sourceVersion,
                lineage)
        )
        {
            throw LineageFailure();
        }
    }

    private static bool MatchesSnapshot(
        ArtifactVersion version,
        ArtifactEvidenceReuseLineage lineage)
    {
        return
            string.Equals(
                version.StorageObjectKey,
                lineage.SourceStorageObjectKeySnapshot,
                StringComparison.Ordinal) &&
            string.Equals(
                version.FileName,
                lineage.SourceFileNameSnapshot,
                StringComparison.Ordinal) &&
            string.Equals(
                version.ContentType,
                lineage.SourceContentTypeSnapshot,
                StringComparison.Ordinal) &&
            version.FileSizeBytes ==
                lineage.SourceFileSizeBytesSnapshot &&
            string.Equals(
                version.Sha256Hash,
                lineage.SourceSha256Snapshot,
                StringComparison.OrdinalIgnoreCase);
    }

    private void AddStorageTransition(
        PurgeArtifactEvidenceCommand command,
        string fromState,
        string toState,
        string reasonCode,
        object metadata)
    {
        /*
         * IMPORTANT:
         * Never mutate ArtifactVersion.StorageState here.
         * Finalized evidence versions are immutable historical
         * records. The transition ledger is authoritative for
         * post-finalization physical retention state.
         */
        _db.ArtifactStorageStateTransitions.Add(
            new ArtifactStorageStateTransition
            {
                OrganizationId =
                    command.TargetOrganizationId,

                AssessmentId =
                    command.AssessmentId,

                ArtifactId =
                    command.ArtifactId,

                ArtifactVersionId =
                    command.ArtifactVersionId,

                ArtifactMalwareScanId =
                    null,

                FromState =
                    fromState,

                ToState =
                    toState,

                ReasonCode =
                    reasonCode,

                UserId =
                    command.Actor.UserId,

                ActorOrganizationId =
                    command.Actor.ActorOrganizationId,

                AccessPath =
                    command.Actor.AccessPath,

                Designation =
                    command.Actor.Designation,

                AccessGrantId =
                    command.Actor.AccessGrantId,

                MetadataJson =
                    JsonSerializer.Serialize(
                        metadata)
            });
    }

    private void AddAudit(
        PurgeArtifactEvidenceCommand command,
        string eventType,
        object details)
    {
        _db.Set<
                ArtifactEvidenceGovernanceAuditEvent>()
            .Add(
                new ArtifactEvidenceGovernanceAuditEvent
                {
                    EventType =
                        eventType,

                    AssessmentId =
                        command.AssessmentId,

                    ArtifactId =
                        command.ArtifactId,

                    ArtifactVersionId =
                        command.ArtifactVersionId,

                    UserId =
                        command.Actor.UserId
                            .GetValueOrDefault(),

                    ActorOrganizationId =
                        command.Actor
                            .ActorOrganizationId
                            .GetValueOrDefault(),

                    TargetOrganizationId =
                        command.TargetOrganizationId,

                    AccessPath =
                        command.Actor.AccessPath!,

                    Designation =
                        command.Actor.Designation,

                    AccessGrantId =
                        command.Actor.AccessGrantId,

                    DetailsJson =
                        JsonSerializer.Serialize(
                            details),

                    OccurredAtUtc =
                        command.NowUtc
                });
    }

    private static void ValidateCommand(
        PurgeArtifactEvidenceCommand command)
    {
        if (
            command.TargetOrganizationId ==
                Guid.Empty ||
            command.AssessmentId ==
                Guid.Empty ||
            command.ArtifactId ==
                Guid.Empty ||
            command.ArtifactVersionId ==
                Guid.Empty
        )
        {
            throw new ArtifactEvidencePurgeExecutionException(
                "Evidence purge requires an exact target organization, assessment, artifact, and artifact version.");
        }

        if (
            command.NowUtc.Kind !=
                DateTimeKind.Utc
        )
        {
            throw new ArtifactEvidencePurgeExecutionException(
                "Evidence purge requires a UTC execution timestamp.");
        }

        ArgumentNullException.ThrowIfNull(
            command.Actor);

        if (
            !command.Actor.UserId.HasValue ||
            command.Actor.UserId.Value ==
                Guid.Empty ||
            !command.Actor.ActorOrganizationId
                .HasValue ||
            command.Actor.ActorOrganizationId
                .Value ==
                Guid.Empty ||
            string.IsNullOrWhiteSpace(
                command.Actor.AccessPath)
        )
        {
            throw new ArtifactEvidencePurgeExecutionException(
                "Evidence purge requires an attributed actor security context.");
        }
    }

    private static void ValidateStoredObjectIdentity(
        ArtifactVersion version)
    {
        if (
            string.IsNullOrWhiteSpace(
                version.StorageObjectKey) ||
            version.StorageObjectKey.Length >
                4096 ||
            ContainsControlCharacters(
                version.StorageObjectKey)
        )
        {
            throw new ArtifactEvidencePurgeExecutionException(
                "Persisted evidence storage identity is invalid.");
        }

        if (version.FileSizeBytes <= 0)
        {
            throw new ArtifactEvidencePurgeExecutionException(
                "Persisted evidence size is invalid.");
        }

        if (!IsSha256(version.Sha256Hash))
        {
            throw new ArtifactEvidencePurgeExecutionException(
                "Persisted evidence integrity hash is invalid.");
        }
    }

    private static bool IsSha256(
        string? value)
    {
        if (
            string.IsNullOrWhiteSpace(value) ||
            value.Length != 64
        )
        {
            return false;
        }

        foreach (var character in value)
        {
            var isHex =
                character is >= '0' and <= '9' ||
                character is >= 'a' and <= 'f' ||
                character is >= 'A' and <= 'F';

            if (!isHex)
            {
                return false;
            }
        }

        return true;
    }

    private static bool ContainsControlCharacters(
        string value)
    {
        foreach (var character in value)
        {
            if (char.IsControl(character))
            {
                return true;
            }
        }

        return false;
    }

    private static
        ArtifactEvidencePurgeExecutionException
        LineageFailure()
    {
        return new ArtifactEvidencePurgeExecutionException(
            "Evidence reuse lineage failed immutable storage identity validation.");
    }

    private static ArtifactEvidencePurgeResult Result(
        PurgeArtifactEvidenceCommand command,
        string effectiveStorageState,
        bool physicalDeleteRequired,
        bool providerReportedDeleted,
        bool wasAlreadyPurged)
    {
        return new ArtifactEvidencePurgeResult(
            command.AssessmentId,
            command.ArtifactId,
            command.ArtifactVersionId,
            effectiveStorageState,
            physicalDeleteRequired,
            providerReportedDeleted,
            wasAlreadyPurged);
    }
}
