using System.Text.Json;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Evidence;

public sealed class
    ArtifactEvidenceGovernanceTenantService
{
    private readonly TenantDbContext _db;

    public ArtifactEvidenceGovernanceTenantService(
        TenantDbContext db)
    {
        _db =
            db ??
            throw new ArgumentNullException(
                nameof(db));
    }

    public async Task<
        ArtifactEvidenceGovernanceSettingsResult>
        GetSettingsAsync(
            Guid targetOrganizationId,
            CancellationToken cancellationToken =
                default)
    {
        ValidateTargetOrganization(
            targetOrganizationId);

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

        if (settings is null)
        {
            /*
             * Read-side behavior is deliberately
             * non-mutating and fail closed.
             */
            return new(
                RequireArtifactQaApproval:
                    true,
                HoldArtimationEvidenceForSecurityClearance:
                    true,
                DefaultRetentionDays:
                    null,
                IsPersisted:
                    false,
                ConcurrencyToken:
                    null,
                UpdatedAtUtc:
                    null);
        }

        return SettingsResult(
            settings);
    }

    public async Task<
        ArtifactEvidenceGovernanceSettingsResult>
        UpdateSettingsAsync(
            UpdateArtifactEvidenceGovernanceSettingsCommand
                command,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateTargetOrganization(
            command.TargetOrganizationId);

        ValidateActor(
            command.Actor);

        if (
            command.DefaultRetentionDays.HasValue &&
            (
                command.DefaultRetentionDays.Value <= 0 ||
                command.DefaultRetentionDays.Value > 36500
            )
        )
        {
            throw Validation(
                "artifact.evidence.retention_days_invalid",
                "Default retention days must be between 1 and 36500, or null for indefinite retention.");
        }

        var settings =
            await _db
                .Set<
                    ArtifactEvidenceGovernanceSettings>()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                        ArtifactEvidenceGovernanceSettings
                            .SingletonId,
                    cancellationToken);

        var now =
            DateTime.UtcNow;

        if (settings is null)
        {
            if (
                command.ExpectedConcurrencyToken
                    .HasValue
            )
            {
                throw Concurrency(
                    "Evidence governance settings do not yet exist; creation requires an empty concurrency token.");
            }

            settings =
                new ArtifactEvidenceGovernanceSettings
                {
                    Id =
                        ArtifactEvidenceGovernanceSettings
                            .SingletonId,

                    RequireArtifactQaApproval =
                        command
                            .RequireArtifactQaApproval,

                    HoldArtimationEvidenceForSecurityClearance =
                        command
                            .HoldArtimationEvidenceForSecurityClearance,

                    DefaultRetentionDays =
                        command.DefaultRetentionDays,

                    UpdatedByUserId =
                        command.Actor.UserId,

                    UpdatedAtUtc =
                        now,

                    ConcurrencyToken =
                        Guid.NewGuid()
                };

            _db.Set<
                    ArtifactEvidenceGovernanceSettings>()
                .Add(
                    settings);
        }
        else
        {
            if (
                !command.ExpectedConcurrencyToken
                    .HasValue ||
                command.ExpectedConcurrencyToken
                    .Value !=
                    settings.ConcurrencyToken
            )
            {
                throw Concurrency(
                    "Evidence governance settings changed during the operation.");
            }

            settings.RequireArtifactQaApproval =
                command.RequireArtifactQaApproval;

            settings.HoldArtimationEvidenceForSecurityClearance =
                command.HoldArtimationEvidenceForSecurityClearance;

            settings.DefaultRetentionDays =
                command.DefaultRetentionDays;

            settings.UpdatedByUserId =
                command.Actor.UserId;

            settings.UpdatedAtUtc =
                now;

            settings.ConcurrencyToken =
                Guid.NewGuid();
        }

        AddAudit(
            command.TargetOrganizationId,
            command.Actor,
            ArtifactEvidenceGovernanceEventTypes
                .SettingsUpdated,
            assessmentId: null,
            artifactId: null,
            artifactVersionId: null,
            new
            {
                settings.RequireArtifactQaApproval,
                settings.HoldArtimationEvidenceForSecurityClearance,
                settings.DefaultRetentionDays
            },
            now);

        await SaveAsync(
            cancellationToken);

        return SettingsResult(
            settings);
    }

    public async Task<
        ArtifactEvidenceQaResolutionResult>
        ResolveQaPolicyAsync(
            Guid targetOrganizationId,
            Guid assessmentId,
            CancellationToken cancellationToken =
                default)
    {
        ValidateTargetOrganization(
            targetOrganizationId);

        if (assessmentId == Guid.Empty)
        {
            throw Validation(
                "artifact.evidence.assessment_required",
                "Assessment identifier is required.");
        }

        var assessment =
            await _db.Assessments
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                        assessmentId,
                    cancellationToken)
            ??
            throw Validation(
                "artifact.evidence.assessment_not_found",
                "Assessment was not found in the active tenant.");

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

        var organizationDefault =
            settings?
                .RequireArtifactQaApproval;

        var effective =
            ArtifactEvidenceQaPolicy
                .ResolveRequireQaApproval(
                    assessment
                        .RequireArtifactQaApproval,
                    organizationDefault);

        return new(
            assessment.Id,
            assessment
                .RequireArtifactQaApproval,
            organizationDefault,
            effective);
    }

    public async Task<
        ArtifactEvidenceRetentionResult>
        GetRetentionAsync(
            Guid targetOrganizationId,
            Guid assessmentId,
            Guid artifactId,
            Guid artifactVersionId,
            CancellationToken cancellationToken =
                default)
    {
        ValidateTargetOrganization(
            targetOrganizationId);

        await LoadVersionScopeAsync(
            assessmentId,
            artifactId,
            artifactVersionId,
            cancellationToken);

        var retention =
            await _db
                .Set<
                    ArtifactEvidenceRetentionPolicy>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.ArtifactVersionId ==
                        artifactVersionId,
                    cancellationToken);

        if (retention is null)
        {
            /*
             * Existing/legacy evidence without an
             * explicit retention snapshot remains
             * indefinite. A later lifecycle integration
             * initializes defaults for newly released
             * evidence without retroactively rewriting
             * historical evidence.
             */
            return new(
                assessmentId,
                artifactId,
                artifactVersionId,
                RetainUntilUtc:
                    null,
                LegalHold:
                    false,
                LegalHoldReason:
                    null,
                LegalHoldByUserId:
                    null,
                LegalHoldAtUtc:
                    null,
                HasExplicitPolicy:
                    false,
                ConcurrencyToken:
                    null,
                UpdatedAtUtc:
                    null);
        }

        return RetentionResult(
            retention,
            hasExplicitPolicy:
                true);
    }

    public async Task<
        ArtifactEvidenceRetentionResult>
        SetRetentionAsync(
            SetArtifactEvidenceRetentionCommand
                command,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateTargetOrganization(
            command.TargetOrganizationId);

        ValidateActor(
            command.Actor);

        var versionScope =
            await LoadVersionScopeAsync(
                command.AssessmentId,
                command.ArtifactId,
                command.ArtifactVersionId,
                cancellationToken);

        if (
            command.RetainUntilUtc.HasValue &&
            command.RetainUntilUtc.Value <=
                versionScope.CreatedAtUtc
        )
        {
            throw Validation(
                "artifact.evidence.retention_deadline_invalid",
                "Retention deadline must be later than the evidence version creation time.");
        }

        var normalizedHoldReason =
            Normalize(
                command.LegalHoldReason);

        if (
            command.LegalHold &&
            normalizedHoldReason is null
        )
        {
            throw Validation(
                "artifact.evidence.legal_hold_reason_required",
                "A legal-hold reason is required when legal hold is enabled.");
        }

        var retention =
            await _db
                .Set<
                    ArtifactEvidenceRetentionPolicy>()
                .SingleOrDefaultAsync(
                    x =>
                        x.ArtifactVersionId ==
                        command.ArtifactVersionId,
                    cancellationToken);

        var now =
            DateTime.UtcNow;

        var previousLegalHold =
            retention?.LegalHold ??
            false;

        if (retention is null)
        {
            if (
                command.ExpectedConcurrencyToken
                    .HasValue
            )
            {
                throw Concurrency(
                    "Evidence retention policy does not yet exist; creation requires an empty concurrency token.");
            }

            retention =
                new ArtifactEvidenceRetentionPolicy
                {
                    AssessmentId =
                        command.AssessmentId,

                    ArtifactId =
                        command.ArtifactId,

                    ArtifactVersionId =
                        command.ArtifactVersionId,

                    RetainUntilUtc =
                        command.RetainUntilUtc,

                    LegalHold =
                        command.LegalHold,

                    LegalHoldReason =
                        command.LegalHold
                            ? normalizedHoldReason
                            : null,

                    LegalHoldByUserId =
                        command.LegalHold
                            ? command.Actor.UserId
                            : null,

                    LegalHoldAtUtc =
                        command.LegalHold
                            ? now
                            : null,

                    UpdatedByUserId =
                        command.Actor.UserId,

                    UpdatedAtUtc =
                        now,

                    ConcurrencyToken =
                        Guid.NewGuid()
                };

            _db.Set<
                    ArtifactEvidenceRetentionPolicy>()
                .Add(
                    retention);
        }
        else
        {
            if (
                !command.ExpectedConcurrencyToken
                    .HasValue ||
                command.ExpectedConcurrencyToken
                    .Value !=
                    retention.ConcurrencyToken
            )
            {
                throw Concurrency(
                    "Evidence retention policy changed during the operation.");
            }

            /*
             * The persisted redundant scope is itself
             * a tamper-detection boundary.
             */
            if (
                retention.AssessmentId !=
                    command.AssessmentId ||
                retention.ArtifactId !=
                    command.ArtifactId
            )
            {
                throw Validation(
                    "artifact.evidence.retention_scope_mismatch",
                    "Persisted retention scope does not match the requested evidence version.");
            }

            retention.RetainUntilUtc =
                command.RetainUntilUtc;

            retention.LegalHold =
                command.LegalHold;

            retention.LegalHoldReason =
                command.LegalHold
                    ? normalizedHoldReason
                    : null;

            retention.LegalHoldByUserId =
                command.LegalHold
                    ? command.Actor.UserId
                    : null;

            retention.LegalHoldAtUtc =
                command.LegalHold
                    ? (
                        previousLegalHold
                            ? retention.LegalHoldAtUtc
                            : now
                    )
                    : null;

            retention.UpdatedByUserId =
                command.Actor.UserId;

            retention.UpdatedAtUtc =
                now;

            retention.ConcurrencyToken =
                Guid.NewGuid();
        }

        var eventType =
            !previousLegalHold &&
            command.LegalHold
                ? ArtifactEvidenceGovernanceEventTypes
                    .LegalHoldSet
                : previousLegalHold &&
                  !command.LegalHold
                    ? ArtifactEvidenceGovernanceEventTypes
                        .LegalHoldReleased
                    : ArtifactEvidenceGovernanceEventTypes
                        .RetentionSet;

        AddAudit(
            command.TargetOrganizationId,
            command.Actor,
            eventType,
            command.AssessmentId,
            command.ArtifactId,
            command.ArtifactVersionId,
            new
            {
                retention.RetainUntilUtc,
                retention.LegalHold,
                retention.LegalHoldReason,
                PreviousLegalHold =
                    previousLegalHold
            },
            now);

        await SaveAsync(
            cancellationToken);

        return RetentionResult(
            retention,
            hasExplicitPolicy:
                true);
    }

    public async Task<ArtifactEvidenceDecision>
        EvaluateDownloadAsync(
            Guid targetOrganizationId,
            Guid assessmentId,
            Guid artifactId,
            Guid artifactVersionId,
            DateTime nowUtc,
            CancellationToken cancellationToken =
                default)
    {
        ValidateTargetOrganization(
            targetOrganizationId);

        var qa =
            await ResolveQaPolicyAsync(
                targetOrganizationId,
                assessmentId,
                cancellationToken);

        var snapshot =
            await LoadAccessSnapshotAsync(
                targetOrganizationId,
                assessmentId,
                artifactId,
                artifactVersionId,
                cancellationToken);
return ArtifactEvidenceAccessRules
            .EvaluateDownload(
                snapshot,
                qa.RequireQaApproval,
                nowUtc);
    }

    public async Task<ArtifactEvidenceDecision>
        EvaluateExternalVisibilityAsync(
            Guid targetOrganizationId,
            Guid assessmentId,
            Guid artifactId,
            Guid artifactVersionId,
            DateTime nowUtc,
            CancellationToken cancellationToken =
                default)
    {
        ValidateTargetOrganization(
            targetOrganizationId);

        var snapshot =
            await LoadAccessSnapshotAsync(
                targetOrganizationId,
                assessmentId,
                artifactId,
                artifactVersionId,
                cancellationToken);
return ArtifactEvidenceAccessRules
            .EvaluateExternalVisibility(
                snapshot,
                nowUtc);
    }
    public async Task<ArtifactEvidenceDecision>
        EvaluateReuseAsync(
            Guid targetOrganizationId,
            Guid sourceAssessmentId,
            Guid sourceArtifactId,
            Guid sourceArtifactVersionId,
            Guid targetAssessmentId,
            DateTime nowUtc,
            CancellationToken cancellationToken =
                default)
    {
        ValidateTargetOrganization(
            targetOrganizationId);

        /*
         * The scan organization is historical evidence of
         * which tenant boundary released this version.
         * A caller cannot relabel it as another tenant.
         */
        var authoritativeOrganizationId =
            await _db.ArtifactMalwareScans
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                            sourceAssessmentId &&
                        x.ArtifactId ==
                            sourceArtifactId &&
                        x.ArtifactVersionId ==
                            sourceArtifactVersionId)
                .OrderByDescending(
                    x => x.AttemptNumber)
                .Select(
                    x => (Guid?)x.OrganizationId)
                .FirstOrDefaultAsync(
                    cancellationToken);

        if (
            authoritativeOrganizationId.HasValue &&
            authoritativeOrganizationId.Value !=
                targetOrganizationId
        )
        {
            return new ArtifactEvidenceDecision(
                false,
                ArtifactEvidenceDecisionCodes
                    .CrossTenantReuseDenied,
                "Evidence cannot be reused across target organization boundaries.");
        }

        var source =
            await LoadAccessSnapshotAsync(
                targetOrganizationId,
                sourceAssessmentId,
                sourceArtifactId,
                sourceArtifactVersionId,
                cancellationToken);
return ArtifactEvidenceAccessRules
            .EvaluateReuse(
                source,
                targetOrganizationId,
                targetAssessmentId,
                nowUtc);
    }
    public async Task<ArtifactEvidenceDecision>
        EvaluateRetentionAsync(
            Guid targetOrganizationId,
            Guid assessmentId,
            Guid artifactId,
            Guid artifactVersionId,
            DateTime nowUtc,
            CancellationToken cancellationToken =
                default)
    {
        var retention =
            await GetRetentionAsync(
                targetOrganizationId,
                assessmentId,
                artifactId,
                artifactVersionId,
                cancellationToken);

                var storageState =
            await _db.ArtifactVersions
                .AsNoTracking()
                .Where(
                    x =>
                        x.Id ==
                            artifactVersionId &&
                        x.ArtifactId ==
                            artifactId &&
                        x.Artifact.AssessmentId ==
                            assessmentId)
                .Select(
                    x => x.StorageState)
                .SingleOrDefaultAsync(
                    cancellationToken);

        if (storageState is null)
        {
            throw Validation(
                "artifact.evidence.version_not_found",
                "Evidence version was not found in the exact assessment and artifact scope.");
        }

        storageState =
            await ArtifactEvidenceStorageStateResolver
                .ResolveAsync(
                    _db,
                    targetOrganizationId,
                    assessmentId,
                    artifactId,
                    artifactVersionId,
                    storageState,
                    cancellationToken);

        if (
            string.Equals(
                storageState,
                ArtifactStorageStates.Purged,
                StringComparison.Ordinal)
        )
        {
            return new ArtifactEvidenceDecision(
                false,
                ArtifactEvidenceDecisionCodes
                    .AlreadyPurged,
                "Evidence physical storage has already been purged.");
        }
var hasReuseReferences =
            await _db
                .Set<
                    ArtifactEvidenceReuseLineage>()
                .AsNoTracking()
                .AnyAsync(
                    x =>
                        x.SourceArtifactVersionId ==
                            artifactVersionId &&
                        !_db
                            .ArtifactStorageStateTransitions
                            .Any(
                                transition =>
                                    transition.OrganizationId ==
                                        targetOrganizationId &&
                                    transition.AssessmentId ==
                                        x.TargetAssessmentId &&
                                    transition.ArtifactId ==
                                        x.TargetArtifactId &&
                                    transition.ArtifactVersionId ==
                                        x.TargetArtifactVersionId &&
                                    transition.ToState ==
                                        ArtifactStorageStates.Purged),
                    cancellationToken);

        if (hasReuseReferences)
        {
            return new ArtifactEvidenceDecision(
                false,
                ArtifactEvidenceDecisionCodes
                    .ActiveReuseReference,
                "Evidence referenced by another assessment cannot be purged.");
        }

        return ArtifactEvidenceAccessRules
            .EvaluateRetentionPurge(
                new ArtifactEvidenceRetentionSnapshot(
                    retention.LegalHold,
                    retention.RetainUntilUtc),
                nowUtc);
    }

    public async Task<
        IReadOnlyList<
            ArtifactEvidenceGovernanceAuditResult>>
        ListAuditAsync(
            Guid targetOrganizationId,
            Guid? assessmentId,
            CancellationToken cancellationToken =
                default)
    {
        ValidateTargetOrganization(
            targetOrganizationId);

        if (
            assessmentId.HasValue &&
            assessmentId.Value == Guid.Empty
        )
        {
            throw Validation(
                "artifact.evidence.assessment_required",
                "Assessment identifier cannot be empty.");
        }

        var query =
            _db.Set<
                    ArtifactEvidenceGovernanceAuditEvent>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.TargetOrganizationId ==
                            targetOrganizationId);

        if (assessmentId.HasValue)
        {
            query =
                query.Where(
                    x =>
                        x.AssessmentId ==
                            assessmentId.Value);
        }

        return await query
            .OrderByDescending(
                x => x.OccurredAtUtc)
            .ThenByDescending(
                x => x.Id)
            .Select(
                x =>
                    new ArtifactEvidenceGovernanceAuditResult(
                        x.Id,
                        x.EventType,
                        x.AssessmentId,
                        x.ArtifactId,
                        x.ArtifactVersionId,
                        x.UserId,
                        x.ActorOrganizationId,
                        x.TargetOrganizationId,
                        x.AccessPath,
                        x.Designation,
                        x.AccessGrantId,
                        x.DetailsJson,
                        x.OccurredAtUtc))
            .ToListAsync(
                cancellationToken);
    }
    private async Task<ArtifactEvidenceAccessSnapshot>
        LoadAccessSnapshotAsync(
            Guid targetOrganizationId,
            Guid assessmentId,
            Guid artifactId,
            Guid artifactVersionId,
            CancellationToken cancellationToken)
    {
        if (
            assessmentId == Guid.Empty ||
            artifactId == Guid.Empty ||
            artifactVersionId == Guid.Empty
        )
        {
            throw Validation(
                "artifact.evidence.identity_required",
                "Assessment, artifact, and artifact-version identifiers are required.");
        }

        var evidence =
            await _db.ArtifactVersions
                .AsNoTracking()
                .Where(
                    x =>
                        x.Id ==
                            artifactVersionId &&
                        x.ArtifactId ==
                            artifactId &&
                        x.Artifact.AssessmentId ==
                            assessmentId)
                .Select(
                    x =>
                        new ArtifactEvidenceAccessScope(
                            x.Artifact.Status,
                            x.Artifact.IsDeleted,
                            x.StorageState,
                            x.StorageObjectKey,
                            x.FileSizeBytes,
                            x.Sha256Hash,
                            x.ExpiresAtUtc))
                .SingleOrDefaultAsync(
                    cancellationToken)
            ??
            throw Validation(
                "artifact.evidence.version_not_found",
                "Evidence version was not found in the exact assessment and artifact scope.");

        /*
         * The latest exact-target scan is authoritative.
         * A scan belonging to another target organization
         * cannot satisfy the evidence access boundary.
         */
        var scan =
            await _db.ArtifactMalwareScans
                .AsNoTracking()
                .Where(
                    x =>
                        x.OrganizationId ==
                            targetOrganizationId &&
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

        /*
         * Reused logical versions do not fabricate a new
         * malware scan. They inherit verification only
         * through immutable reuse lineage pointing to the
         * exact source scan and exact content identity.
         */
        var reuseLineage =
            scan is null
                ? await _db
                    .Set<
                        ArtifactEvidenceReuseLineage>()
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        x =>
                            x.TargetOrganizationId ==
                                targetOrganizationId &&
                            x.TargetAssessmentId ==
                                assessmentId &&
                            x.TargetArtifactId ==
                                artifactId &&
                            x.TargetArtifactVersionId ==
                                artifactVersionId,
                        cancellationToken)
                : null;

        ArtifactMalwareScan? sourceScan =
            null;

        if (reuseLineage is not null)
        {
            sourceScan =
                await _db.ArtifactMalwareScans
                    .AsNoTracking()
                    .Where(
                        x =>
                            x.OrganizationId ==
                                targetOrganizationId &&
                            x.AssessmentId ==
                                reuseLineage
                                    .SourceAssessmentId &&
                            x.ArtifactId ==
                                reuseLineage
                                    .SourceArtifactId &&
                            x.ArtifactVersionId ==
                                reuseLineage
                                    .SourceArtifactVersionId)
                    .OrderByDescending(
                        x => x.AttemptNumber)
                    .FirstOrDefaultAsync(
                        cancellationToken);
        }

        var directScanClean =
            scan is not null &&
            string.Equals(
                scan.Status,
                ArtifactMalwareScanStates.Clean,
                StringComparison.Ordinal) &&
            scan.CompletedAtUtc.HasValue &&
            string.Equals(
                scan.VerifiedStorageObjectKey,
                evidence.StorageObjectKey,
                StringComparison.Ordinal) &&
            scan.VerifiedBytes ==
                evidence.FileSizeBytes &&
            string.Equals(
                scan.VerifiedSha256,
                evidence.Sha256Hash,
                StringComparison.OrdinalIgnoreCase);

        var reusedScanClean =
            reuseLineage is not null &&
            sourceScan is not null &&
            string.Equals(
                sourceScan.Status,
                ArtifactMalwareScanStates.Clean,
                StringComparison.Ordinal) &&
            sourceScan.CompletedAtUtc.HasValue &&
            string.Equals(
                evidence.StorageObjectKey,
                reuseLineage
                    .SourceStorageObjectKeySnapshot,
                StringComparison.Ordinal) &&
            evidence.FileSizeBytes ==
                reuseLineage
                    .SourceFileSizeBytesSnapshot &&
            string.Equals(
                evidence.Sha256Hash,
                reuseLineage.SourceSha256Snapshot,
                StringComparison.OrdinalIgnoreCase) &&
            string.Equals(
                sourceScan.VerifiedStorageObjectKey,
                reuseLineage
                    .SourceStorageObjectKeySnapshot,
                StringComparison.Ordinal) &&
            sourceScan.VerifiedBytes ==
                reuseLineage
                    .SourceFileSizeBytesSnapshot &&
            string.Equals(
                sourceScan.VerifiedSha256,
                reuseLineage.SourceSha256Snapshot,
                StringComparison.OrdinalIgnoreCase);

        var malwareScanClean =
            directScanClean ||
            reusedScanClean;

        var malwareClearanceRequired =
            scan?.ReleaseGateRequired ??
            sourceScan?.ReleaseGateRequired ??
            true;

        var effectiveStorageState =
            await ArtifactEvidenceStorageStateResolver
                .ResolveAsync(
                    _db,
                    targetOrganizationId,
                    assessmentId,
                    artifactId,
                    artifactVersionId,
                    evidence.StorageState,
                    cancellationToken);

        return new ArtifactEvidenceAccessSnapshot(
            targetOrganizationId,
            assessmentId,
            artifactId,
            artifactVersionId,
            evidence.ArtifactLifecycleState,
            StorageReleased:
                    string.Equals(
                        effectiveStorageState,
                        ArtifactStorageStates.Released,
                        StringComparison.Ordinal),
            MalwareScanClean:
                malwareScanClean,
            MalwareClearanceRequired:
                malwareClearanceRequired,
            IsDeleted:
                evidence.IsDeleted,
            ExpiresAtUtc:
                evidence.ExpiresAtUtc,
            Sha256Hash:
                evidence.Sha256Hash);
    }
    private async Task<ArtifactVersionScope>
        LoadVersionScopeAsync(
            Guid assessmentId,
            Guid artifactId,
            Guid artifactVersionId,
            CancellationToken cancellationToken)
    {
        if (
            assessmentId == Guid.Empty ||
            artifactId == Guid.Empty ||
            artifactVersionId == Guid.Empty
        )
        {
            throw Validation(
                "artifact.evidence.identity_required",
                "Assessment, artifact, and artifact-version identifiers are required.");
        }

        var scope =
            await _db.ArtifactVersions
                .AsNoTracking()
                .Where(
                    x =>
                        x.Id ==
                            artifactVersionId &&
                        x.ArtifactId ==
                            artifactId &&
                        x.Artifact.AssessmentId ==
                            assessmentId)
                .Select(
                    x =>
                        new ArtifactVersionScope(
                            x.CreatedAtUtc))
                .SingleOrDefaultAsync(
                    cancellationToken);

        return
            scope ??
            throw Validation(
                "artifact.evidence.version_not_found",
                "Evidence version was not found in the exact assessment and artifact scope.");
    }

    private void AddAudit(
        Guid targetOrganizationId,
        DefinitionActorContext actor,
        string eventType,
        Guid? assessmentId,
        Guid? artifactId,
        Guid? artifactVersionId,
        object details,
        DateTime occurredAtUtc)
    {
        var attributedUserId =
            actor.UserId ??
            throw Validation(
                "artifact.evidence.actor_invalid",
                "Evidence governance mutations require an attributed user.");

        var attributedActorOrganizationId =
            actor.ActorOrganizationId ??
            throw Validation(
                "artifact.evidence.actor_invalid",
                "Evidence governance mutations require an attributed actor organization.");

        _db.Set<
                ArtifactEvidenceGovernanceAuditEvent>()
            .Add(
                new ArtifactEvidenceGovernanceAuditEvent
                {
                    EventType =
                        eventType,

                    AssessmentId =
                        assessmentId,

                    ArtifactId =
                        artifactId,

                    ArtifactVersionId =
                        artifactVersionId,

                    UserId =
                        attributedUserId,

                    ActorOrganizationId =
                        attributedActorOrganizationId,

                    TargetOrganizationId =
                        targetOrganizationId,

                    AccessPath =
                        actor.AccessPath!,

                    Designation =
                        actor.Designation,

                    AccessGrantId =
                        actor.AccessGrantId,

                    DetailsJson =
                        JsonSerializer.Serialize(
                            details),

                    OccurredAtUtc =
                        occurredAtUtc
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
            throw Concurrency(
                "Evidence governance state changed during the operation.");
        }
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

    private static void ValidateActor(
        DefinitionActorContext actor)
    {
        ArgumentNullException.ThrowIfNull(
            actor);

        if (
            !actor.UserId.HasValue ||
            actor.UserId.Value ==
                Guid.Empty ||
            !actor.ActorOrganizationId
                .HasValue ||
            actor.ActorOrganizationId
                .Value ==
                Guid.Empty ||
            string.IsNullOrWhiteSpace(
                actor.AccessPath)
        )
        {
            throw Validation(
                "artifact.evidence.actor_invalid",
                "Evidence governance mutations require an attributed actor security context.");
        }
    }

    private static
        ArtifactEvidenceGovernanceSettingsResult
        SettingsResult(
            ArtifactEvidenceGovernanceSettings
                settings)
    {
        return new(
            settings.RequireArtifactQaApproval,
            settings.HoldArtimationEvidenceForSecurityClearance,
            settings.DefaultRetentionDays,
            IsPersisted:
                true,
            settings.ConcurrencyToken,
            settings.UpdatedAtUtc);
    }
    private static ArtifactEvidenceRetentionResult
        RetentionResult(
            ArtifactEvidenceRetentionPolicy retention,
            bool hasExplicitPolicy)
    {
        var assessmentId =
            retention.AssessmentId
            ??
            throw Validation(
                "artifact.evidence.retention_assessment_scope_required",
                "Assessment-scoped retention projection requires an Assessment association.");

        return new(
            assessmentId,
            retention.ArtifactId,
            retention.ArtifactVersionId,
            retention.RetainUntilUtc,
            retention.LegalHold,
            retention.LegalHoldReason,
            retention.LegalHoldByUserId,
            retention.LegalHoldAtUtc,
            hasExplicitPolicy,
            retention.ConcurrencyToken,
            retention.UpdatedAtUtc);
    }

    private static
        ArtifactEvidenceGovernanceValidationException
        Validation(
            string code,
            string message)
    {
        return new(
            code,
            message);
    }

    private static
        ArtifactEvidenceGovernanceConcurrencyException
        Concurrency(
            string message)
    {
        return new(
            message);
    }

    private static string? Normalize(
        string? value)
    {
        return
            string.IsNullOrWhiteSpace(value)
                ? null
                : value.Trim();
    }

    private sealed record ArtifactEvidenceAccessScope(
        string ArtifactLifecycleState,
        bool IsDeleted,
        string StorageState,
        string StorageObjectKey,
        long FileSizeBytes,
        string Sha256Hash,
        DateTime? ExpiresAtUtc);

    private sealed record ArtifactVersionScope(
        DateTime CreatedAtUtc);
}
