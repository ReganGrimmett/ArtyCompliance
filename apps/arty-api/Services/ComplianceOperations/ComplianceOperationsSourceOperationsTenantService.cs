using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Services.ComplianceOperations.Microsoft;
using Arty.Application.ComplianceOperations;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.ComplianceOperations;

public sealed record ComplianceOperationsSourceHealthResult(
    string SourceKey,
    bool IsVisible,
    bool IsConfigured,
    string Status,
    DateTime? LastSuccessfulSyncAtUtc,
    DateTime? LastEventReceivedAtUtc,
    DateTime? LastAttemptAtUtc,
    DateTime? LastFailureAtUtc,
    DateTime? LastReconciliationAtUtc,
    int EffectiveStaleAfterHours,
    int ReconciliationEveryHours,
    DateTime? NextReconciliationAtUtc,
    int ConsecutiveFailures,
    bool IsReconciliationDue,
    IReadOnlyList<string>? CapabilityLimitationCodes = null);

public static class ComplianceOperationsSourceHealthRules
{
    public const int DefaultReconciliationEveryHours =
        24;

    public const int MinimumReconciliationEveryHours =
        1;

    public const int MaximumReconciliationEveryHours =
        720;

    public static int EffectiveStaleAfterHours(
        ComplianceDataSourceRule rule)
    {
        ArgumentNullException.ThrowIfNull(
            rule);

        ValidateCadence(
            rule.ReconciliationEveryHours);

        if (rule.StaleAfterHours.HasValue)
        {
            if (
                rule.StaleAfterHours.Value < 1 ||
                rule.StaleAfterHours.Value > 8760)
            {
                throw new ComplianceMicrosoftRuntimeException(
                    StatusCodes.Status500InternalServerError,
                    "compliance.source_health.stale_threshold_invalid",
                    "Persisted data-source stale threshold is invalid.");
            }

            return rule.StaleAfterHours.Value;
        }

        return Math.Max(
            24,
            checked(
                rule.ReconciliationEveryHours *
                2));
    }

    public static ComplianceOperationsSourceHealthResult
        Evaluate(
            ComplianceDataSourceRule rule,
            ComplianceSourceHealth? health,
            DateTime? latestReconciliationAttemptAtUtc,
            bool activeSyncRunning,
            DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(
            rule);

        ValidateCadence(
            rule.ReconciliationEveryHours);

        var configured =
            rule.ConnectionId.HasValue &&
            rule.ConnectionVersionId.HasValue &&
            rule.ConnectionId.Value != Guid.Empty &&
            rule.ConnectionVersionId.Value != Guid.Empty;

        var staleAfterHours =
            EffectiveStaleAfterHours(
                rule);

        if (!configured)
        {
            return new(
                rule.SourceKey,
                rule.IsVisible,
                false,
                ComplianceOperationsSourceHealthStatuses
                    .NotConfigured,
                health?.LastSuccessfulSyncAtUtc,
                health?.LastEventReceivedAtUtc,
                health?.LastAttemptAtUtc,
                health?.LastFailureAtUtc,
                health?.LastReconciliationAtUtc,
                staleAfterHours,
                rule.ReconciliationEveryHours,
                null,
                health?.ConsecutiveFailures ?? 0,
                false);
        }

        var freshestActivity =
            Max(
                health?.LastSuccessfulSyncAtUtc,
                health?.LastEventReceivedAtUtc);

        var failureIsCurrent =
            health is not null &&
            string.Equals(
                health.Status,
                ComplianceOperationsSourceHealthStatuses
                    .Failed,
                StringComparison.Ordinal) &&
            (
                !health.LastFailureAtUtc.HasValue ||
                !freshestActivity.HasValue ||
                health.LastFailureAtUtc.Value >=
                    freshestActivity.Value
            );

        string status;

        if (activeSyncRunning)
        {
            status =
                ComplianceOperationsSourceHealthStatuses
                    .Syncing;
        }
        else if (failureIsCurrent)
        {
            status =
                ComplianceOperationsSourceHealthStatuses
                    .Failed;
        }
        else if (
            !freshestActivity.HasValue ||
            freshestActivity.Value
                .AddHours(
                    staleAfterHours) <=
                nowUtc)
        {
            status =
                ComplianceOperationsSourceHealthStatuses
                    .Stale;
        }
        else
        {
            status =
                ComplianceOperationsSourceHealthStatuses
                    .Healthy;
        }

        var reconciliationBaseline =
            Max(
                health?.LastReconciliationAtUtc,
                latestReconciliationAttemptAtUtc);

        var nextReconciliation =
            reconciliationBaseline.HasValue
                ? reconciliationBaseline.Value
                    .AddHours(
                        rule.ReconciliationEveryHours)
                : nowUtc;

        return new(
            rule.SourceKey,
            rule.IsVisible,
            true,
            status,
            health?.LastSuccessfulSyncAtUtc,
            health?.LastEventReceivedAtUtc,
            health?.LastAttemptAtUtc,
            health?.LastFailureAtUtc,
            health?.LastReconciliationAtUtc,
            staleAfterHours,
            rule.ReconciliationEveryHours,
            nextReconciliation,
            health?.ConsecutiveFailures ?? 0,
            !activeSyncRunning &&
            nextReconciliation <= nowUtc);
    }

    private static void ValidateCadence(
        int value)
    {
        if (
            value <
                MinimumReconciliationEveryHours ||
            value >
                MaximumReconciliationEveryHours)
        {
            throw new ComplianceMicrosoftRuntimeException(
                StatusCodes.Status500InternalServerError,
                "compliance.source_health.reconciliation_cadence_invalid",
                "Persisted data-source reconciliation cadence is invalid.");
        }
    }

    private static DateTime? Max(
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
}

public sealed class
    ComplianceOperationsSourceHealthTenantService
{
    public async Task<
        IReadOnlyList<ComplianceOperationsSourceHealthResult>>
        EvaluateAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            DateTime nowUtc,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        if (targetOrganizationId == Guid.Empty)
        {
            throw new ComplianceMicrosoftRuntimeException(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.source_health.target_required",
                "Target Organization is required.");
        }

        var configuration =
            await LoadDataSourcesAsync(
                db,
                targetOrganizationId,
                cancellationToken);

        var healthRows =
            await db
                .Set<ComplianceSourceHealth>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId)
                .ToArrayAsync(
                    cancellationToken);

        var results =
            new List<
                ComplianceOperationsSourceHealthResult>(
                    configuration.Sources.Count);

        foreach (var rule in configuration.Sources)
        {
            var configured =
                rule.ConnectionId.HasValue &&
                rule.ConnectionVersionId.HasValue;

            ComplianceSourceHealth? health;

            if (configured)
            {
                health =
                    healthRows
                        .Where(
                            value =>
                                string.Equals(
                                    value.SourceKey,
                                    rule.SourceKey,
                                    StringComparison.Ordinal) &&
                                value.ConnectionId ==
                                    rule.ConnectionId &&
                                value.ConnectionVersionId ==
                                    rule.ConnectionVersionId)
                        .OrderByDescending(
                            value =>
                                value.UpdatedAtUtc)
                        .FirstOrDefault();
            }
            else
            {
                health =
                    healthRows
                        .Where(
                            value =>
                                string.Equals(
                                    value.SourceKey,
                                    rule.SourceKey,
                                    StringComparison.Ordinal))
                        .OrderByDescending(
                            value =>
                                value.UpdatedAtUtc)
                        .FirstOrDefault();
            }

            var activeSyncRunning =
                health?.ActiveSyncRunId is Guid activeSyncRunId &&
                await db
                    .Set<ComplianceSourceSyncRun>()
                    .AsNoTracking()
                    .AnyAsync(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.Id ==
                                activeSyncRunId &&
                            value.Status ==
                                ComplianceOperationsSyncRunStatuses
                                    .Running,
                        cancellationToken);

            var latestReconciliationAttempt =
                await db
                    .Set<ComplianceSourceSyncRun>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.SourceKey ==
                                rule.SourceKey &&
                            value.ConnectionId ==
                                rule.ConnectionId &&
                            value.ConnectionVersionId ==
                                rule.ConnectionVersionId &&
                            (
                                value.Mode ==
                                    ComplianceOperationsSyncModes
                                        .Full ||
                                value.Mode ==
                                    ComplianceOperationsSyncModes
                                        .Manual
                            ))
                    .OrderByDescending(
                        value =>
                            value.StartedAtUtc)
                    .Select(
                        value =>
                            (DateTime?)
                            value.StartedAtUtc)
                    .FirstOrDefaultAsync(
                        cancellationToken);

            var capabilityLimitationCodes =
                new List<string>();

            if (configured)
            {
                var successfulScopeKeys =
                    await db
                        .Set<ComplianceSourceSyncRun>()
                        .AsNoTracking()
                        .Where(
                            value =>
                                value.TargetOrganizationId ==
                                    targetOrganizationId &&
                                value.SourceKey ==
                                    rule.SourceKey &&
                                value.ConnectionId ==
                                    rule.ConnectionId &&
                                value.ConnectionVersionId ==
                                    rule.ConnectionVersionId &&
                                value.Status ==
                                    ComplianceOperationsSyncRunStatuses
                                        .Succeeded)
                        .Select(
                            value =>
                                value.ScopeKey)
                        .Distinct()
                        .OrderBy(
                            value =>
                                value)
                        .ToArrayAsync(
                            cancellationToken);

                foreach (
                    var successfulScopeKey
                    in successfulScopeKeys)
                {
                    var capabilityLimitationCode =
                        await db
                            .Set<ComplianceSourceSyncRun>()
                            .AsNoTracking()
                            .Where(
                                value =>
                                    value.TargetOrganizationId ==
                                        targetOrganizationId &&
                                    value.SourceKey ==
                                        rule.SourceKey &&
                                    value.ScopeKey ==
                                        successfulScopeKey &&
                                    value.ConnectionId ==
                                        rule.ConnectionId &&
                                    value.ConnectionVersionId ==
                                        rule.ConnectionVersionId &&
                                    value.Status ==
                                        ComplianceOperationsSyncRunStatuses
                                            .Succeeded)
                            .OrderByDescending(
                                value =>
                                    value.StartedAtUtc)
                            .ThenByDescending(
                                value =>
                                    value.Id)
                            .Select(
                                value =>
                                    value.CapabilityLimitationCode)
                            .FirstOrDefaultAsync(
                                cancellationToken);

                    if (
                        !string.IsNullOrWhiteSpace(
                            capabilityLimitationCode) &&
                        !capabilityLimitationCodes.Any(
                            existing =>
                                string.Equals(
                                    existing,
                                    capabilityLimitationCode,
                                    StringComparison.Ordinal)))
                    {
                        capabilityLimitationCodes.Add(
                            capabilityLimitationCode.Trim());
                    }
                }
            }

            var evaluated =
                ComplianceOperationsSourceHealthRules
                    .Evaluate(
                        rule,
                        health,
                        latestReconciliationAttempt,
                        activeSyncRunning,
                        nowUtc);

            results.Add(
                evaluated with
                {
                    CapabilityLimitationCodes =
                        capabilityLimitationCodes
                            .AsReadOnly()
                });
        }

        return results;
    }

    private static async Task<
        ComplianceDataSourcesConfiguration>
        LoadDataSourcesAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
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

        var configurationJson =
            persisted?.ConfigurationJson ??
            ComplianceOperationsSettingsDefaults
                .GetConfigurationJson(
                    ComplianceOperationsSettingsSectionKeys
                        .DataSources);

        using var document =
            JsonDocument.Parse(
                configurationJson);

        var normalized =
            ComplianceOperationsSettingsSchema
                .Normalize(
                    ComplianceOperationsSettingsSectionKeys
                        .DataSources,
                    document.RootElement);

        return JsonSerializer.Deserialize<
                   ComplianceDataSourcesConfiguration>(
                       normalized.ConfigurationJson,
                       ComplianceOperationsSettingsDefaults
                           .JsonOptions)
               ??
               throw new ComplianceMicrosoftRuntimeException(
                   StatusCodes.Status500InternalServerError,
                   "compliance.source_health.configuration_invalid",
                   "Data-source configuration could not be loaded.");
    }
}

public sealed record
    ComplianceOperationsSourceSyncExecutionContext(
        Guid RequestedByUserId,
        Guid? ActorOrganizationId,
        string AccessPath,
        string? Designation,
        Guid? AccessGrantId);

public static class
    ComplianceOperationsSourceSyncExecutionContextFactory
{
    public static bool TryCreate(
        ActiveSecurityContext? current,
        Guid targetOrganizationId,
        out ComplianceOperationsSourceSyncExecutionContext?
            execution)
    {
        execution =
            null;

        if (
            current is null ||
            targetOrganizationId == Guid.Empty ||
            current.TargetOrganizationId !=
                targetOrganizationId ||
            current.AssessmentId.HasValue ||
            current.AccessPath ==
                AccessPath.ExternalGrant ||
            !current.HasPermission(
                ArtyPermissions
                    .ComplianceOperations
                    .Sources
                    .Sync))
        {
            return false;
        }

        execution =
            new(
                current.UserId,
                current.ActorOrganizationId,
                current.AccessPath.ToString(),
                current.Designation?.ToString(),
                current.AccessGrantId);

        return true;
    }
}

public sealed record
    ComplianceOperationsSourceSyncDispatchCommand(
        Guid TargetOrganizationId,
        string SourceKey,
        string Mode,
        string IdempotencyKey,
        Guid? RequestedByUserId = null,
        Guid? ActorOrganizationId = null,
        string? AccessPath = null,
        string? Designation = null,
        Guid? AccessGrantId = null);

public sealed record
    ComplianceOperationsSourceSyncRunResult(
        Guid SyncRunId,
        string ScopeKey,
        string Mode,
        string Status,
        bool WasReplay,
        string? CapabilityLimitationCode = null);

public sealed record
    ComplianceOperationsSourceSyncDispatchResult(
        string SourceKey,
        string RequestedMode,
        string EffectiveMode,
        IReadOnlyList<
            ComplianceOperationsSourceSyncRunResult>
            Runs);

public sealed class
    ComplianceOperationsSourceSyncDispatcherTenantService
{
    private readonly
        ComplianceEntraInventorySyncCoordinatorTenantService
        _entra;

    private readonly
        ComplianceIntuneInventorySyncCoordinatorTenantService
        _intune;

    private readonly
        ComplianceDefenderInventorySyncCoordinatorTenantService
        _defender;

    private readonly
        ComplianceAzureInventorySyncCoordinatorTenantService
        _azure;

    private readonly
        ComplianceSharePointInventorySyncCoordinatorTenantService
        _sharePoint;

    public ComplianceOperationsSourceSyncDispatcherTenantService(
        ComplianceEntraInventorySyncCoordinatorTenantService entra,
        ComplianceIntuneInventorySyncCoordinatorTenantService intune,
        ComplianceDefenderInventorySyncCoordinatorTenantService defender,
        ComplianceAzureInventorySyncCoordinatorTenantService azure,
        ComplianceSharePointInventorySyncCoordinatorTenantService sharePoint)
    {
        _entra =
            entra ??
            throw new ArgumentNullException(
                nameof(entra));

        _intune =
            intune ??
            throw new ArgumentNullException(
                nameof(intune));

        _defender =
            defender ??
            throw new ArgumentNullException(
                nameof(defender));

        _azure =
            azure ??
            throw new ArgumentNullException(
                nameof(azure));

        _sharePoint =
            sharePoint ??
            throw new ArgumentNullException(
                nameof(sharePoint));
    }

    public async Task<
        ComplianceOperationsSourceSyncDispatchResult>
        DispatchAsync(
            TenantDbContext db,
            ComplianceOperationsSourceSyncDispatchCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        ArgumentNullException.ThrowIfNull(
            command);

        if (command.TargetOrganizationId == Guid.Empty)
        {
            throw Failure(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.sources.sync.target_required",
                "Target Organization is required.");
        }

        var source =
            NormalizeSourceKey(
                command.SourceKey);

        if (
            command.Mode is not
                ComplianceOperationsSyncModes.Full and not
                ComplianceOperationsSyncModes.Delta and not
                ComplianceOperationsSyncModes.Manual)
        {
            throw Failure(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.sources.sync.mode_invalid",
                "Source synchronization mode must be Full, Delta, or Manual.");
        }

        if (
            string.IsNullOrWhiteSpace(
                command.IdempotencyKey) ||
            command.IdempotencyKey.Trim().Length >
                120)
        {
            throw Failure(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.sources.sync.idempotency_invalid",
                "Source synchronization idempotency key is invalid.");
        }

        var key =
            command.IdempotencyKey.Trim();

        var runs =
            new List<
                ComplianceOperationsSourceSyncRunResult>();

        switch (source)
        {
            case ComplianceOperationsSourceKeys.Entra:
            {
                var result =
                    await _entra.ExecuteAsync(
                        db,
                        new ComplianceEntraDirectorySyncCommand(
                            command.TargetOrganizationId,
                            command.Mode,
                            key,
                            command.RequestedByUserId,
                            command.ActorOrganizationId,
                            command.AccessPath,
                            command.Designation,
                            command.AccessGrantId),
                        cancellationToken);

                runs.Add(
                    Run(
                        result.Users.SyncRunId,
                        result.Users.ScopeKey,
                        result.Users.Mode,
                        result.Users.Status,
                        result.Users.WasReplay,
                        result.Users.CapabilityLimitationCode));

                runs.Add(
                    Run(
                        result.Groups.SyncRunId,
                        result.Groups.ScopeKey,
                        result.Groups.Mode,
                        result.Groups.Status,
                        result.Groups.WasReplay,
                        result.Groups.CapabilityLimitationCode));

                runs.Add(
                    Run(
                        result.PrivilegedAccess.SyncRunId,
                        result.PrivilegedAccess.ScopeKey,
                        result.PrivilegedAccess.Mode,
                        result.PrivilegedAccess.Status,
                        result.PrivilegedAccess.WasReplay,
                        result.PrivilegedAccess.CapabilityLimitationCode));

                break;
            }

            case ComplianceOperationsSourceKeys.Intune:
            {
                var result =
                    await _intune.ExecuteAsync(
                        db,
                        new ComplianceIntuneInventorySyncCommand(
                            command.TargetOrganizationId,
                            command.Mode,
                            key,
                            command.RequestedByUserId,
                            command.ActorOrganizationId,
                            command.AccessPath,
                            command.Designation,
                            command.AccessGrantId),
                        cancellationToken);

                runs.Add(
                    Run(
                        result.Devices.SyncRunId,
                        result.Devices.ScopeKey,
                        result.Devices.Mode,
                        result.Devices.Status,
                        result.Devices.WasReplay));

                runs.Add(
                    Run(
                        result.Software.SyncRunId,
                        result.Software.ScopeKey,
                        result.Software.Mode,
                        result.Software.Status,
                        result.Software.WasReplay));

                break;
            }

            case ComplianceOperationsSourceKeys.Defender:
            {
                var result =
                    await _defender.ExecuteAsync(
                        db,
                        new ComplianceDefenderInventorySyncCommand(
                            command.TargetOrganizationId,
                            command.Mode,
                            key,
                            command.RequestedByUserId,
                            command.ActorOrganizationId,
                            command.AccessPath,
                            command.Designation,
                            command.AccessGrantId),
                        cancellationToken);

                runs.Add(
                    Run(
                        result.Devices.SyncRunId,
                        result.Devices.ScopeKey,
                        result.Devices.Mode,
                        result.Devices.Status,
                        result.Devices.WasReplay));

                break;
            }

            case ComplianceOperationsSourceKeys.Azure:
            {
                var result =
                    await _azure.ExecuteAsync(
                        db,
                        new ComplianceAzureInventorySyncCommand(
                            command.TargetOrganizationId,
                            command.Mode,
                            key,
                            command.RequestedByUserId,
                            command.ActorOrganizationId,
                            command.AccessPath,
                            command.Designation,
                            command.AccessGrantId),
                        cancellationToken);

                runs.Add(
                    Run(
                        result.Resources.SyncRunId,
                        result.Resources.ScopeKey,
                        result.Resources.Mode,
                        result.Resources.Status,
                        result.Resources.WasReplay));

                runs.Add(
                    Run(
                        result.RoleAssignments.SyncRunId,
                        result.RoleAssignments.ScopeKey,
                        result.RoleAssignments.Mode,
                        result.RoleAssignments.Status,
                        result.RoleAssignments.WasReplay));

                break;
            }

            case ComplianceOperationsSourceKeys.SharePoint:
            {
                var result =
                    await _sharePoint.ExecuteAsync(
                        db,
                        new ComplianceSharePointInventorySyncCommand(
                            command.TargetOrganizationId,
                            command.Mode,
                            key,
                            command.RequestedByUserId,
                            command.ActorOrganizationId,
                            command.AccessPath,
                            command.Designation,
                            command.AccessGrantId),
                        cancellationToken);

                runs.Add(
                    Run(
                        result.Access.SyncRunId,
                        result.Access.ScopeKey,
                        result.Access.Mode,
                        result.Access.Status,
                        result.Access.WasReplay));

                break;
            }

            default:
                throw Failure(
                    StatusCodes.Status422UnprocessableEntity,
                    "compliance.sources.sync.source_invalid",
                    "Source synchronization references an unsupported source.");
        }

        var effectiveModes =
            runs
                .Select(
                    value =>
                        value.Mode)
                .Distinct(
                    StringComparer.Ordinal)
                .ToArray();

        var effectiveMode =
            effectiveModes.Length == 1
                ? effectiveModes[0]
                : "Mixed";

        return new(
            source,
            command.Mode,
            effectiveMode,
            runs);
    }

    public static string NormalizeSourceKey(
        string? sourceKey)
    {
        if (string.IsNullOrWhiteSpace(
                sourceKey))
        {
            throw Failure(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.sources.sync.source_invalid",
                "A canonical source key is required.");
        }

        var canonical =
            ComplianceOperationsSourceKeys
                .All
                .FirstOrDefault(
                    value =>
                        string.Equals(
                            value,
                            sourceKey.Trim(),
                            StringComparison.OrdinalIgnoreCase));

        return canonical ??
               throw Failure(
                   StatusCodes.Status422UnprocessableEntity,
                   "compliance.sources.sync.source_invalid",
                   "Source synchronization references an unsupported source.");
    }

    private static ComplianceOperationsSourceSyncRunResult
        Run(
            Guid syncRunId,
            string scopeKey,
            string mode,
            string status,
            bool wasReplay,
            string? capabilityLimitationCode = null) =>
        new(
            syncRunId,
            scopeKey,
            mode,
            status,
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
}
