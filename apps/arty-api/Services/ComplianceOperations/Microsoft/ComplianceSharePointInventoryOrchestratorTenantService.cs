using Arty.Application.ComplianceOperations;
using Microsoft.AspNetCore.Http;
using Arty.Api.Data.Tenant;
using System.Text.Json;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Arty.Api.Services.ComplianceOperations.Microsoft;

public sealed class
    ComplianceSharePointInventoryOrchestratorTenantService
{
    private readonly ComplianceSharePointConnectionTenantService
        _connections;

    public ComplianceSharePointInventoryOrchestratorTenantService(
        ComplianceSharePointConnectionTenantService connections)
    {
        _connections =
            connections ??
            throw new ArgumentNullException(
                nameof(connections));
    }

    public async Task<ComplianceSharePointSyncResult>
        ExecuteAsync(
            TenantDbContext db,
            ComplianceSharePointSyncCommand command,
            IComplianceSharePointInventoryCollector collector,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(collector);

        if (
            command.TargetOrganizationId ==
                Guid.Empty)
        {
            throw Failure(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.sharepoint.sync.target_required",
                "Target Organization is required.");
        }

        if (
            string.IsNullOrWhiteSpace(
                command.SourceKey) ||
            !string.Equals(
                command.SourceKey.Trim(),
                collector.SourceKey,
                StringComparison.Ordinal))
        {
            throw Failure(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.sharepoint.sync.collector_mismatch",
                "Microsoft collector does not match the requested canonical source.");
        }

        if (
            string.IsNullOrWhiteSpace(
                collector.ScopeKey) ||
            collector.ScopeKey.Trim().Length > 100)
        {
            throw Failure(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.sharepoint.sync.scope_invalid",
                "Microsoft collector scope is invalid.");
        }

        if (
            string.IsNullOrWhiteSpace(
                command.IdempotencyKey) ||
            command.IdempotencyKey.Trim().Length > 200)
        {
            throw Failure(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.sharepoint.sync.idempotency_invalid",
                "Microsoft synchronization idempotency key is invalid.");
        }

        var sourceRule =
            await LoadConfiguredSourceRuleAsync(
                db,
                command.TargetOrganizationId,
                command.SourceKey.Trim(),
                cancellationToken);

        if (
            !sourceRule.ConnectionId.HasValue ||
            !sourceRule.ConnectionVersionId.HasValue)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.sharepoint.source.not_configured",
                "The requested Compliance Operations data source does not have an Artimation Connection version configured.");
        }

        var connection =
            await _connections.ResolveAsync(
                db,
                command.TargetOrganizationId,
                sourceRule.ConnectionId.Value,
                sourceRule.ConnectionVersionId.Value,
                cancellationToken);

        _ =
            ComplianceSharePointRuntimeRules
                .NormalizeRequiredPermissions(
                    connection,
                    collector.RequiredPermissions);

        var sourceAuthorityKey =
            connection.SourceAuthorityKey;

        var scopeKey =
            collector.ScopeKey.Trim();

        var idempotencyKey =
            command.IdempotencyKey.Trim();

        var existing =
            await db
                .Set<ComplianceSourceSyncRun>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            command.TargetOrganizationId &&
                        value.SourceKey ==
                            command.SourceKey &&
                        value.SourceAuthorityKey ==
                            sourceAuthorityKey &&
                        value.IdempotencyKey ==
                            idempotencyKey,
                    cancellationToken);

        if (existing is not null)
        {
            if (
                existing.ConnectionId !=
                    connection.ConnectionId ||
                existing.ConnectionVersionId !=
                    connection.ConnectionVersionId)
            {
                throw Failure(
                    StatusCodes.Status409Conflict,
                    "compliance.sharepoint.sync.idempotency_binding_mismatch",
                    "Synchronization idempotency key was already used with another connection version.");
            }

            if (
                string.Equals(
                    existing.Status,
                    ComplianceOperationsSyncRunStatuses
                        .Succeeded,
                    StringComparison.Ordinal))
            {
                return Result(
                    existing.Id,
                    existing.Status,
                    existing.SourceKey,
                    existing.SourceAuthorityKey,
                    existing.ScopeKey,
                    existing.Mode,
                    connection,
                    wasReplay:
                        true,
                    capabilityLimitationCode:
                        existing.CapabilityLimitationCode);
            }

            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.sharepoint.sync.idempotency_in_progress_or_terminal",
                "Synchronization idempotency key already belongs to a non-replayable sync run.");
        }

        var priorCursor =
            await LoadCursorAsync(
                db,
                command,
                connection,
                sourceAuthorityKey,
                scopeKey,
                cancellationToken);

        var ingestion =
            new ComplianceOperationsInventoryIngestionTenantService(
                db);

        ComplianceSourceSyncRunState started;

        try
        {
            started =
                await ingestion.StartSyncRunAsync(
                    new StartComplianceSourceSyncRunCommand(
                        command.TargetOrganizationId,
                        command.SourceKey.Trim(),
                        sourceAuthorityKey,
                        scopeKey,
                        command.Mode,
                        idempotencyKey,
                        connection.ConnectionId,
                        connection.ConnectionVersionId,
                        command.RequestedByUserId,
                        command.ActorOrganizationId,
                        command.AccessPath,
                        command.Designation,
                        command.AccessGrantId),
                    cancellationToken);
        }
        catch (DbUpdateException exception)
            when (
                IsUniqueConstraintViolation(
                    exception))
        {
            db.ChangeTracker.Clear();

            var raced =
                await db
                    .Set<ComplianceSourceSyncRun>()
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        value =>
                            value.TargetOrganizationId ==
                                command.TargetOrganizationId &&
                            value.SourceKey ==
                                command.SourceKey &&
                            value.SourceAuthorityKey ==
                                sourceAuthorityKey &&
                            value.IdempotencyKey ==
                                idempotencyKey,
                        cancellationToken);

            if (
                raced is not null &&
                raced.ConnectionId ==
                    connection.ConnectionId &&
                raced.ConnectionVersionId ==
                    connection.ConnectionVersionId &&
                string.Equals(
                    raced.Status,
                    ComplianceOperationsSyncRunStatuses
                        .Succeeded,
                    StringComparison.Ordinal))
            {
                return Result(
                    raced.Id,
                    raced.Status,
                    raced.SourceKey,
                    raced.SourceAuthorityKey,
                    raced.ScopeKey,
                    raced.Mode,
                    connection,
                    wasReplay:
                        true,
                    capabilityLimitationCode:
                        raced.CapabilityLimitationCode);
            }

            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.sharepoint.sync.concurrent_start",
                "Another Microsoft synchronization acquired the same idempotency key.");
        }

        var execution =
            new ComplianceMicrosoftExecutionContext(
                command.TargetOrganizationId,
                command.RequestedByUserId,
                command.ActorOrganizationId,
                command.AccessPath,
                command.Designation,
                command.AccessGrantId);

        var sink =
            new ObservationSink(
                ingestion,
                command.TargetOrganizationId,
                command.SourceKey.Trim(),
                sourceAuthorityKey,
                connection.ConnectionId,
                connection.ConnectionVersionId,
                started.SyncRunId);

        try
        {
            var collection =
                await collector.CollectAsync(
                    new ComplianceSharePointCollectorContext(
                        connection,
                        execution,
                        command.Mode,
                        priorCursor?.CursorKind,
                        priorCursor?.CursorValue,
                        started.SyncRunId,
                        sink),
                    cancellationToken);

            ValidateCompletionCursor(
                collection);

            if (
                collection.SnapshotAuthoritative &&
                collector is
                    IComplianceSharePointSnapshotReconciliationCollector
                        snapshotCollector &&
                snapshotCollector.ShouldReconcileSnapshot(
                    command.Mode))
            {
                await ReconcileMissingSnapshotBindingsAsync(
                    db,
                    ingestion,
                    command,
                    connection,
                    sourceAuthorityKey,
                    started.SyncRunId,
                    sink.ObservedBindingIds,
                    snapshotCollector.SnapshotObjectKinds,
                    cancellationToken);
            }

            var completed =
                await ingestion.CompleteSyncRunAsync(
                    new CompleteComplianceSourceSyncRunCommand(
                        command.TargetOrganizationId,
                        started.SyncRunId,
                        collection.CursorKind,
                        collection.CursorValue,
                        ReconciliationCompleted:
                            collection.SnapshotAuthoritative,
                        CapabilityLimitationCode:
                            collection.CapabilityLimitationCode),
                    cancellationToken);

            return Result(
                completed.SyncRunId,
                completed.Status,
                completed.SourceKey,
                completed.SourceAuthorityKey,
                completed.ScopeKey,
                completed.Mode,
                connection,
                wasReplay:
                    false,
                capabilityLimitationCode:
                    collection.CapabilityLimitationCode);
        }
        catch (Exception exception)
        {
            var failureCode =
                exception is
                    ComplianceMicrosoftRuntimeException
                    runtime
                    ? runtime.Code
                    : cancellationToken
                        .IsCancellationRequested
                        ? "compliance.sharepoint.sync.cancelled"
                        : "compliance.sharepoint.sync.collector_failed";

            try
            {
                await ingestion.FailSyncRunAsync(
                    new FailComplianceSourceSyncRunCommand(
                        command.TargetOrganizationId,
                        started.SyncRunId,
                        failureCode,
                        $"Microsoft source synchronization failed in collector '{collector.GetType().Name}'."),
                    CancellationToken.None);
            }
            catch
            {
                /*
                 * Never replace the primary connector failure with a
                 * secondary health-state persistence failure.
                 */
            }

            throw;
        }
    }

    private static async Task<ComplianceDataSourceRule>
        LoadConfiguredSourceRuleAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            string sourceKey,
            CancellationToken cancellationToken)
    {
        var persisted =
            await db
                .Set<ComplianceOperationsSettingsSection>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.SectionKey ==
                            ComplianceOperationsSettingsSectionKeys
                                .DataSources,
                    cancellationToken);

        var json =
            persisted?.ConfigurationJson ??
            ComplianceOperationsSettingsDefaults
                .GetConfigurationJson(
                    ComplianceOperationsSettingsSectionKeys
                        .DataSources);

        ComplianceDataSourcesConfiguration? configuration;

        try
        {
            configuration =
                JsonSerializer.Deserialize<
                    ComplianceDataSourcesConfiguration>(
                        json,
                        ComplianceOperationsSettingsDefaults
                            .JsonOptions);
        }
        catch (JsonException)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.sharepoint.source.configuration_invalid",
                "Persisted Compliance Operations data-source configuration is invalid.");
        }

        var source =
            configuration?
                .Sources
                .SingleOrDefault(
                    value =>
                        string.Equals(
                            value.SourceKey,
                            sourceKey,
                            StringComparison.Ordinal));

        return source ??
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.sharepoint.source.configuration_invalid",
                "Requested canonical Compliance Operations data source is missing from target configuration.");
    }

    private static async Task<ComplianceSourceSyncCursor?>
        LoadCursorAsync(
            TenantDbContext db,
            ComplianceSharePointSyncCommand command,
            ComplianceSharePointResolvedConnection connection,
            string sourceAuthorityKey,
            string scopeKey,
            CancellationToken cancellationToken)
    {
        if (
            !string.Equals(
                command.Mode,
                ComplianceOperationsSyncModes.Delta,
                StringComparison.Ordinal))
        {
            return null;
        }

        var cursor =
            await db
                .Set<ComplianceSourceSyncCursor>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            command.TargetOrganizationId &&
                        value.SourceKey ==
                            command.SourceKey &&
                        value.SourceAuthorityKey ==
                            sourceAuthorityKey &&
                        value.ScopeKey ==
                            scopeKey,
                    cancellationToken);

        if (cursor is null)
        {
            return null;
        }

        if (
            cursor.ConnectionId !=
                connection.ConnectionId ||
            cursor.ConnectionVersionId !=
                connection.ConnectionVersionId)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.sharepoint.cursor.connection_changed",
                "Existing Microsoft delta cursor belongs to another Connection Version. Run a Full synchronization before resuming Delta synchronization.");
        }

        return cursor;
    }

    private static void ValidateCompletionCursor(
        ComplianceSharePointCollectorResult result)
    {
        ArgumentNullException.ThrowIfNull(
            result);

        var hasKind =
            !string.IsNullOrWhiteSpace(
                result.CursorKind);

        var hasValue =
            !string.IsNullOrWhiteSpace(
                result.CursorValue);

        if (hasKind != hasValue)
        {
            throw Failure(
                StatusCodes.Status502BadGateway,
                "compliance.sharepoint.cursor.invalid",
                "Microsoft collector returned an incomplete cursor identity.");
        }

        if (
            hasKind &&
            (
                result.CursorKind!.Trim().Length > 100 ||
                result.CursorValue!.Trim().Length > 16000
            ))
        {
            throw Failure(
                StatusCodes.Status502BadGateway,
                "compliance.sharepoint.cursor.invalid",
                "Microsoft collector returned cursor data outside the permitted bounds.");
        }
    }

    private static async Task
        ReconcileMissingSnapshotBindingsAsync(
            TenantDbContext db,
            ComplianceOperationsInventoryIngestionTenantService ingestion,
            ComplianceSharePointSyncCommand command,
            ComplianceSharePointResolvedConnection connection,
            string sourceAuthorityKey,
            Guid syncRunId,
            IReadOnlyCollection<Guid> observedBindingIds,
            IReadOnlyCollection<string> snapshotObjectKinds,
            CancellationToken cancellationToken)
    {
        if (
            snapshotObjectKinds is null ||
            snapshotObjectKinds.Count == 0)
        {
            throw Failure(
                StatusCodes.Status500InternalServerError,
                "compliance.sharepoint.snapshot.object_kinds_required",
                "Snapshot reconciliation requires at least one canonical object kind.");
        }

        var kinds =
            snapshotObjectKinds
                .Where(
                    value =>
                        !string.IsNullOrWhiteSpace(
                            value))
                .Select(
                    value =>
                        value.Trim())
                .Distinct(
                    StringComparer.Ordinal)
                .ToArray();

        if (kinds.Length == 0)
        {
            throw Failure(
                StatusCodes.Status500InternalServerError,
                "compliance.sharepoint.snapshot.object_kinds_required",
                "Snapshot reconciliation requires at least one canonical object kind.");
        }

        ArgumentNullException.ThrowIfNull(
            observedBindingIds);

        var observed =
            observedBindingIds
                .Distinct()
                .ToArray();
        var candidateBindings =
            await db
                .Set<ComplianceSourceBinding>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            command.TargetOrganizationId &&
                        value.SourceKey ==
                            command.SourceKey &&
                        value.SourceAuthorityKey ==
                            sourceAuthorityKey &&
                        kinds.Contains(
                            value.ObjectKind) &&
                        !observed.Contains(
                            value.Id))
                .ToArrayAsync(
                    cancellationToken);

        if (candidateBindings.Length == 0)
        {
            return;
        }

        var candidateIds =
            candidateBindings
                .Select(
                    value =>
                        value.Id)
                .ToArray();

        var historicalObservations =
            await db
                .Set<ComplianceSourceObservation>()
                .AsNoTracking()
                .Where(
                    value =>
                        candidateIds.Contains(
                            value.SourceBindingId))
                .OrderByDescending(
                    value =>
                        value.IngestedAtUtc)
                .ThenByDescending(
                    value =>
                        value.ObservedAtUtc)
                .ThenByDescending(
                    value =>
                        value.Id)
                .ToArrayAsync(
                    cancellationToken);

        var latestByBinding =
            historicalObservations
                .GroupBy(
                    value =>
                        value.SourceBindingId)
                .ToDictionary(
                    group =>
                        group.Key,
                    group =>
                        group.First());

        foreach (
            var binding
            in candidateBindings)
        {
            if (
                latestByBinding.TryGetValue(
                    binding.Id,
                    out var latest) &&
                latest.IsDeleted)
            {
                continue;
            }

            var technicalMetadata =
                JsonSerializer.Serialize(
                    new
                    {
                        reconciliation =
                            "SuccessfulSnapshotMissing",

                        syncRunId
                    });

            _ =
                await ingestion.AcceptObservationAsync(
                    new AcceptComplianceSourceObservationCommand(
                        command.TargetOrganizationId,
                        command.SourceKey.Trim(),
                        sourceAuthorityKey,
                        binding.ObjectKind,
                        binding.SourceObjectId,
                        $"snapshot-missing:{syncRunId:N}:{binding.Id:N}",
                        "{}",
                        technicalMetadata,
                        SourceEventId:
                            null,
                        SourceVersion:
                            null,
                        ConnectionId:
                            connection.ConnectionId,
                        ConnectionVersionId:
                            connection.ConnectionVersionId,
                        SyncRunId:
                            syncRunId,
                        SourceModifiedAtUtc:
                            null,
                        ObservedAtUtc:
                            DateTime.UtcNow,
                        IsDeleted:
                            true),
                    cancellationToken);
        }
    }
    private static bool IsUniqueConstraintViolation(
        DbUpdateException exception)
    {
        Exception? current =
            exception;

        while (current is not null)
        {
            if (
                current is
                    PostgresException postgres &&
                string.Equals(
                    postgres.SqlState,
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

    private static ComplianceSharePointSyncResult Result(
        Guid syncRunId,
        string status,
        string sourceKey,
        string sourceAuthorityKey,
        string scopeKey,
        string mode,
        ComplianceSharePointResolvedConnection connection,
        bool wasReplay,
        string? capabilityLimitationCode = null) =>
        new(
            syncRunId,
            status,
            sourceKey,
            sourceAuthorityKey,
            scopeKey,
            mode,
            connection.ConnectionId,
            connection.ConnectionVersionId,
            wasReplay,
            capabilityLimitationCode);

    private static ComplianceMicrosoftRuntimeException
        Failure(
            int statusCode,
            string code,
            string message) =>
            new(
                statusCode,
                code,
                message);

    private sealed class ObservationSink
        : IComplianceMicrosoftObservationSink
    {
        private readonly
            System.Collections.Concurrent.ConcurrentDictionary<
                Guid,
                byte>
            _observedBindingIds =
                new();
        private readonly
            ComplianceOperationsInventoryIngestionTenantService
            _ingestion;

        private readonly Guid
            _targetOrganizationId;

        private readonly string
            _sourceKey;

        private readonly string
            _sourceAuthorityKey;

        private readonly Guid
            _connectionId;

        private readonly Guid
            _connectionVersionId;

        private readonly Guid
            _syncRunId;

        public IReadOnlyCollection<Guid>
            ObservedBindingIds =>
            _observedBindingIds
                .Keys
                .ToArray();
        public ObservationSink(
            ComplianceOperationsInventoryIngestionTenantService ingestion,
            Guid targetOrganizationId,
            string sourceKey,
            string sourceAuthorityKey,
            Guid connectionId,
            Guid connectionVersionId,
            Guid syncRunId)
        {
            _ingestion =
                ingestion;

            _targetOrganizationId =
                targetOrganizationId;

            _sourceKey =
                sourceKey;

            _sourceAuthorityKey =
                sourceAuthorityKey;

            _connectionId =
                connectionId;

            _connectionVersionId =
                connectionVersionId;

            _syncRunId =
                syncRunId;
        }

        public async Task AcceptAsync(
            ComplianceMicrosoftObservationEnvelope observation,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(
                observation);

            var accepted =
                await _ingestion
                    .AcceptObservationAsync(
                        new AcceptComplianceSourceObservationCommand(
                            _targetOrganizationId,
                            _sourceKey,
                            _sourceAuthorityKey,
                            observation.ObjectKind,
                            observation.SourceObjectId,
                            observation.IdempotencyKey,
                            observation.NormalizedPayloadJson,
                            observation.TechnicalMetadataJson,
                            observation.SourceEventId,
                            observation.SourceVersion,
                            _connectionId,
                            _connectionVersionId,
                            _syncRunId,
                            observation.SourceModifiedAtUtc,
                            observation.ObservedAtUtc,
                            observation.IsDeleted),
                        cancellationToken);

            if (!observation.IsDeleted)
            {
                _observedBindingIds.TryAdd(
                    accepted.SourceBindingId,
                    0);
            }
        }
    }
}
