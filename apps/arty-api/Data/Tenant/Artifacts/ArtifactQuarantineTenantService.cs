using System.Text.Json;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed class ArtifactQuarantineTenantService
{
    private readonly TenantDbContext _db;
    private readonly IArtifactMalwareScanner _scanner;

    public ArtifactQuarantineTenantService(
        TenantDbContext db,
        IArtifactMalwareScanner scanner)
    {
        _db =
            db ??
            throw new ArgumentNullException(
                nameof(db));

        _scanner =
            scanner ??
            throw new ArgumentNullException(
                nameof(scanner));
    }

    public async Task<ArtifactQuarantineResult>
        GetAsync(
            Guid organizationId,
            Guid? assessmentId,
            Guid artifactId,
            Guid artifactVersionId,
            CancellationToken cancellationToken = default)
    {
        var version =
            await GetVersionAsync(
                organizationId,
                assessmentId,
                artifactId,
                artifactVersionId,
                cancellationToken);

        var scan =
            await _db.ArtifactMalwareScans
                .AsNoTracking()
                .Where(
                    x =>
                        x.OrganizationId ==
                            organizationId &&
                        x.AssessmentId ==
                            assessmentId &&
                        x.ArtifactId ==
                            artifactId &&
                        x.ArtifactVersionId ==
                            artifactVersionId)
                .OrderByDescending(
                    x => x.AttemptNumber)
                .FirstOrDefaultAsync(
                    cancellationToken);

        if (scan is null)
        {
            throw Validation(
                "artifact.quarantine.scan_not_found",
                "No malware scan exists for this Artifact version in the target organization.");
        }

        return Result(
            version,
            scan);
    }

    public async Task<ArtifactQuarantineResult>
        StartAsync(
            StartArtifactMalwareScanCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        ValidateActor(command.Actor);

        var version =
            await GetVersionAsync(
                command.OrganizationId,
                command.AssessmentId,
                command.ArtifactId,
                command.ArtifactVersionId,
                cancellationToken);

        var latest =
            await _db.ArtifactMalwareScans
                .Where(
                    x =>
                        x.OrganizationId ==
                            command.OrganizationId &&
                        x.AssessmentId ==
                            command.AssessmentId &&
                        x.ArtifactId ==
                            command.ArtifactId &&
                        x.ArtifactVersionId ==
                            command.ArtifactVersionId)
                .OrderByDescending(
                    x => x.AttemptNumber)
                .FirstOrDefaultAsync(
                    cancellationToken);

        var canScanReleasedEvidence =
            string.Equals(
                version.StorageState,
                ArtifactStorageStates.Released,
                StringComparison.Ordinal) &&
            latest is not null &&
            !latest.ReleaseGateRequired;

        if (
            !string.Equals(
                version.StorageState,
                ArtifactStorageStates.Quarantined,
                StringComparison.Ordinal) &&
            !canScanReleasedEvidence
        )
        {
            throw Validation(
                "artifact.quarantine.scan_requires_admitted_evidence",
                "Only quarantined evidence or administrator-released evidence awaiting its background scan can be scanned.");
        }

        if (
            latest is not null &&
            latest.Status ==
                ArtifactMalwareScanStates.Running)
        {
            return Result(
                version,
                latest);
        }

        if (
            latest is not null &&
            (
                latest.Status ==
                    ArtifactMalwareScanStates.Clean ||
                latest.Status ==
                    ArtifactMalwareScanStates.Malicious
            ))
        {
            return Result(
                version,
                latest);
        }

        ArtifactMalwareScan scan;

        if (
            latest is null ||
            latest.Status ==
                ArtifactMalwareScanStates.Error)
        {
            scan =
                new ArtifactMalwareScan
                {
                    OrganizationId =
                        command.OrganizationId,

                    AssessmentId =
                        command.AssessmentId,

                    ArtifactId =
                        command.ArtifactId,

                    ArtifactVersionId =
                        command.ArtifactVersionId,

                    AttemptNumber =
                        checked(
                            (
                                latest?
                                    .AttemptNumber ??
                                0
                            ) +
                            1),

                    Status =
                        ArtifactMalwareScanStates.Pending,

                    ReleaseGateRequired =
                        latest?.ReleaseGateRequired ??
                        true,

                    RequestedByUserId =
                        command.Actor.UserId,

                    ActorOrganizationId =
                        command.Actor.ActorOrganizationId,

                    AccessPath =
                        command.Actor.AccessPath,

                    Designation =
                        command.Actor.Designation,

                    AccessGrantId =
                        command.Actor.AccessGrantId,

                    RequestedAtUtc =
                        DateTime.UtcNow,

                    ConcurrencyToken =
                        Guid.NewGuid()
                };

            _db.ArtifactMalwareScans.Add(scan);

            await _db.SaveChangesAsync(
                cancellationToken);
        }
        else
        {
            scan = latest;
        }

        var job =
            await _scanner.StartAsync(
                ScannerRequest(
                    command.OrganizationId,
                    command.AssessmentId,
                    command.ArtifactId,
                    version,
                    scan),
                cancellationToken);

        if (string.IsNullOrWhiteSpace(
                job.ProviderScanId))
        {
            throw new ArtifactMalwareScannerUnavailableException(
                "Malware scanner returned an invalid provider scan identifier.");
        }

        scan.ProviderScanId =
            job.ProviderScanId;

        scan.Status =
            ArtifactMalwareScanStates.Running;

        scan.StartedAtUtc =
            DateTime.UtcNow;

        scan.LastCheckedAtUtc =
            scan.StartedAtUtc;

        scan.ConcurrencyToken =
            Guid.NewGuid();

        AddLifecycleEvent(
            command.AssessmentId,
            command.ArtifactId,
            command.ArtifactVersionId,
            "artifact.malware_scan.started",
            command.Actor,
            new
            {
                ScanId = scan.Id,
                scan.AttemptNumber
            });

        await SaveAsync(cancellationToken);

        return Result(
            version,
            scan);
    }

    public async Task<ArtifactQuarantineResult>
        RefreshAsync(
            RefreshArtifactMalwareScanCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        ValidateActor(command.Actor);

        var version =
            await GetVersionAsync(
                command.OrganizationId,
                command.AssessmentId,
                command.ArtifactId,
                command.ArtifactVersionId,
                cancellationToken);

        var scan =
            await _db.ArtifactMalwareScans
                .Where(
                    x =>
                        x.OrganizationId ==
                            command.OrganizationId &&
                        x.AssessmentId ==
                            command.AssessmentId &&
                        x.ArtifactId ==
                            command.ArtifactId &&
                        x.ArtifactVersionId ==
                            command.ArtifactVersionId)
                .OrderByDescending(
                    x => x.AttemptNumber)
                .FirstOrDefaultAsync(
                    cancellationToken)
            ??
            throw Validation(
                "artifact.quarantine.scan_not_found",
                "No malware scan exists for this Artifact version.");

        if (ArtifactMalwareScanStates.IsTerminal(
                scan.Status))
        {
            return Result(
                version,
                scan);
        }

        if (
            scan.Status !=
                ArtifactMalwareScanStates.Running ||
            string.IsNullOrWhiteSpace(
                scan.ProviderScanId))
        {
            throw Validation(
                "artifact.quarantine.scan_not_running",
                "Artifact malware scan is not currently running.");
        }

        var providerResult =
            await _scanner.GetResultAsync(
                ScannerRequest(
                    command.OrganizationId,
                    command.AssessmentId,
                    command.ArtifactId,
                    version,
                    scan),
                scan.ProviderScanId,
                cancellationToken);

        var verification =
            ArtifactMalwareScanResultVerifier.Verify(
                version.StorageObjectKey,
                version.FileSizeBytes,
                version.Sha256Hash,
                providerResult);

        scan.LastCheckedAtUtc =
            DateTime.UtcNow;

        scan.EngineName =
            Normalize(providerResult.EngineName);

        scan.EngineVersion =
            Normalize(providerResult.EngineVersion);

        scan.SignatureVersion =
            Normalize(providerResult.SignatureVersion);

        scan.DetectionName =
            Normalize(providerResult.DetectionName);

        scan.ProviderResultCode =
            Normalize(providerResult.ProviderResultCode);

        scan.ErrorCode =
            Normalize(providerResult.ErrorCode);

        scan.ErrorMessage =
            Normalize(providerResult.ErrorMessage);

        scan.VerifiedStorageObjectKey =
            providerResult.StorageObjectKey;

        scan.VerifiedBytes =
            providerResult.Bytes;

        scan.VerifiedSha256 =
            providerResult.Sha256
                .ToLowerInvariant();

        if (!verification.IsValid)
        {
            scan.Status =
                ArtifactMalwareScanStates.Error;

            scan.ErrorCode =
                "artifact.quarantine.provider_identity_mismatch";

            scan.ErrorMessage =
                string.Join(
                    " ",
                    verification.Errors);

            scan.CompletedAtUtc =
                DateTime.UtcNow;

            scan.ConcurrencyToken =
                Guid.NewGuid();

            AddLifecycleEvent(
                command.AssessmentId,
                command.ArtifactId,
                command.ArtifactVersionId,
                "artifact.malware_scan.identity_mismatch",
                command.Actor,
                new
                {
                    ScanId = scan.Id
                });

            await SaveAsync(cancellationToken);

            throw Validation(
                "artifact.quarantine.provider_identity_mismatch",
                "Scanner result did not match the exact quarantined object.");
        }

        if (
            providerResult.Status ==
                ArtifactMalwareScanStates.Pending ||
            providerResult.Status ==
                ArtifactMalwareScanStates.Running)
        {
            scan.Status =
                ArtifactMalwareScanStates.Running;

            scan.ConcurrencyToken =
                Guid.NewGuid();

            await SaveAsync(cancellationToken);

            return Result(
                version,
                scan);
        }

        if (providerResult.Status ==
            ArtifactMalwareScanStates.Error)
        {
            scan.Status =
                ArtifactMalwareScanStates.Error;

            scan.CompletedAtUtc =
                providerResult.ObservedAtUtc;

            scan.ConcurrencyToken =
                Guid.NewGuid();

            AddLifecycleEvent(
                command.AssessmentId,
                command.ArtifactId,
                command.ArtifactVersionId,
                "artifact.malware_scan.failed",
                command.Actor,
                new
                {
                    ScanId = scan.Id,
                    scan.ErrorCode
                });

            await SaveAsync(cancellationToken);

            return Result(
                version,
                scan);
        }

        if (providerResult.Status ==
            ArtifactMalwareScanStates.Clean)
        {
            ApplyStorageTransition(
                command,
                version,
                scan,
                ArtifactStorageStates.Released,
                "malware_scan_clean",
                new
                {
                    scan.EngineName,
                    scan.EngineVersion,
                    scan.SignatureVersion
                });

            scan.Status =
                ArtifactMalwareScanStates.Clean;

            scan.CompletedAtUtc =
                providerResult.ObservedAtUtc;

            scan.ConcurrencyToken =
                Guid.NewGuid();

            /*
             * Retention is snapshotted at the trusted
             * server-side release boundary. Subsequent
             * changes to the organization default do not
             * rewrite this evidence version.
             */
            var retentionInitialization =
                await InitializeRetentionSnapshotAsync(
                    command,
                    version,
                    DateTime.UtcNow,
                    cancellationToken);

            AddLifecycleEvent(
                command.AssessmentId,
                command.ArtifactId,
                command.ArtifactVersionId,
                "artifact.storage.released",
                command.Actor,
                new
                {
                    ScanId = scan.Id,
                    scan.EngineName,
                    scan.SignatureVersion,
                    RetentionPolicyInitialized =
                        retentionInitialization.Initialized,
                    retentionInitialization
                        .DefaultRetentionDays,
                    retentionInitialization
                        .RetainUntilUtc
                });

            await SaveAsync(cancellationToken);

            return Result(
                version,
                scan);
        }

        if (providerResult.Status ==
            ArtifactMalwareScanStates.Malicious)
        {
            ApplyStorageTransition(
                command,
                version,
                scan,
                ArtifactStorageStates.Rejected,
                "malware_detected",
                new
                {
                    scan.EngineName,
                    scan.SignatureVersion,
                    scan.DetectionName
                });

            scan.Status =
                ArtifactMalwareScanStates.Malicious;

            scan.CompletedAtUtc =
                providerResult.ObservedAtUtc;

            scan.ConcurrencyToken =
                Guid.NewGuid();
            var artifact =
                version.Artifact;

            if (artifact.CurrentVersionId ==
                version.Id)
            {
                artifact.Status =
                    ArtifactLifecycleStates.Rejected;

                artifact.UpdatedAtUtc =
                    DateTime.UtcNow;

                artifact.ConcurrencyToken =
                    Guid.NewGuid();
            }

            AddLifecycleEvent(
                command.AssessmentId,
                command.ArtifactId,
                command.ArtifactVersionId,
                "artifact.storage.rejected",
                command.Actor,
                new
                {
                    ScanId = scan.Id,
                    scan.EngineName,
                    scan.SignatureVersion,
                    scan.DetectionName
                });

            await SaveAsync(cancellationToken);

            return Result(
                version,
                scan);
        }

        throw Validation(
            "artifact.quarantine.scanner_status_invalid",
            "Scanner returned an unsupported terminal status.");
    }

    private async Task<RetentionInitializationResult>
        InitializeRetentionSnapshotAsync(
            RefreshArtifactMalwareScanCommand command,
            ArtifactVersion version,
            DateTime releasedAtUtc,
            CancellationToken cancellationToken)
    {
        var existing =
            await _db
                .Set<
                    ArtifactEvidenceRetentionPolicy>()
                .SingleOrDefaultAsync(
                    x =>
                        x.ArtifactVersionId ==
                            version.Id,
                    cancellationToken);

        if (existing is not null)
        {
            /*
             * Terminal malware results are idempotent.
             * If a retained snapshot already exists,
             * never recalculate it from today's tenant
             * settings.
             */
            return new(
                Initialized:
                    false,
                DefaultRetentionDays:
                    null,
                existing.RetainUntilUtc);
        }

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

        var defaultRetentionDays =
            settings?
                .DefaultRetentionDays;

        if (
            defaultRetentionDays.HasValue &&
            (
                defaultRetentionDays.Value <= 0 ||
                defaultRetentionDays.Value > 36500
            )
        )
        {
            /*
             * Corrupt persisted governance must not
             * allow evidence release with an ambiguous
             * retention result.
             */
            throw Validation(
                "artifact.evidence.retention_default_invalid",
                "Persisted evidence retention defaults are invalid.");
        }

        DateTime? retainUntilUtc =
            defaultRetentionDays.HasValue
                ? releasedAtUtc.AddDays(
                    defaultRetentionDays.Value)
                : null;

        _db.Set<
                ArtifactEvidenceRetentionPolicy>()
            .Add(
                new ArtifactEvidenceRetentionPolicy
                {
                    AssessmentId =
                        command.AssessmentId,

                    ArtifactId =
                        command.ArtifactId,

                    ArtifactVersionId =
                        version.Id,

                    RetainUntilUtc =
                        retainUntilUtc,

                    LegalHold =
                        false,

                    LegalHoldReason =
                        null,

                    LegalHoldByUserId =
                        null,

                    LegalHoldAtUtc =
                        null,

                    UpdatedByUserId =
                        command.Actor.UserId,

                    UpdatedAtUtc =
                        releasedAtUtc,

                    ConcurrencyToken =
                        Guid.NewGuid()
                });

        return new(
            Initialized:
                true,
            defaultRetentionDays,
            retainUntilUtc);
    }
    private void ApplyStorageTransition(
        RefreshArtifactMalwareScanCommand command,
        ArtifactVersion version,
        ArtifactMalwareScan scan,
        string targetState,
        string reasonCode,
        object metadata)
    {
        var fromState =
            version.StorageState;
        foreach (
            var file
            in version.Files)
        {
            if (
                !string.Equals(
                    file.StorageState,
                    targetState,
                    StringComparison.Ordinal))
            {
                file.StorageState =
                    targetState;
            }
        }

        if (string.Equals(
                fromState,
                targetState,
                StringComparison.Ordinal))
        {
            return;
        }

        version.StorageState =
            targetState;

        _db.ArtifactStorageStateTransitions.Add(
            new ArtifactStorageStateTransition
            {
                OrganizationId =
                    command.OrganizationId,

                AssessmentId =
                    command.AssessmentId,

                ArtifactId =
                    command.ArtifactId,

                ArtifactVersionId =
                    version.Id,

                ArtifactMalwareScanId =
                    scan.Id,

                FromState =
                    fromState,

                ToState =
                    targetState,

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
                        metadata),

                OccurredAtUtc =
                    DateTime.UtcNow
            });
    }
    private async Task<ArtifactVersion>
        GetVersionAsync(
            Guid organizationId,
            Guid? assessmentId,
            Guid artifactId,
            Guid artifactVersionId,
            CancellationToken cancellationToken)
    {
        if (
            await ArtifactIngestionScopeQuery
                .FindAsync(
                    _db,
                    organizationId,
                    assessmentId,
                    artifactId,
                    cancellationToken)
            is null)
        {
            throw Validation(
                "artifact.quarantine.artifact_not_found",
                "Artifact was not found in the authorized Organization or Assessment ingestion scope.");
        }

        return
            await _db.ArtifactVersions
                .Include(
                    x =>
                        x.Artifact)
                .Include(
                    x =>
                        x.Files)
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            artifactVersionId &&
                        x.ArtifactId ==
                            artifactId,
                    cancellationToken)
            ??
            throw Validation(
                "artifact.quarantine.version_not_found",
                "Artifact version was not found.");
    }

    private static ArtifactMalwareScanRequest
        ScannerRequest(
            Guid organizationId,
            Guid? assessmentId,
            Guid artifactId,
            ArtifactVersion version,
            ArtifactMalwareScan scan)
    {
        return new ArtifactMalwareScanRequest(
            organizationId,
            assessmentId,
            artifactId,
            version.Id,
            scan.Id,
            version.StorageObjectKey,
            version.ContentType,
            version.FileSizeBytes,
            version.Sha256Hash);
    }

    private void AddLifecycleEvent(
        Guid? assessmentId,
        Guid artifactId,
        Guid artifactVersionId,
        string eventType,
        DefinitionActorContext actor,
        object metadata)
    {
        _db.ArtifactLifecycleEvents.Add(
            new ArtifactLifecycleEvent
            {
                AssessmentId =
                    assessmentId,

                ArtifactId =
                    artifactId,

                ArtifactVersionId =
                    artifactVersionId,

                EventType =
                    eventType,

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
                    JsonSerializer.Serialize(
                        metadata),

                OccurredAtUtc =
                    DateTime.UtcNow
            });
    }

    private async Task SaveAsync(
        CancellationToken cancellationToken)
    {
        await _db.SaveChangesAsync(
            cancellationToken);
    }

    private static void ValidateActor(
        DefinitionActorContext actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (string.IsNullOrWhiteSpace(
                actor.AccessPath))
        {
            throw Validation(
                "artifact.quarantine.actor_invalid",
                "Artifact quarantine operations require an attributed security context.");
        }
    }

    private static string? Normalize(
        string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    private static ArtifactQuarantineValidationException
        Validation(
            string code,
            string message)
    {
        return new ArtifactQuarantineValidationException(
            code,
            message);
    }

    private static ArtifactQuarantineResult Result(
        ArtifactVersion version,
        ArtifactMalwareScan? scan)
    {
        return new ArtifactQuarantineResult(
            version.ArtifactId,
            version.Id,
            version.StorageState,
            scan?.Id,
            scan?.AttemptNumber,
            scan?.Status,
            scan?.EngineName,
            scan?.EngineVersion,
            scan?.SignatureVersion,
            scan?.DetectionName,
            scan?.ErrorCode,
            scan?.ErrorMessage,
            scan?.StartedAtUtc,
            scan?.CompletedAtUtc);
    }
    private sealed record RetentionInitializationResult(
        bool Initialized,
        int? DefaultRetentionDays,
        DateTime? RetainUntilUtc);
}
