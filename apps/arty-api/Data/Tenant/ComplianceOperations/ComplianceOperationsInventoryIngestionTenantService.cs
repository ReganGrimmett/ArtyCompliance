using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public sealed partial class
    ComplianceOperationsInventoryIngestionTenantService
{
    private static readonly JsonSerializerOptions PayloadJsonOptions =
        new()
        {
            PropertyNameCaseInsensitive = true
        };

    private static readonly HashSet<string> SupportedObjectKinds =
        new(
            new[]
            {
                ComplianceOperationsSourceObjectKinds.User,
                ComplianceOperationsSourceObjectKinds.Device,
                ComplianceOperationsSourceObjectKinds.Group,
                ComplianceOperationsSourceObjectKinds.GroupMembership,
                ComplianceOperationsSourceObjectKinds.GroupOwner,
                ComplianceOperationsSourceObjectKinds.PrivilegedAssignment,
                ComplianceOperationsSourceObjectKinds.SoftwareProduct,
                ComplianceOperationsSourceObjectKinds.SoftwareVersion,
                ComplianceOperationsSourceObjectKinds.SoftwareInstallation,
                ComplianceOperationsSourceObjectKinds.AzureResource,
                ComplianceOperationsSourceObjectKinds.AzureRoleAssignment,
                ComplianceOperationsSourceObjectKinds.SharePointPermission,
                ComplianceOperationsSourceObjectKinds.SharePointAccess
            },
            StringComparer.Ordinal);

    private static readonly HashSet<string>
        SupportedIdentifierKinds =
            new(
                new[]
                {
                    ComplianceOperationsDeviceIdentifierKinds
                        .EntraDeviceId,
                    ComplianceOperationsDeviceIdentifierKinds
                        .IntuneManagedDeviceId,
                    ComplianceOperationsDeviceIdentifierKinds
                        .DefenderMachineId,
                    ComplianceOperationsDeviceIdentifierKinds
                        .AzureResourceId,
                    ComplianceOperationsDeviceIdentifierKinds
                        .SerialNumber,
                    ComplianceOperationsDeviceIdentifierKinds
                        .HardwareUuid
                },
                StringComparer.Ordinal);

    private static readonly string[] ForbiddenSecretProperties =
    [
        "password",
        "clientsecret",
        "accesstoken",
        "refreshtoken",
        "credentialvalue",
        "secretvalue",
        "authorizationheader"
    ];

    private readonly TenantDbContext _db;

    public ComplianceOperationsInventoryIngestionTenantService(
        TenantDbContext db)
    {
        _db =
            db ??
            throw new ArgumentNullException(
                nameof(db));
    }

    public async Task<ComplianceSourceSyncRunState>
        StartSyncRunAsync(
            StartComplianceSourceSyncRunCommand command,
            CancellationToken cancellationToken = default)
    {
        ValidateTarget(
            command.TargetOrganizationId);

        ValidateSource(
            command.SourceKey,
            command.SourceAuthorityKey);

        ValidateRequired(
            command.ScopeKey,
            nameof(command.ScopeKey),
            100);

        ValidateRequired(
            command.IdempotencyKey,
            nameof(command.IdempotencyKey),
            200);

        if (
            command.Mode is not
                ComplianceOperationsSyncModes.Event and not
                ComplianceOperationsSyncModes.Delta and not
                ComplianceOperationsSyncModes.Full and not
                ComplianceOperationsSyncModes.Manual)
        {
            throw Invalid(
                "compliance.inventory.sync.mode_invalid",
                "Sync mode is invalid.");
        }

        var existing =
            await _db.Set<ComplianceSourceSyncRun>()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            command.TargetOrganizationId &&
                        value.SourceKey ==
                            command.SourceKey &&
                        value.SourceAuthorityKey ==
                            command.SourceAuthorityKey &&
                        value.IdempotencyKey ==
                            command.IdempotencyKey,
                    cancellationToken);

        if (existing is not null)
        {
            return ToState(
                existing);
        }

        var now =
            DateTime.UtcNow;

        var run =
            new ComplianceSourceSyncRun
            {
                TargetOrganizationId =
                    command.TargetOrganizationId,

                SourceKey =
                    command.SourceKey,

                SourceAuthorityKey =
                    command.SourceAuthorityKey,

                ScopeKey =
                    command.ScopeKey,

                Mode =
                    command.Mode,

                Status =
                    ComplianceOperationsSyncRunStatuses.Running,

                IdempotencyKey =
                    command.IdempotencyKey,

                ConnectionId =
                    command.ConnectionId,

                ConnectionVersionId =
                    command.ConnectionVersionId,

                RequestedByUserId =
                    command.RequestedByUserId,

                ActorOrganizationId =
                    command.ActorOrganizationId,

                AccessPath =
                    NormalizeOptional(
                        command.AccessPath),

                Designation =
                    NormalizeOptional(
                        command.Designation),

                AccessGrantId =
                    command.AccessGrantId,

                StartedAtUtc =
                    now
            };

        _db.Set<ComplianceSourceSyncRun>()
            .Add(
                run);

        var health =
            await GetOrCreateHealthAsync(
                command.TargetOrganizationId,
                command.SourceKey,
                command.SourceAuthorityKey,
                command.ConnectionId,
                command.ConnectionVersionId,
                cancellationToken);

        health.Status =
            ComplianceOperationsSourceHealthStatuses.Syncing;

        health.ActiveSyncRunId =
            run.Id;

        health.LastAttemptAtUtc =
            now;

        health.ConnectionId =
            command.ConnectionId ??
            health.ConnectionId;

        health.ConnectionVersionId =
            command.ConnectionVersionId ??
            health.ConnectionVersionId;

        health.UpdatedAtUtc =
            now;

        health.ConcurrencyToken =
            Guid.NewGuid();

        await _db.SaveChangesAsync(
            cancellationToken);

        return ToState(
            run);
    }

    public async Task<ComplianceSourceSyncRunState>
        CompleteSyncRunAsync(
            CompleteComplianceSourceSyncRunCommand command,
            CancellationToken cancellationToken = default)
    {
        ValidateTarget(
            command.TargetOrganizationId);

        var run =
            await RequireRunAsync(
                command.TargetOrganizationId,
                command.SyncRunId,
                cancellationToken);

        if (
            run.Status ==
                ComplianceOperationsSyncRunStatuses.Succeeded)
        {
            // STEP240GCB_DEVICE_COVERAGE_AFTER_COMPLETED_REPLAY
            await EvaluateDeviceCoverageAfterReconciliationAsync(
                run,
                run.CompletedAtUtc ??
                    DateTime.UtcNow,
                cancellationToken);

await EvaluateUnauthorizedSoftwareAfterReconciliationAsync(
                run,
                run.CompletedAtUtc ??
                    DateTime.UtcNow,
                cancellationToken);

await ReevaluateServiceAccountsAfterReconciliationAsync(
                run,
                run.CompletedAtUtc ??
                    DateTime.UtcNow,
                cancellationToken);


            await ComplianceOperationsInventoryMetricSnapshotService
                .CaptureAsync(
                    _db,
                    run,
                    run.CompletedAtUtc ??
                        DateTime.UtcNow,
                    cancellationToken);

            return ToState(
                run);
        }

        if (
            run.Status is
                ComplianceOperationsSyncRunStatuses.Failed or
                ComplianceOperationsSyncRunStatuses.Cancelled)
        {
            throw Invalid(
                "compliance.inventory.sync.terminal",
                "Failed or cancelled sync runs cannot be completed.");
        }

        var now =
            DateTime.UtcNow;

        var capabilityLimitationCode =
            string.IsNullOrWhiteSpace(
                command.CapabilityLimitationCode)
                ? null
                : command.CapabilityLimitationCode.Trim();

        if (
            capabilityLimitationCode is not null &&
            capabilityLimitationCode.Length > 250)
        {
            throw Invalid(
                "compliance.inventory.sync.capability_limitation_invalid",
                "Capability limitation codes cannot exceed 250 characters.");
        }

        run.CapabilityLimitationCode =
            capabilityLimitationCode;

        if (
            !string.IsNullOrWhiteSpace(
                command.CursorValue))
        {
            ValidateRequired(
                command.CursorKind,
                nameof(command.CursorKind),
                50);

            await UpsertCursorAsync(
                run,
                command.CursorKind!,
                command.CursorValue!,
                now,
                cancellationToken);
        }

        run.Status =
            ComplianceOperationsSyncRunStatuses.Succeeded;

        run.CompletedAtUtc =
            now;

        run.FailureCode =
            null;

        run.FailureSummary =
            null;

        run.ConcurrencyToken =
            Guid.NewGuid();

        var health =
            await GetOrCreateHealthAsync(
                run.TargetOrganizationId,
                run.SourceKey,
                run.SourceAuthorityKey,
                run.ConnectionId,
                run.ConnectionVersionId,
                cancellationToken);

        health.Status =
            ComplianceOperationsSourceHealthStatuses.Healthy;

        health.ActiveSyncRunId =
            null;

        health.LastSuccessfulSyncAtUtc =
            now;

        health.LastAttemptAtUtc =
            now;

        health.ConsecutiveFailures =
            0;

        health.LastFailureAtUtc =
            null;

        health.LastFailureCode =
            null;

        health.LastFailureSummary =
            null;

        if (
            command.ReconciliationCompleted &&
            (
                run.Mode is
                    ComplianceOperationsSyncModes.Full or
                    ComplianceOperationsSyncModes.Manual
            ))
        {
            health.LastReconciliationAtUtc =
                now;
        }

        health.UpdatedAtUtc =
            now;

        health.ConcurrencyToken =
            Guid.NewGuid();

        await _db.SaveChangesAsync(
            cancellationToken);

        // STEP240GCB_DEVICE_COVERAGE_AFTER_RECONCILIATION
        await EvaluateDeviceCoverageAfterReconciliationAsync(
            run,
            now,
            cancellationToken);

await EvaluateUnauthorizedSoftwareAfterReconciliationAsync(
            run,
            now,
            cancellationToken);

await ReevaluateServiceAccountsAfterReconciliationAsync(
            run,
            now,
            cancellationToken);


            await ComplianceOperationsInventoryMetricSnapshotService
                .CaptureAsync(
                    _db,
                    run,
                    run.CompletedAtUtc ??
                        DateTime.UtcNow,
                    cancellationToken);

            return ToState(
            run);
    }

    public async Task<ComplianceSourceSyncRunState>
        FailSyncRunAsync(
            FailComplianceSourceSyncRunCommand command,
            CancellationToken cancellationToken = default)
    {
        ValidateTarget(
            command.TargetOrganizationId);

        ValidateRequired(
            command.FailureCode,
            nameof(command.FailureCode),
            250);

        ValidateRequired(
            command.FailureSummary,
            nameof(command.FailureSummary),
            2000);

        var run =
            await RequireRunAsync(
                command.TargetOrganizationId,
                command.SyncRunId,
                cancellationToken);

        if (
            run.Status ==
                ComplianceOperationsSyncRunStatuses.Failed)
        {
            return ToState(
                run);
        }

        if (
            run.Status ==
                ComplianceOperationsSyncRunStatuses.Succeeded)
        {
            throw Invalid(
                "compliance.inventory.sync.terminal",
                "Succeeded sync runs cannot be failed.");
        }

        var now =
            DateTime.UtcNow;

        run.Status =
            ComplianceOperationsSyncRunStatuses.Failed;

        run.CompletedAtUtc =
            now;

        run.FailureCode =
            command.FailureCode.Trim();

        run.FailureSummary =
            command.FailureSummary.Trim();

        run.ConcurrencyToken =
            Guid.NewGuid();

        var health =
            await GetOrCreateHealthAsync(
                run.TargetOrganizationId,
                run.SourceKey,
                run.SourceAuthorityKey,
                run.ConnectionId,
                run.ConnectionVersionId,
                cancellationToken);

        health.Status =
            ComplianceOperationsSourceHealthStatuses.Failed;

        health.ActiveSyncRunId =
            null;

        health.LastAttemptAtUtc =
            now;

        health.LastFailureAtUtc =
            now;

        health.LastFailureCode =
            run.FailureCode;

        health.LastFailureSummary =
            run.FailureSummary;

        health.ConsecutiveFailures++;

        health.UpdatedAtUtc =
            now;

        health.ConcurrencyToken =
            Guid.NewGuid();

        /*
         * Connector failure never clears or tombstones canonical
         * inventory. Only the run and source-health state change.
         */
        await _db.SaveChangesAsync(
            cancellationToken);

        return ToState(
            run);
    }

    public async Task<ComplianceObservationAcceptanceResult>
        AcceptObservationAsync(
            AcceptComplianceSourceObservationCommand command,
            CancellationToken cancellationToken = default)
    {
        /*
         * Two workers can legitimately observe the same external
         * object/event at the same time. Both may pass the initial
         * existence lookup before PostgreSQL arbitrates the unique
         * source-binding or observation key.
         *
         * SaveChanges is atomic. On SQLSTATE 23505 the losing unit
         * of work is rolled back by EF/PostgreSQL. Clear the failed
         * tracking graph and retry once against the winning rows.
         *
         * Do not retry other database failures here.
         */
        for (
            var attempt = 0;
            attempt < 2;
            attempt++)
        {
            try
            {
                return await AcceptObservationCoreAsync(
                    command,
                    cancellationToken);
            }
            catch (
                DbUpdateException exception)
                when (
                    attempt == 0 &&
                    IsUniqueConstraintViolation(
                        exception))
            {
                _db.ChangeTracker.Clear();
            }
            catch (
                ComplianceOperationsInventoryIngestionException)
            {
                _db.ChangeTracker.Clear();
                throw;
            }
        }

        throw Invalid(
            "compliance.inventory.concurrent_unique_retry_exhausted",
            "Concurrent source-observation reconciliation did not converge after the allowed retry.");
    }

    private async Task<ComplianceObservationAcceptanceResult>
        AcceptObservationCoreAsync(
            AcceptComplianceSourceObservationCommand command,
            CancellationToken cancellationToken)
    {
        ValidateObservationCommand(
            command);

        var payloadJson =
            NormalizeAndValidateJson(
                command.NormalizedPayloadJson,
                "compliance.inventory.payload_invalid");

        var technicalJson =
            NormalizeAndValidateJson(
                command.TechnicalMetadataJson,
                "compliance.inventory.technical_metadata_invalid");

        var fingerprint =
            ComputeSha256(
                payloadJson +
                "|deleted=" +
                command.IsDeleted.ToString());

        var observedAtUtc =
            EnsureUtc(
                command.ObservedAtUtc ??
                DateTime.UtcNow);

        DateTime? sourceModifiedAtUtc =
            command.SourceModifiedAtUtc.HasValue
                ? EnsureUtc(
                    command.SourceModifiedAtUtc.Value)
                : null;

        ComplianceSourceSyncRun? run =
            null;

        if (command.SyncRunId.HasValue)
        {
            run =
                await RequireRunAsync(
                    command.TargetOrganizationId,
                    command.SyncRunId.Value,
                    cancellationToken);

            if (
                !string.Equals(
                    run.SourceKey,
                    command.SourceKey,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    run.SourceAuthorityKey,
                    command.SourceAuthorityKey,
                    StringComparison.Ordinal))
            {
                throw Invalid(
                    "compliance.inventory.sync.source_mismatch",
                    "Observation source does not match its sync run.");
            }

            if (
                run.Status is
                    ComplianceOperationsSyncRunStatuses.Succeeded or
                    ComplianceOperationsSyncRunStatuses.Failed or
                    ComplianceOperationsSyncRunStatuses.Cancelled)
            {
                throw Invalid(
                    "compliance.inventory.sync.terminal",
                    "Observations cannot be added to a terminal sync run.");
            }

            run.ObservationsReceived++;
        }

        var duplicate =
            await _db.Set<ComplianceSourceObservation>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            command.TargetOrganizationId &&
                        value.SourceKey ==
                            command.SourceKey &&
                        value.SourceAuthorityKey ==
                            command.SourceAuthorityKey &&
                        value.ObjectKind ==
                            command.ObjectKind &&
                        value.IdempotencyKey ==
                            command.IdempotencyKey,
                    cancellationToken);

        if (duplicate is not null)
        {
            if (run is not null)
            {
                run.DuplicateObservations++;

                run.ConcurrencyToken =
                    Guid.NewGuid();

                await _db.SaveChangesAsync(
                    cancellationToken);
            }

            var duplicateBinding =
                await _db.Set<ComplianceSourceBinding>()
                    .SingleAsync(
                        value =>
                            value.Id ==
                                duplicate.SourceBindingId,
                        cancellationToken);

            /*
             * STEP240OBR33CR3GR2R3_LEGACY_PRIVILEGED_REPROJECTION
             *
             * Before R3.E, authoritative Entra privileged assignments whose
             * role was not enabled in Privilege Catalog were intentionally
             * left Unbound with MatchMethod=PrivilegeCatalogNotEnabled.
             *
             * R3.E changed the authority model: every valid Entra role
             * assignment is inventory truth and Privilege Catalog is only
             * governance/enrichment.
             *
             * Microsoft collector observations use stable idempotency
             * identities. Without this recovery branch, a later source sync
             * reaches the Duplicate fast path and never executes the corrected
             * privileged projection, permanently stranding the legacy row.
             *
             * Re-project only that exact obsolete state. The observation
             * remains a Duplicate and no source-change event is generated.
             */
            ProjectionResult? recoveredPrivilegedProjection =
                null;

            var recoverLegacyPrivilegedBinding =
                !command.IsDeleted &&
                string.Equals(
                    command.ObjectKind,
                    ComplianceOperationsSourceObjectKinds
                        .PrivilegedAssignment,
                    StringComparison.Ordinal) &&
                !duplicateBinding.CanonicalObjectId.HasValue &&
                string.Equals(
                    duplicateBinding.BindingState,
                    ComplianceOperationsSourceBindingStates
                        .Unbound,
                    StringComparison.Ordinal) &&
                string.Equals(
                    duplicateBinding.MatchMethod,
                    "PrivilegeCatalogNotEnabled",
                    StringComparison.Ordinal);

            if (recoverLegacyPrivilegedBinding)
            {
                recoveredPrivilegedProjection =
                    await ProjectPrivilegedAssignmentAsync(
                        command,
                        duplicateBinding,
                        payloadJson,
                        fingerprint,
                        observedAtUtc,
                        cancellationToken);

                duplicateBinding.LatestObservedAtUtc =
                    Max(
                        duplicateBinding.LatestObservedAtUtc,
                        observedAtUtc);

                if (sourceModifiedAtUtc.HasValue)
                {
                    duplicateBinding.LatestSourceModifiedAtUtc =
                        sourceModifiedAtUtc;
                }

                duplicateBinding.LastContentFingerprint =
                    fingerprint;

                duplicateBinding.Version++;

                duplicateBinding.UpdatedAtUtc =
                    DateTime.UtcNow;

                duplicateBinding.ConcurrencyToken =
                    Guid.NewGuid();

                if (run is not null)
                {
                    if (recoveredPrivilegedProjection.Created)
                    {
                        run.CanonicalObjectsCreated++;
                    }
                    else if (recoveredPrivilegedProjection.Changed)
                    {
                        run.CanonicalObjectsUpdated++;
                    }

                    run.AmbiguousMatches +=
                        recoveredPrivilegedProjection
                            .AmbiguousMatchCount;

                    run.ConcurrencyToken =
                        Guid.NewGuid();
                }

                /*
                 * Deliberately do not call QueueNormalizedChangesAsync here.
                 * This is projection repair of an already-recorded source
                 * observation, not a newly detected external change.
                 */
                await _db.SaveChangesAsync(
                    cancellationToken);
            }

            var effectiveCanonicalObjectId =
                recoveredPrivilegedProjection?
                    .CanonicalObjectId ??
                duplicateBinding.CanonicalObjectId;

            // STEP240GCB_DEVICE_COVERAGE_AFTER_DUPLICATE
            await EvaluateDeviceCoverageAfterPersistenceAsync(
                command.TargetOrganizationId,
                command.ObjectKind,
                effectiveCanonicalObjectId,
                DateTime.UtcNow,
                cancellationToken);

await EvaluateUnauthorizedSoftwareAfterPersistenceAsync(
                command.TargetOrganizationId,
                command.ObjectKind,
                effectiveCanonicalObjectId,
                DateTime.UtcNow,
                cancellationToken);

await ReevaluateServiceAccountAfterPersistenceAsync(
                command.TargetOrganizationId,
                command.ObjectKind,
                effectiveCanonicalObjectId,
                DateTime.UtcNow,
                cancellationToken);

            return new(
                duplicate.Id,
                duplicate.SourceBindingId,
                ComplianceOperationsObservationDispositions
                    .Duplicate,
                effectiveCanonicalObjectId,
                false,
                false,
                0);
        }

        var binding =
            await _db.Set<ComplianceSourceBinding>()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            command.TargetOrganizationId &&
                        value.SourceKey ==
                            command.SourceKey &&
                        value.SourceAuthorityKey ==
                            command.SourceAuthorityKey &&
                        value.ObjectKind ==
                            command.ObjectKind &&
                        value.SourceObjectId ==
                            command.SourceObjectId,
                    cancellationToken);

        var newBinding =
            binding is null;

        if (binding is null)
        {
            binding =
                new ComplianceSourceBinding
                {
                    TargetOrganizationId =
                        command.TargetOrganizationId,

                    SourceKey =
                        command.SourceKey,

                    SourceAuthorityKey =
                        command.SourceAuthorityKey,

                    ObjectKind =
                        command.ObjectKind,

                    SourceObjectId =
                        command.SourceObjectId,

                    BindingState =
                        ComplianceOperationsSourceBindingStates
                            .Unbound,

                    LatestObservedAtUtc =
                        observedAtUtc
                };

            _db.Set<ComplianceSourceBinding>()
                .Add(
                    binding);
        }

        var latestSourceModifiedAtUtc =
            binding.LatestSourceModifiedAtUtc;

        var outOfOrder =
            sourceModifiedAtUtc.HasValue &&
            latestSourceModifiedAtUtc.HasValue &&
            sourceModifiedAtUtc.Value <
                latestSourceModifiedAtUtc.Value;

        var observation =
            new ComplianceSourceObservation
            {
                TargetOrganizationId =
                    command.TargetOrganizationId,

                SourceBindingId =
                    binding.Id,

                SourceKey =
                    command.SourceKey,

                SourceAuthorityKey =
                    command.SourceAuthorityKey,

                ObjectKind =
                    command.ObjectKind,

                SourceObjectId =
                    command.SourceObjectId,

                IdempotencyKey =
                    command.IdempotencyKey,

                SourceEventId =
                    NormalizeOptional(
                        command.SourceEventId),

                SourceVersion =
                    NormalizeOptional(
                        command.SourceVersion),

                ConnectionId =
                    command.ConnectionId,

                ConnectionVersionId =
                    command.ConnectionVersionId,

                SyncRunId =
                    command.SyncRunId,

                SourceModifiedAtUtc =
                    sourceModifiedAtUtc,

                ObservedAtUtc =
                    observedAtUtc,

                IngestedAtUtc =
                    DateTime.UtcNow,

                IsDeleted =
                    command.IsDeleted,

                ContentFingerprint =
                    fingerprint,

                NormalizedPayloadJson =
                    payloadJson,

                TechnicalMetadataJson =
                    technicalJson
            };

        _db.Set<ComplianceSourceObservation>()
            .Add(
                observation);

        binding.LatestObservedAtUtc =
            Max(
                binding.LatestObservedAtUtc,
                observedAtUtc);

        if (outOfOrder)
        {
            if (run is not null)
            {
                run.ObservationsAccepted++;
                run.OutOfOrderObservations++;
                run.ConcurrencyToken =
                    Guid.NewGuid();
            }

            await _db.SaveChangesAsync(
                cancellationToken);

            return new(
                observation.Id,
                binding.Id,
                ComplianceOperationsObservationDispositions
                    .OutOfOrder,
                binding.CanonicalObjectId,
                false,
                false,
                0);
        }

        var previousFingerprint =
            binding.LastContentFingerprint;

        ProjectionResult projection;

        if (command.IsDeleted)
        {
            projection =
                await ApplyDeletionAsync(
                    binding,
                    command.ObjectKind,
                    observedAtUtc,
                    cancellationToken);
        }
        else
        {
            projection =
                command.ObjectKind switch
                {
                    ComplianceOperationsSourceObjectKinds.User =>
                        await ProjectUserAsync(
                            command,
                            binding,
                            payloadJson,
                            fingerprint,
                            observedAtUtc,
                            newBinding,
                            cancellationToken),

                    ComplianceOperationsSourceObjectKinds.Group =>
                        await ProjectGroupAsync(
                            command,
                            binding,
                            payloadJson,
                            fingerprint,
                            observedAtUtc,
                            newBinding,
                            cancellationToken),

                    ComplianceOperationsSourceObjectKinds.Device =>
                        await ProjectDeviceAsync(
                            command,
                            binding,
                            payloadJson,
                            fingerprint,
                            observedAtUtc,
                            newBinding,
                            observation.Id,
                            cancellationToken),

                    ComplianceOperationsSourceObjectKinds.GroupMembership =>
                        await ProjectGroupMembershipAsync(
                            command,
                            binding,
                            payloadJson,
                            fingerprint,
                            observedAtUtc,
                            cancellationToken),

                    ComplianceOperationsSourceObjectKinds.GroupOwner =>
                        await ProjectGroupOwnerAsync(
                            command,
                            binding,
                            payloadJson,
                            fingerprint,
                            observedAtUtc,
                            cancellationToken),

                    ComplianceOperationsSourceObjectKinds.PrivilegedAssignment =>
                        await ProjectPrivilegedAssignmentAsync(
                            command,
                            binding,
                            payloadJson,
                            fingerprint,
                            observedAtUtc,
                            cancellationToken),

                    ComplianceOperationsSourceObjectKinds.SoftwareProduct =>
                        await ProjectSoftwareProductAsync(
                            command,
                            binding,
                            payloadJson,
                            fingerprint,
                            observedAtUtc,
                            cancellationToken),

                    ComplianceOperationsSourceObjectKinds.SoftwareVersion =>
                        await ProjectSoftwareVersionAsync(
                            command,
                            binding,
                            payloadJson,
                            fingerprint,
                            observedAtUtc,
                            cancellationToken),

                    ComplianceOperationsSourceObjectKinds.SoftwareInstallation =>
                        await ProjectSoftwareInstallationAsync(
                            command,
                            binding,
                            payloadJson,
                            fingerprint,
                            observedAtUtc,
                            cancellationToken),

                    ComplianceOperationsSourceObjectKinds.SharePointAccess =>
                        await ProjectSharePointAccessAsync(
                            command,
                            binding,
                            payloadJson,
                            fingerprint,
                            observedAtUtc,
                            cancellationToken),

                    _ =>
                        new ProjectionResult(
                            binding.CanonicalObjectId,
                            false,
                            false,
                            0,
                            false)
                };
        }

        if (sourceModifiedAtUtc.HasValue)
        {
            binding.LatestSourceModifiedAtUtc =
                sourceModifiedAtUtc;
        }

        binding.LastContentFingerprint =
            fingerprint;

        binding.Version++;

        binding.UpdatedAtUtc =
            DateTime.UtcNow;

        binding.ConcurrencyToken =
            Guid.NewGuid();

        if (
            run is not null)
        {
            run.ObservationsAccepted++;

            if (projection.Created)
            {
                run.CanonicalObjectsCreated++;
            }
            else if (projection.Changed)
            {
                run.CanonicalObjectsUpdated++;
            }

            run.AmbiguousMatches +=
                projection.AmbiguousMatchCount;

            run.ConcurrencyToken =
                Guid.NewGuid();
        }

        if (
            command.SourceKey ==
                ComplianceOperationsSourceKeys.Entra ||
            command.SourceKey ==
                ComplianceOperationsSourceKeys.Intune ||
            command.SourceKey ==
                ComplianceOperationsSourceKeys.Defender ||
            command.SourceKey ==
                ComplianceOperationsSourceKeys.Azure ||
            command.SourceKey ==
                ComplianceOperationsSourceKeys.SharePoint)
        {
            var health =
                await GetOrCreateHealthAsync(
                    command.TargetOrganizationId,
                    command.SourceKey,
                    command.SourceAuthorityKey,
                    command.ConnectionId,
                    command.ConnectionVersionId,
                    cancellationToken);

            health.LastEventReceivedAtUtc =
                observedAtUtc;

            if (
                health.Status ==
                    ComplianceOperationsSourceHealthStatuses
                        .NotConfigured)
            {
                health.Status =
                    ComplianceOperationsSourceHealthStatuses
                        .Healthy;
            }

            health.UpdatedAtUtc =
                DateTime.UtcNow;

            health.ConcurrencyToken =
                Guid.NewGuid();
        }

        await QueueNormalizedChangesAsync(
            command,
            observation,
            binding,
            projection,
            observedAtUtc,
            cancellationToken);

        await _db.SaveChangesAsync(
            cancellationToken);

        // STEP240GCB_DEVICE_COVERAGE_AFTER_OBSERVATION
        await EvaluateDeviceCoverageAfterPersistenceAsync(
            command.TargetOrganizationId,
            command.ObjectKind,
            projection.CanonicalObjectId,
            observedAtUtc,
            cancellationToken);

await EvaluateUnauthorizedSoftwareAfterPersistenceAsync(
            command.TargetOrganizationId,
            command.ObjectKind,
            projection.CanonicalObjectId,
            observedAtUtc,
            cancellationToken);

await ReevaluateServiceAccountAfterPersistenceAsync(
            command.TargetOrganizationId,
            command.ObjectKind,
            projection.CanonicalObjectId,
            observedAtUtc,
            cancellationToken);

        var disposition =
            command.IsDeleted
                ? ComplianceOperationsObservationDispositions
                    .Deleted
                : projection.PotentialDuplicate
                    ? ComplianceOperationsObservationDispositions
                        .PotentialDuplicate
                    : projection.Changed ||
                        projection.Created
                        ? ComplianceOperationsObservationDispositions
                            .Accepted
                        : string.Equals(
                                previousFingerprint,
                                fingerprint,
                                StringComparison.Ordinal)
                            ? ComplianceOperationsObservationDispositions
                                .NoChange
                            : ComplianceOperationsObservationDispositions
                                .Accepted;

        return new(
            observation.Id,
            binding.Id,
            disposition,
            projection.CanonicalObjectId,
            projection.Created,
            projection.Changed,
            projection.AmbiguousMatchCount);
    }

    private async Task<ProjectionResult>
        ProjectUserAsync(
            AcceptComplianceSourceObservationCommand command,
            ComplianceSourceBinding binding,
            string payloadJson,
            string fingerprint,
            DateTime observedAtUtc,
            bool newBinding,
            CancellationToken cancellationToken)
    {
        var payload =
            DeserializePayload<
                ComplianceUserObservationPayload>(
                    payloadJson);

        ValidateRequired(
            payload.DisplayName,
            nameof(payload.DisplayName),
            300);

        ComplianceUser user;

        var created =
            false;

        if (!binding.CanonicalObjectId.HasValue)
        {
            user =
                new ComplianceUser
                {
                    TargetOrganizationId =
                        command.TargetOrganizationId,

                    DisplayName =
                        payload.DisplayName.Trim(),

                    ClassificationKey =
                        "Unclassified",

                    FirstObservedAtUtc =
                        observedAtUtc,

                    LastObservedAtUtc =
                        observedAtUtc,

                    AggregateFingerprint =
                        fingerprint
                };

            _db.Set<ComplianceUser>()
                .Add(
                    user);

            binding.CanonicalObjectId =
                user.Id;

            binding.BindingState =
                ComplianceOperationsSourceBindingStates
                    .Bound;

            binding.MatchMethod =
                newBinding
                    ? "NewCanonical"
                    : "ExistingBinding";

            created =
                true;
        }
        else
        {
            user =
                await RequireCanonicalAsync<
                    ComplianceUser>(
                        binding.CanonicalObjectId.Value,
                        command.TargetOrganizationId,
                        cancellationToken);
        }

        var displayName =
            payload.DisplayName.Trim();

        var userPrincipalName =
            NormalizeOptional(
                payload.UserPrincipalName);

        var email =
            NormalizeOptional(
                payload.Email);

        var userType =
            NormalizeOrDefault(
                payload.UserType,
                "Unknown");

        var status =
            NormalizeOrDefault(
                payload.Status,
                "Unknown");

        var department =
            NormalizeOptional(
                payload.Department);

        var sourceCreatedAtUtc =
            NormalizeOptionalUtc(
                payload.SourceCreatedAtUtc);

        var observedLastSignInAtUtc =
            NormalizeOptionalUtc(
                payload.LastSignInAtUtc);

        var observedLastNonInteractiveSignInAtUtc =
            NormalizeOptionalUtc(
                payload.LastNonInteractiveSignInAtUtc);

        /*
         * signInActivity is a historical-last-activity signal. A delta
         * payload that omitted the property must never clear a previously
         * collected value, and even an authoritative observation must not
         * move the stored last-activity timestamp backwards.
         */
        var effectiveLastSignInAtUtc =
            payload.SignInActivityObserved
                ? MaxOptionalUtc(
                    user.LastSignInAtUtc,
                    observedLastSignInAtUtc)
                : user.LastSignInAtUtc;

        var effectiveLastNonInteractiveSignInAtUtc =
            payload.SignInActivityObserved
                ? MaxOptionalUtc(
                    user.LastNonInteractiveSignInAtUtc,
                    observedLastNonInteractiveSignInAtUtc)
                : user.LastNonInteractiveSignInAtUtc;

        /*
         * User observations can legitimately alternate between enriched
         * Full/Manual payloads and lean Delta payloads. Compare canonical
         * fields instead of the raw observation fingerprint so the
         * enrichment shape itself cannot create false user revisions.
         */
        var userFieldsChanged =
            created ||
            user.IsDeleted ||
            !string.Equals(
                user.DisplayName,
                displayName,
                StringComparison.Ordinal) ||
            !string.Equals(
                user.UserPrincipalName,
                userPrincipalName,
                StringComparison.Ordinal) ||
            !string.Equals(
                user.Email,
                email,
                StringComparison.Ordinal) ||
            !string.Equals(
                user.UserType,
                userType,
                StringComparison.Ordinal) ||
            !string.Equals(
                user.Status,
                status,
                StringComparison.Ordinal) ||
            !string.Equals(
                user.Department,
                department,
                StringComparison.Ordinal) ||
            user.SourceCreatedAtUtc !=
                sourceCreatedAtUtc ||
            user.LastSignInAtUtc !=
                effectiveLastSignInAtUtc ||
            user.LastNonInteractiveSignInAtUtc !=
                effectiveLastNonInteractiveSignInAtUtc;

        if (userFieldsChanged)
        {
            user.DisplayName =
                displayName;

            user.UserPrincipalName =
                userPrincipalName;

            user.Email =
                email;

            user.UserType =
                userType;

            user.Status =
                status;

            user.Department =
                department;

            user.LastSignInAtUtc =
                effectiveLastSignInAtUtc;

            user.LastNonInteractiveSignInAtUtc =
                effectiveLastNonInteractiveSignInAtUtc;

            user.SourceCreatedAtUtc =
                sourceCreatedAtUtc;

            user.IsDeleted =
                false;
        }

        user.LastObservedAtUtc =
            Max(
                user.LastObservedAtUtc,
                observedAtUtc);

        var licensesChanged =
            await ReconcileUserLicensesAsync(
                command,
                user.Id,
                payload.Licenses,
                observedAtUtc,
                cancellationToken);

        if (payload.ServiceAccountSignalsObserved)
        {
            await ApplyServiceAccountCandidateSignalsAsync(
                command.TargetOrganizationId,
                user.Id,
                payload.ServiceAccountSignals,
                binding.Id,
                cancellationToken);
        }

        var changed =
            userFieldsChanged ||
            licensesChanged;

        if (changed)
        {
            user.AggregateFingerprint =
                fingerprint;

            if (!created)
            {
                user.Version++;
            }

            user.UpdatedAtUtc =
                DateTime.UtcNow;

            user.ConcurrencyToken =
                Guid.NewGuid();
        }

        return new(
            user.Id,
            created,
            changed,
            0,
            false);
    }

    private async Task<bool> ReconcileUserLicensesAsync(
        AcceptComplianceSourceObservationCommand command,
        Guid userId,
        IReadOnlyList<
            ComplianceUserLicenseObservationPayload> payloads,
        DateTime observedAtUtc,
        CancellationToken cancellationToken)
    {
        var normalized =
            payloads
                .Where(
                    value =>
                        !string.IsNullOrWhiteSpace(
                            value.SourceLicenseId))
                .GroupBy(
                    value =>
                        value.SourceLicenseId.Trim(),
                    StringComparer.Ordinal)
                .Select(
                    group =>
                        group.Last())
                .ToArray();

        var current =
            await _db.Set<ComplianceUserLicense>()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            command.TargetOrganizationId &&
                        value.ComplianceUserId ==
                            userId &&
                        value.SourceKey ==
                            command.SourceKey &&
                        value.SourceAuthorityKey ==
                            command.SourceAuthorityKey)
                .ToListAsync(
                    cancellationToken);

        var seen =
            normalized
                .Select(
                    value =>
                        value.SourceLicenseId.Trim())
                .ToHashSet(
                    StringComparer.Ordinal);

        var changed =
            false;

        foreach (var existing in current)
        {
            if (
                existing.IsCurrent &&
                !seen.Contains(
                    existing.SourceLicenseId))
            {
                existing.IsCurrent =
                    false;

                existing.LastObservedAtUtc =
                    observedAtUtc;

                changed =
                    true;
            }
        }

        foreach (var payload in normalized)
        {
            var sourceLicenseId =
                payload.SourceLicenseId.Trim();

            var skuId =
                NormalizeOptional(
                    payload.SkuId);

            var skuPartNumber =
                NormalizeOptional(
                    payload.SkuPartNumber);

            var displayName =
                NormalizeOptional(
                    payload.DisplayName);

            var state =
                NormalizeOrDefault(
                    payload.State,
                    "Assigned");

            var existing =
                current.SingleOrDefault(
                    value =>
                        string.Equals(
                            value.SourceLicenseId,
                            sourceLicenseId,
                            StringComparison.Ordinal));

            var effectiveSkuId =
                skuId ??
                existing?.SkuId;

            var effectiveSkuPartNumber =
                skuPartNumber ??
                existing?.SkuPartNumber;

            var effectiveDisplayName =
                displayName ??
                existing?.DisplayName ??
                effectiveSkuPartNumber;

            if (existing is null)
            {
                existing =
                    new ComplianceUserLicense
                    {
                        TargetOrganizationId =
                            command.TargetOrganizationId,

                        ComplianceUserId =
                            userId,

                        SourceKey =
                            command.SourceKey,

                        SourceAuthorityKey =
                            command.SourceAuthorityKey,

                        SourceLicenseId =
                            sourceLicenseId,

                        FirstObservedAtUtc =
                            observedAtUtc
                    };

                _db.Set<ComplianceUserLicense>()
                    .Add(
                        existing);

                changed =
                    true;
            }
            else if (
                !string.Equals(
                    existing.SkuId,
                    effectiveSkuId,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    existing.SkuPartNumber,
                    effectiveSkuPartNumber,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    existing.DisplayName,
                    effectiveDisplayName,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    existing.State,
                    state,
                    StringComparison.Ordinal) ||
                !existing.IsCurrent)
            {
                changed =
                    true;
            }

            existing.SkuId =
                effectiveSkuId;

            existing.SkuPartNumber =
                effectiveSkuPartNumber;

            existing.DisplayName =
                effectiveDisplayName;

            existing.State =
                state;

            existing.IsCurrent =
                true;

            existing.LastObservedAtUtc =
                observedAtUtc;
        }

        return changed;
    }

    private async Task<ProjectionResult>
        ProjectGroupAsync(
            AcceptComplianceSourceObservationCommand command,
            ComplianceSourceBinding binding,
            string payloadJson,
            string fingerprint,
            DateTime observedAtUtc,
            bool newBinding,
            CancellationToken cancellationToken)
    {
        var payload =
            DeserializePayload<
                ComplianceGroupObservationPayload>(
                    payloadJson);

        ValidateRequired(
            payload.DisplayName,
            nameof(payload.DisplayName),
            300);

        ComplianceGroup group;

        var created =
            false;

        if (!binding.CanonicalObjectId.HasValue)
        {
            group =
                new ComplianceGroup
                {
                    TargetOrganizationId =
                        command.TargetOrganizationId,

                    DisplayName =
                        payload.DisplayName.Trim(),

                    FirstObservedAtUtc =
                        observedAtUtc,

                    LastObservedAtUtc =
                        observedAtUtc,

                    AggregateFingerprint =
                        fingerprint
                };

            _db.Set<ComplianceGroup>()
                .Add(
                    group);

            binding.CanonicalObjectId =
                group.Id;

            binding.BindingState =
                ComplianceOperationsSourceBindingStates
                    .Bound;

            binding.MatchMethod =
                newBinding
                    ? "NewCanonical"
                    : "ExistingBinding";

            created =
                true;
        }
        else
        {
            group =
                await RequireCanonicalAsync<
                    ComplianceGroup>(
                        binding.CanonicalObjectId.Value,
                        command.TargetOrganizationId,
                        cancellationToken);
        }

        var changed =
            created ||
            !string.Equals(
                group.AggregateFingerprint,
                fingerprint,
                StringComparison.Ordinal) ||
            group.IsDeleted;

        if (changed)
        {
            group.DisplayName =
                payload.DisplayName.Trim();

            group.GroupType =
                NormalizeOrDefault(
                    payload.GroupType,
                    "Unknown");

            group.MembershipType =
                NormalizeOrDefault(
                    payload.MembershipType,
                    "Unknown");

            group.Email =
                NormalizeOptional(
                    payload.Email);

            group.IsRoleAssignable =
                payload.IsRoleAssignable;

            group.IsSecurityEnabled =
                payload.IsSecurityEnabled;

            group.IsDeleted =
                false;

            group.AggregateFingerprint =
                fingerprint;

            if (!created)
            {
                group.Version++;
            }

            group.UpdatedAtUtc =
                DateTime.UtcNow;

            group.ConcurrencyToken =
                Guid.NewGuid();
        }

        group.LastObservedAtUtc =
            Max(
                group.LastObservedAtUtc,
                observedAtUtc);

        return new(
            group.Id,
            created,
            changed,
            0,
            false);
    }

    private async Task<ProjectionResult>
        ProjectDeviceAsync(
            AcceptComplianceSourceObservationCommand command,
            ComplianceSourceBinding binding,
            string payloadJson,
            string fingerprint,
            DateTime observedAtUtc,
            bool newBinding,
            Guid observationId,
            CancellationToken cancellationToken)
    {
        var payload =
            DeserializePayload<
                ComplianceDeviceObservationPayload>(
                    payloadJson);

        ValidateRequired(
            payload.DisplayName,
            nameof(payload.DisplayName),
            300);

        var identifiers =
            NormalizeDeviceIdentifiers(
                payload.Identifiers);

        ComplianceDevice device;

        var created =
            false;

        var ambiguousCount =
            0;

        var potentialDuplicate =
            false;

        if (binding.CanonicalObjectId.HasValue)
        {
            device =
                await RequireCanonicalAsync<
                    ComplianceDevice>(
                        binding.CanonicalObjectId.Value,
                        command.TargetOrganizationId,
                        cancellationToken);
        }
        else
        {
            var matchedIds =
                await FindStrongDeviceMatchesAsync(
                    command.TargetOrganizationId,
                    identifiers,
                    cancellationToken);

            if (matchedIds.Count == 1)
            {
                device =
                    await RequireCanonicalAsync<
                        ComplianceDevice>(
                            matchedIds[0],
                            command.TargetOrganizationId,
                            cancellationToken);

                binding.CanonicalObjectId =
                    device.Id;

                binding.BindingState =
                    ComplianceOperationsSourceBindingStates
                        .Bound;

                binding.MatchMethod =
                    "StrongIdentifier";

                binding.MatchConfidence =
                    BestStrength(
                        identifiers);
            }
            else
            {
                device =
                    NewDevice(
                        command.TargetOrganizationId,
                        payload,
                        fingerprint,
                        observedAtUtc);

                _db.Set<ComplianceDevice>()
                    .Add(
                        device);

                binding.CanonicalObjectId =
                    device.Id;

                created =
                    true;

                if (matchedIds.Count == 0)
                {
                    binding.BindingState =
                        ComplianceOperationsSourceBindingStates
                            .Bound;

                    binding.MatchMethod =
                        newBinding
                            ? "NewCanonical"
                            : "ExistingBinding";
                }
                else
                {
                    /*
                     * Conflicting strong identifiers never cause an
                     * automatic merge. The incoming source object gets
                     * its own canonical device and explicit review items.
                     */
                    binding.BindingState =
                        ComplianceOperationsSourceBindingStates
                            .PotentialDuplicate;

                    binding.MatchMethod =
                        "AmbiguousStrongIdentifiers";

                    binding.MatchConfidence =
                        BestStrength(
                            identifiers);

                    potentialDuplicate =
                        true;

                    ambiguousCount =
                        matchedIds.Count;

                    foreach (var matchedId in matchedIds)
                    {
                        await EnsureReconciliationAsync(
                            command.TargetOrganizationId,
                            binding.Id,
                            matchedId,
                            device.Id,
                            observationId,
                            identifiers,
                            binding.MatchConfidence,
                            cancellationToken);
                    }
                }
            }
        }

        var changed =
            created ||
            !string.Equals(
                device.AggregateFingerprint,
                fingerprint,
                StringComparison.Ordinal) ||
            device.IsDeleted;

        if (changed)
        {
            ApplyDevicePayload(
                device,
                payload,
                fingerprint,
                created);
        }

        if (
            string.Equals(
                command.SourceKey,
                ComplianceOperationsSourceKeys.Intune,
                StringComparison.Ordinal))
        {
            var intuneLastCheckInAtUtc =
                NormalizeOptionalUtc(
                    payload.LastCheckInAtUtc);

            if (
                intuneLastCheckInAtUtc.HasValue &&
                (
                    !device.IntuneLastCheckInAtUtc.HasValue ||
                    intuneLastCheckInAtUtc.Value >
                        device.IntuneLastCheckInAtUtc.Value
                ))
            {
                device.IntuneLastCheckInAtUtc =
                    intuneLastCheckInAtUtc.Value;
            }
        }

        device.LastObservedAtUtc =
            Max(
                device.LastObservedAtUtc,
                observedAtUtc);

        await UpsertDeviceIdentifiersAsync(
            command,
            device.Id,
            identifiers,
            observedAtUtc,
            cancellationToken);

        return new(
            device.Id,
            created,
            changed,
            ambiguousCount,
            potentialDuplicate);
    }

    private async Task<ProjectionResult>
        ApplyDeletionAsync(
            ComplianceSourceBinding binding,
            string objectKind,
            DateTime observedAtUtc,
            CancellationToken cancellationToken)
    {
        if (!binding.CanonicalObjectId.HasValue)
        {
            return new(
                null,
                false,
                false,
                0,
                false);
        }

        var hasOtherLiveBinding =
            await HasOtherLiveBindingAsync(
                binding,
                cancellationToken);

        if (hasOtherLiveBinding)
        {
            return new(
                binding.CanonicalObjectId,
                false,
                false,
                0,
                binding.BindingState ==
                    ComplianceOperationsSourceBindingStates
                        .PotentialDuplicate);
        }

        var changed =
            false;

        switch (objectKind)
        {
            case ComplianceOperationsSourceObjectKinds.User:
            {
                var user =
                    await RequireCanonicalAsync<
                        ComplianceUser>(
                            binding.CanonicalObjectId.Value,
                            binding.TargetOrganizationId,
                            cancellationToken);

                if (!user.IsDeleted)
                {
                    user.IsDeleted = true;
                    user.Version++;
                    user.UpdatedAtUtc = DateTime.UtcNow;
                    user.ConcurrencyToken = Guid.NewGuid();
                    changed = true;
                }

                user.LastObservedAtUtc =
                    Max(
                        user.LastObservedAtUtc,
                        observedAtUtc);

                break;
            }

            case ComplianceOperationsSourceObjectKinds.Group:
            {
                var group =
                    await RequireCanonicalAsync<
                        ComplianceGroup>(
                            binding.CanonicalObjectId.Value,
                            binding.TargetOrganizationId,
                            cancellationToken);

                if (!group.IsDeleted)
                {
                    group.IsDeleted = true;
                    group.Version++;
                    group.UpdatedAtUtc = DateTime.UtcNow;
                    group.ConcurrencyToken = Guid.NewGuid();
                    changed = true;
                }

                group.LastObservedAtUtc =
                    Max(
                        group.LastObservedAtUtc,
                        observedAtUtc);

                break;
            }

            case ComplianceOperationsSourceObjectKinds.GroupMembership:
            {
                var membership =
                    await RequireCanonicalAsync<
                        ComplianceGroupMembership>(
                            binding.CanonicalObjectId.Value,
                            binding.TargetOrganizationId,
                            cancellationToken);

                if (membership.IsCurrent)
                {
                    membership.IsCurrent =
                        false;

                    changed =
                        true;
                }

                membership.LastObservedAtUtc =
                    Max(
                        membership.LastObservedAtUtc,
                        observedAtUtc);

                break;
            }

            case ComplianceOperationsSourceObjectKinds.GroupOwner:
            {
                var owner =
                    await RequireCanonicalAsync<
                        ComplianceGroupOwner>(
                            binding.CanonicalObjectId.Value,
                            binding.TargetOrganizationId,
                            cancellationToken);

                if (owner.IsCurrent)
                {
                    owner.IsCurrent =
                        false;

                    changed =
                        true;
                }

                owner.LastObservedAtUtc =
                    Max(
                        owner.LastObservedAtUtc,
                        observedAtUtc);

                break;
            }

            case ComplianceOperationsSourceObjectKinds.PrivilegedAssignment:
            {
                var assignment =
                    await RequireCanonicalAsync<
                        CompliancePrivilegedAssignment>(
                            binding.CanonicalObjectId.Value,
                            binding.TargetOrganizationId,
                            cancellationToken);

                if (assignment.IsCurrent)
                {
                    assignment.IsCurrent =
                        false;

                    assignment.Version++;

                    assignment.ConcurrencyToken =
                        Guid.NewGuid();

                    changed =
                        true;
                }

                assignment.LastObservedAtUtc =
                    Max(
                        assignment.LastObservedAtUtc,
                        observedAtUtc);

                break;
            }
            case ComplianceOperationsSourceObjectKinds.Device:
            {
                var device =
                    await RequireCanonicalAsync<
                        ComplianceDevice>(
                            binding.CanonicalObjectId.Value,
                            binding.TargetOrganizationId,
                            cancellationToken);

                if (!device.IsDeleted)
                {
                    device.IsDeleted = true;
                    device.Version++;
                    device.UpdatedAtUtc = DateTime.UtcNow;
                    device.ConcurrencyToken = Guid.NewGuid();
                    changed = true;
                }

                device.LastObservedAtUtc =
                    Max(
                        device.LastObservedAtUtc,
                        observedAtUtc);

                break;
            }

            default:
            {
                changed =
                    await ApplyRemainingProjectionDeletionAsync(
                        binding,
                        objectKind,
                        observedAtUtc,
                        cancellationToken);

                break;
            }
        }

        return new(
            binding.CanonicalObjectId,
            false,
            changed,
            0,
            binding.BindingState ==
                ComplianceOperationsSourceBindingStates
                    .PotentialDuplicate);
    }

    private async Task<bool>
        HasOtherLiveBindingAsync(
            ComplianceSourceBinding current,
            CancellationToken cancellationToken)
    {
        if (!current.CanonicalObjectId.HasValue)
        {
            return false;
        }

        var bindingIds =
            await _db.Set<ComplianceSourceBinding>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            current.TargetOrganizationId &&
                        value.ObjectKind ==
                            current.ObjectKind &&
                        value.CanonicalObjectId ==
                            current.CanonicalObjectId &&
                        value.Id !=
                            current.Id)
                .Select(
                    value =>
                        value.Id)
                .ToArrayAsync(
                    cancellationToken);

        if (bindingIds.Length == 0)
        {
            return false;
        }

        var observations =
            await _db.Set<ComplianceSourceObservation>()
                .AsNoTracking()
                .Where(
                    value =>
                        bindingIds.Contains(
                            value.SourceBindingId))
                .OrderByDescending(
                    value =>
                        value.IngestedAtUtc)
                .ThenByDescending(
                    value =>
                        value.ObservedAtUtc)
                .ToArrayAsync(
                    cancellationToken);

        foreach (var bindingId in bindingIds)
        {
            var latest =
                observations.FirstOrDefault(
                    value =>
                        value.SourceBindingId ==
                            bindingId);

            if (
                latest is not null &&
                !latest.IsDeleted)
            {
                return true;
            }
        }

        return false;
    }

    private async Task<IReadOnlyList<Guid>>
        FindStrongDeviceMatchesAsync(
            Guid targetOrganizationId,
            IReadOnlyList<NormalizedIdentifier> identifiers,
            CancellationToken cancellationToken)
    {
        if (identifiers.Count == 0)
        {
            return Array.Empty<Guid>();
        }

        var values =
            identifiers
                .Select(
                    value =>
                        value.Value)
                .Distinct(
                    StringComparer.Ordinal)
                .ToArray();

        var candidates =
            await _db.Set<ComplianceDeviceIdentifier>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.IsCurrent &&
                        values.Contains(
                            value.NormalizedValue))
                .ToArrayAsync(
                    cancellationToken);

        var identifierSet =
            identifiers
                .Select(
                    value =>
                        value.Kind +
                        "\u001f" +
                        value.Value)
                .ToHashSet(
                    StringComparer.Ordinal);

        return candidates
            .Where(
                value =>
                    identifierSet.Contains(
                        value.IdentifierKind +
                        "\u001f" +
                        value.NormalizedValue))
            .Select(
                value =>
                    value.ComplianceDeviceId)
            .Distinct()
            .OrderBy(
                value =>
                    value)
            .ToArray();
    }

    private async Task UpsertDeviceIdentifiersAsync(
        AcceptComplianceSourceObservationCommand command,
        Guid deviceId,
        IReadOnlyList<NormalizedIdentifier> identifiers,
        DateTime observedAtUtc,
        CancellationToken cancellationToken)
    {
        foreach (var identifier in identifiers)
        {
            var existing =
                await _db.Set<ComplianceDeviceIdentifier>()
                    .SingleOrDefaultAsync(
                        value =>
                            value.TargetOrganizationId ==
                                command.TargetOrganizationId &&
                            value.ComplianceDeviceId ==
                                deviceId &&
                            value.IdentifierKind ==
                                identifier.Kind &&
                            value.NormalizedValue ==
                                identifier.Value &&
                            value.SourceKey ==
                                command.SourceKey,
                        cancellationToken);

            if (existing is null)
            {
                existing =
                    new ComplianceDeviceIdentifier
                    {
                        TargetOrganizationId =
                            command.TargetOrganizationId,

                        ComplianceDeviceId =
                            deviceId,

                        IdentifierKind =
                            identifier.Kind,

                        NormalizedValue =
                            identifier.Value,

                        SourceKey =
                            command.SourceKey,

                        SourceAuthorityKey =
                            command.SourceAuthorityKey,

                        SourceObjectId =
                            command.SourceObjectId,

                        StrengthRank =
                            identifier.Strength,

                        FirstObservedAtUtc =
                            observedAtUtc
                    };

                _db.Set<ComplianceDeviceIdentifier>()
                    .Add(
                        existing);
            }

            existing.SourceAuthorityKey =
                command.SourceAuthorityKey;

            existing.SourceObjectId =
                command.SourceObjectId;

            existing.StrengthRank =
                identifier.Strength;

            existing.LastObservedAtUtc =
                observedAtUtc;

            existing.IsCurrent =
                true;
        }
    }

    private async Task EnsureReconciliationAsync(
        Guid targetOrganizationId,
        Guid sourceBindingId,
        Guid primaryDeviceId,
        Guid candidateDeviceId,
        Guid observationId,
        IReadOnlyList<NormalizedIdentifier> identifiers,
        int? confidence,
        CancellationToken cancellationToken)
    {
        var reconciliationKey =
            ComputeSha256(
                $"{targetOrganizationId:D}|" +
                $"{sourceBindingId:D}|" +
                $"{primaryDeviceId:D}|" +
                $"{candidateDeviceId:D}");

        var existing =
            await _db.Set<ComplianceDeviceReconciliationItem>()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.ReconciliationKey ==
                            reconciliationKey,
                    cancellationToken);

        if (existing is not null)
        {
            return;
        }

        var evidence =
            JsonSerializer.Serialize(
                identifiers.Select(
                    value =>
                        new
                        {
                            kind =
                                value.Kind,
                            value =
                                value.Value,
                            strength =
                                value.Strength
                        }));

        _db.Set<ComplianceDeviceReconciliationItem>()
            .Add(
                new ComplianceDeviceReconciliationItem
                {
                    TargetOrganizationId =
                        targetOrganizationId,

                    ReconciliationKey =
                        reconciliationKey,

                    PrimaryDeviceId =
                        primaryDeviceId,

                    CandidateDeviceId =
                        candidateDeviceId,

                    TriggerObservationId =
                        observationId,

                    Status =
                        ComplianceOperationsDeviceReconciliationStatuses
                            .Open,

                    Disposition =
                        null,

                    MatchConfidence =
                        confidence,

                    EvidenceJson =
                        evidence
                });
    }

    private static ComplianceDevice NewDevice(
        Guid targetOrganizationId,
        ComplianceDeviceObservationPayload payload,
        string fingerprint,
        DateTime observedAtUtc)
    {
        var device =
            new ComplianceDevice
            {
                TargetOrganizationId =
                    targetOrganizationId,

                DisplayName =
                    payload.DisplayName.Trim(),

                ClassificationKey =
                    "Unclassified",

                FirstObservedAtUtc =
                    observedAtUtc,

                LastObservedAtUtc =
                    observedAtUtc,

                AggregateFingerprint =
                    fingerprint
            };

        ApplyDevicePayload(
            device,
            payload,
            fingerprint,
            true);

        return device;
    }

    private static void ApplyDevicePayload(
        ComplianceDevice device,
        ComplianceDeviceObservationPayload payload,
        string fingerprint,
        bool created)
    {
        device.DisplayName =
            payload.DisplayName.Trim();

        device.HostName =
            PreferObserved(
                payload.HostName,
                device.HostName);

        device.OperatingSystem =
            PreferObserved(
                payload.OperatingSystem,
                device.OperatingSystem);

        device.OperatingSystemVersion =
            PreferObserved(
                payload.OperatingSystemVersion,
                device.OperatingSystemVersion);

        device.Manufacturer =
            PreferObserved(
                payload.Manufacturer,
                device.Manufacturer);

        device.Model =
            PreferObserved(
                payload.Model,
                device.Model);

        device.SerialNumber =
            PreferObserved(
                payload.SerialNumber,
                device.SerialNumber);

        device.HardwareUuid =
            PreferObserved(
                payload.HardwareUuid,
                device.HardwareUuid);

        device.FirmwareVersion =
            PreferObserved(
                payload.FirmwareVersion,
                device.FirmwareVersion);

        device.ComplianceState =
            PreferObserved(
                payload.ComplianceState,
                device.ComplianceState);

        device.EncryptionState =
            PreferObserved(
                payload.EncryptionState,
                device.EncryptionState);

        device.IsDeleted =
            false;

        device.AggregateFingerprint =
            fingerprint;

        if (!created)
        {
            device.Version++;
        }

        device.UpdatedAtUtc =
            DateTime.UtcNow;

        device.ConcurrencyToken =
            Guid.NewGuid();
    }

    private async Task UpsertCursorAsync(
        ComplianceSourceSyncRun run,
        string cursorKind,
        string cursorValue,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var normalizedKind =
            cursorKind.Trim();

        var normalizedValue =
            cursorValue.Trim();

        var cursor =
            await _db.Set<ComplianceSourceSyncCursor>()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            run.TargetOrganizationId &&
                        value.SourceKey ==
                            run.SourceKey &&
                        value.SourceAuthorityKey ==
                            run.SourceAuthorityKey &&
                        value.ScopeKey ==
                            run.ScopeKey,
                    cancellationToken);

        if (cursor is null)
        {
            cursor =
                new ComplianceSourceSyncCursor
                {
                    TargetOrganizationId =
                        run.TargetOrganizationId,

                    SourceKey =
                        run.SourceKey,

                    SourceAuthorityKey =
                        run.SourceAuthorityKey,

                    ScopeKey =
                        run.ScopeKey
                };

            _db.Set<ComplianceSourceSyncCursor>()
                .Add(
                    cursor);
        }

        cursor.ConnectionId =
            run.ConnectionId;

        cursor.ConnectionVersionId =
            run.ConnectionVersionId;

        cursor.CursorKind =
            normalizedKind;

        cursor.CursorValue =
            normalizedValue;

        cursor.CursorFingerprint =
            ComputeSha256(
                normalizedValue);

        cursor.UpdatedAtUtc =
            now;

        cursor.ConcurrencyToken =
            Guid.NewGuid();
    }

    private async Task<ComplianceSourceHealth>
        GetOrCreateHealthAsync(
            Guid targetOrganizationId,
            string sourceKey,
            string sourceAuthorityKey,
            Guid? connectionId,
            Guid? connectionVersionId,
            CancellationToken cancellationToken)
    {
        var health =
            await _db.Set<ComplianceSourceHealth>()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.SourceKey ==
                            sourceKey &&
                        value.SourceAuthorityKey ==
                            sourceAuthorityKey,
                    cancellationToken);

        if (health is not null)
        {
            return health;
        }

        health =
            new ComplianceSourceHealth
            {
                TargetOrganizationId =
                    targetOrganizationId,

                SourceKey =
                    sourceKey,

                SourceAuthorityKey =
                    sourceAuthorityKey,

                Status =
                    ComplianceOperationsSourceHealthStatuses
                        .NotConfigured,

                ConnectionId =
                    connectionId,

                ConnectionVersionId =
                    connectionVersionId
            };

        _db.Set<ComplianceSourceHealth>()
            .Add(
                health);

        return health;
    }

    private async Task<ComplianceSourceSyncRun>
        RequireRunAsync(
            Guid targetOrganizationId,
            Guid syncRunId,
            CancellationToken cancellationToken)
    {
        if (syncRunId == Guid.Empty)
        {
            throw Invalid(
                "compliance.inventory.sync.identity_invalid",
                "Sync run identifier is required.");
        }

        var run =
            await _db.Set<ComplianceSourceSyncRun>()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            syncRunId &&
                        value.TargetOrganizationId ==
                            targetOrganizationId,
                    cancellationToken);

        return run ??
            throw Invalid(
                "compliance.inventory.sync.not_found",
                "Sync run was not found in the target organization.");
    }

    private async Task<T>
        RequireCanonicalAsync<T>(
            Guid id,
            Guid targetOrganizationId,
            CancellationToken cancellationToken)
        where T : class
    {
        var entity =
            await _db.Set<T>()
                .FindAsync(
                    new object?[]
                    {
                        id
                    },
                    cancellationToken);

        if (entity is null)
        {
            throw Invalid(
                "compliance.inventory.canonical_not_found",
                "Canonical inventory object was not found.");
        }

        var targetProperty =
            typeof(T).GetProperty(
                "TargetOrganizationId");

        if (
            targetProperty is null ||
            targetProperty.GetValue(entity) is not Guid actualTarget ||
            actualTarget != targetOrganizationId)
        {
            throw Invalid(
                "compliance.inventory.target_mismatch",
                "Canonical inventory object does not belong to the target organization.");
        }

        return entity;
    }

    private static IReadOnlyList<NormalizedIdentifier>
        NormalizeDeviceIdentifiers(
            IReadOnlyList<
                ComplianceDeviceIdentifierObservationPayload>? values)
    {
        if (values is null ||
            values.Count == 0)
        {
            return Array.Empty<NormalizedIdentifier>();
        }

        var normalized =
            new Dictionary<string, NormalizedIdentifier>(
                StringComparer.Ordinal);

        foreach (var item in values)
        {
            if (
                string.IsNullOrWhiteSpace(
                    item.Kind) ||
                string.IsNullOrWhiteSpace(
                    item.Value))
            {
                continue;
            }

            var kind =
                item.Kind.Trim();

            if (!SupportedIdentifierKinds.Contains(kind))
            {
                throw Invalid(
                    "compliance.inventory.device.identifier_kind_invalid",
                    $"Unsupported device identifier kind '{kind}'.");
            }

            var value =
                NormalizeIdentifierValue(
                    kind,
                    item.Value);

            var identifier =
                new NormalizedIdentifier(
                    kind,
                    value,
                    IdentifierStrength(
                        kind));

            normalized[
                kind +
                "\u001f" +
                value] =
                    identifier;
        }

        return normalized.Values
            .OrderByDescending(
                value =>
                    value.Strength)
            .ThenBy(
                value =>
                    value.Kind,
                StringComparer.Ordinal)
            .ThenBy(
                value =>
                    value.Value,
                StringComparer.Ordinal)
            .ToArray();
    }

    private static string NormalizeIdentifierValue(
        string kind,
        string value)
    {
        var trimmed =
            value.Trim();

        if (
            kind is
                ComplianceOperationsDeviceIdentifierKinds
                    .EntraDeviceId or
                ComplianceOperationsDeviceIdentifierKinds
                    .IntuneManagedDeviceId or
                ComplianceOperationsDeviceIdentifierKinds
                    .DefenderMachineId)
        {
            return Guid.TryParse(
                    trimmed,
                    out var parsed)
                ? parsed.ToString("D")
                : trimmed.ToLowerInvariant();
        }

        if (
            kind ==
                ComplianceOperationsDeviceIdentifierKinds
                    .HardwareUuid &&
            Guid.TryParse(
                trimmed,
                out var hardwareUuid))
        {
            return hardwareUuid.ToString("D");
        }

        if (
            kind ==
                ComplianceOperationsDeviceIdentifierKinds
                    .AzureResourceId)
        {
            return trimmed.ToLowerInvariant();
        }

        return trimmed.ToUpperInvariant();
    }

    private static int IdentifierStrength(
        string kind)
    {
        return kind switch
        {
            ComplianceOperationsDeviceIdentifierKinds
                .EntraDeviceId => 100,

            ComplianceOperationsDeviceIdentifierKinds
                .IntuneManagedDeviceId => 100,

            ComplianceOperationsDeviceIdentifierKinds
                .DefenderMachineId => 100,

            ComplianceOperationsDeviceIdentifierKinds
                .AzureResourceId => 100,

            ComplianceOperationsDeviceIdentifierKinds
                .HardwareUuid => 95,

            ComplianceOperationsDeviceIdentifierKinds
                .SerialNumber => 85,

            _ => 0
        };
    }

    private static int? BestStrength(
        IReadOnlyList<NormalizedIdentifier> identifiers)
    {
        return identifiers.Count == 0
            ? null
            : identifiers.Max(
                value =>
                    value.Strength);
    }

    private static T DeserializePayload<T>(
        string normalizedJson)
    {
        try
        {
            return JsonSerializer.Deserialize<T>(
                       normalizedJson,
                       PayloadJsonOptions) ??
                   throw Invalid(
                       "compliance.inventory.payload_invalid",
                       "Source payload is empty.");
        }
        catch (
            JsonException exception)
        {
            throw Invalid(
                "compliance.inventory.payload_invalid",
                exception.Message);
        }
    }

    private static string NormalizeAndValidateJson(
        string? json,
        string failureCode)
    {
        var candidate =
            string.IsNullOrWhiteSpace(
                json)
                ? "{}"
                : json;

        try
        {
            using var document =
                JsonDocument.Parse(
                    candidate);

            if (
                ContainsForbiddenSecretProperty(
                    document.RootElement))
            {
                throw Invalid(
                    "compliance.inventory.secret_material_rejected",
                    "Source payload contains secret-bearing property names.");
            }

            using var stream =
                new MemoryStream();

            using (
                var writer =
                    new Utf8JsonWriter(
                        stream,
                        new JsonWriterOptions
                        {
                            Indented = false
                        }))
            {
                WriteCanonicalJson(
                    writer,
                    document.RootElement);

                writer.Flush();
            }

            return Encoding.UTF8.GetString(
                stream.ToArray());
        }
        catch (
            ComplianceOperationsInventoryIngestionException)
        {
            throw;
        }
        catch (
            JsonException exception)
        {
            throw Invalid(
                failureCode,
                exception.Message);
        }
    }

    private static void WriteCanonicalJson(
        Utf8JsonWriter writer,
        JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                writer.WriteStartObject();

                foreach (
                    var property
                    in element
                        .EnumerateObject()
                        .OrderBy(
                            value =>
                                value.Name,
                            StringComparer.Ordinal))
                {
                    writer.WritePropertyName(
                        property.Name);

                    WriteCanonicalJson(
                        writer,
                        property.Value);
                }

                writer.WriteEndObject();
                break;

            case JsonValueKind.Array:
                writer.WriteStartArray();

                foreach (
                    var item
                    in element.EnumerateArray())
                {
                    WriteCanonicalJson(
                        writer,
                        item);
                }

                writer.WriteEndArray();
                break;

            default:
                element.WriteTo(
                    writer);
                break;
        }
    }

    private static bool ContainsForbiddenSecretProperty(
        JsonElement element)
    {
        if (
            element.ValueKind ==
                JsonValueKind.Object)
        {
            foreach (
                var property
                in element.EnumerateObject())
            {
                var normalizedName =
                    property.Name
                        .Replace(
                            "_",
                            string.Empty,
                            StringComparison.Ordinal)
                        .Replace(
                            "-",
                            string.Empty,
                            StringComparison.Ordinal)
                        .ToLowerInvariant();

                if (
                    ForbiddenSecretProperties.Any(
                        forbidden =>
                            normalizedName.Contains(
                                forbidden,
                                StringComparison.Ordinal)))
                {
                    return true;
                }

                if (
                    ContainsForbiddenSecretProperty(
                        property.Value))
                {
                    return true;
                }
            }
        }
        else if (
            element.ValueKind ==
                JsonValueKind.Array)
        {
            foreach (
                var item
                in element.EnumerateArray())
            {
                if (
                    ContainsForbiddenSecretProperty(
                        item))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool IsUniqueConstraintViolation(
        DbUpdateException exception)
    {
        Exception? current =
            exception;

        while (current is not null)
        {
            if (
                current is PostgresException postgresException &&
                string.Equals(
                    postgresException.SqlState,
                    PostgresErrorCodes.UniqueViolation,
                    StringComparison.Ordinal))
            {
                return true;
            }

            current =
                current.InnerException;
        }

        return false;
    }
    private static void ValidateObservationCommand(
        AcceptComplianceSourceObservationCommand command)
    {
        ValidateTarget(
            command.TargetOrganizationId);

        ValidateSource(
            command.SourceKey,
            command.SourceAuthorityKey);

        if (
            !SupportedObjectKinds.Contains(
                command.ObjectKind))
        {
            throw Invalid(
                "compliance.inventory.object_kind_invalid",
                "Source object kind is invalid.");
        }

        ValidateRequired(
            command.SourceObjectId,
            nameof(command.SourceObjectId),
            1000);

        ValidateRequired(
            command.IdempotencyKey,
            nameof(command.IdempotencyKey),
            200);

        if (
            command.SourceEventId?.Length >
                500)
        {
            throw Invalid(
                "compliance.inventory.source_event_invalid",
                "Source event identifier is too long.");
        }

        if (
            command.SourceVersion?.Length >
                500)
        {
            throw Invalid(
                "compliance.inventory.source_version_invalid",
                "Source version is too long.");
        }
    }

    private static void ValidateTarget(
        Guid targetOrganizationId)
    {
        if (
            targetOrganizationId ==
                Guid.Empty)
        {
            throw Invalid(
                "compliance.inventory.target_required",
                "Target organization is required.");
        }
    }

    private static void ValidateSource(
        string sourceKey,
        string sourceAuthorityKey)
    {
        if (
            !ComplianceOperationsSourceKeys.IsDefined(
                sourceKey))
        {
            throw Invalid(
                "compliance.inventory.source_invalid",
                "Source key is invalid.");
        }

        ValidateRequired(
            sourceAuthorityKey,
            nameof(sourceAuthorityKey),
            256);
    }

    private static void ValidateRequired(
        string? value,
        string field,
        int maxLength)
    {
        if (
            string.IsNullOrWhiteSpace(
                value))
        {
            throw Invalid(
                "compliance.inventory.validation_required",
                $"{field} is required.");
        }

        if (
            value.Trim().Length >
                maxLength)
        {
            throw Invalid(
                "compliance.inventory.validation_length",
                $"{field} exceeds the maximum length.");
        }
    }

    private static string? NormalizeOptional(
        string? value)
    {
        return string.IsNullOrWhiteSpace(
                value)
            ? null
            : value.Trim();
    }

    private static string NormalizeOrDefault(
        string? value,
        string fallback)
    {
        return string.IsNullOrWhiteSpace(
                value)
            ? fallback
            : value.Trim();
    }

    private static string? PreferObserved(
        string? observed,
        string? current)
    {
        return string.IsNullOrWhiteSpace(
                observed)
            ? current
            : observed.Trim();
    }

    private static DateTime? NormalizeOptionalUtc(
        DateTime? value)
    {
        return value.HasValue
            ? EnsureUtc(
                value.Value)
            : null;
    }

    private static DateTime? MaxOptionalUtc(
        DateTime? left,
        DateTime? right)
    {
        if (!left.HasValue)
        {
            return right;
        }

        if (!right.HasValue)
        {
            return left;
        }

        return left.Value >= right.Value
            ? left
            : right;
    }

    private static DateTime EnsureUtc(
        DateTime value)
    {
        return value.Kind switch
        {
            DateTimeKind.Utc =>
                value,

            DateTimeKind.Local =>
                value.ToUniversalTime(),

            _ =>
                DateTime.SpecifyKind(
                    value,
                    DateTimeKind.Utc)
        };
    }

    private static DateTime Max(
        DateTime left,
        DateTime right)
    {
        return left >= right
            ? left
            : right;
    }

    private static string ComputeSha256(
        string value)
    {
        var bytes =
            SHA256.HashData(
                Encoding.UTF8.GetBytes(
                    value));

        return Convert.ToHexString(
                bytes)
            .ToLowerInvariant();
    }

    private static ComplianceSourceSyncRunState ToState(
        ComplianceSourceSyncRun run)
    {
        return new(
            run.Id,
            run.Status,
            run.SourceKey,
            run.SourceAuthorityKey,
            run.ScopeKey,
            run.Mode);
    }

    private static
        ComplianceOperationsInventoryIngestionException
        Invalid(
            string code,
            string message)
    {
        return new(
            code,
            message);
    }

    private sealed record ProjectionResult(
        Guid? CanonicalObjectId,
        bool Created,
        bool Changed,
        int AmbiguousMatchCount,
        bool PotentialDuplicate);

    private sealed record NormalizedIdentifier(
        string Kind,
        string Value,
        int Strength);
}
