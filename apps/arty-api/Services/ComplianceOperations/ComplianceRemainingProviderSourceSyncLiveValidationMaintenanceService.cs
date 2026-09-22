using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Services.ComplianceOperations.Microsoft;
using Arty.Application.Artimation;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.ComplianceOperations;

public sealed record
    ComplianceRemainingProviderSourceSyncLiveValidationState(
        Guid OrganizationId,
        string SourceKey,
        bool Configured,
        bool ConnectionIdentityComplete,
        Guid? ConnectionId,
        Guid? ConnectionVersionId,
        int RunCount,
        bool RunScopesValidated,
        bool RunsPersisted,
        bool SourceHealthValidated,
        int BoundSourceObjectCount,
        int ObservationCount,
        bool Passed,
        string? FailureCode,
        string? FailureMessage);

public sealed record
    ComplianceRemainingProviderSourceSyncLiveConfigurationState(
        Guid OrganizationId,
        string? OrganizationName,
        string? OrganizationSlug,
        string SourceKey,
        bool RulePresent,
        bool Configured,
        bool ConnectionIdentityComplete,
        Guid? ConnectionId,
        Guid? ConnectionVersionId,
        bool ConfigurationValid,
        string? FailureCode,
        string? FailureMessage);
public sealed class
    ComplianceRemainingProviderSourceSyncLiveValidationMaintenanceService
{
    private static readonly string[]
        RemainingSourceKeys =
        [
            ComplianceOperationsSourceKeys.Intune,
            ComplianceOperationsSourceKeys.Defender,
            ComplianceOperationsSourceKeys.Azure,
            ComplianceOperationsSourceKeys.SharePoint
        ];

    private readonly ArtyDbContext
        _controlPlane;

    private readonly TenantDbContextResolver
        _resolver;

    private readonly
        ComplianceOperationsSourceSyncDispatcherTenantService
        _dispatcher;

    public
        ComplianceRemainingProviderSourceSyncLiveValidationMaintenanceService(
            ArtyDbContext controlPlane,
            TenantDbContextResolver resolver,
            ComplianceOperationsSourceSyncDispatcherTenantService dispatcher)
    {
        _controlPlane =
            controlPlane ??
            throw new ArgumentNullException(
                nameof(controlPlane));

        _resolver =
            resolver ??
            throw new ArgumentNullException(
                nameof(resolver));

        _dispatcher =
            dispatcher ??
            throw new ArgumentNullException(
                nameof(dispatcher));
    }

    public async Task<
        IReadOnlyList<
            ComplianceRemainingProviderSourceSyncLiveConfigurationState>>
        InspectAllAsync(
            CancellationToken cancellationToken = default)
    {
        /*
         * Read-only configuration inspection.
         *
         * This deliberately does not invoke the dispatcher, a provider
         * connection resolver, an access-token provider, or any remote API.
         */
        var organizations =
            await _controlPlane
                .OrganizationAuthorityStates
                .AsNoTracking()
                .Join(
                    _controlPlane.Organizations
                        .AsNoTracking(),
                    authority =>
                        authority.OrganizationId,
                    organization =>
                        organization.Id,
                    (
                        authority,
                        organization
                    ) =>
                        new
                        {
                            authority.OrganizationId,
                            organization.Name,
                            organization.Slug
                        })
                .OrderBy(
                    value =>
                        value.OrganizationId)
                .ToArrayAsync(
                    cancellationToken);

        var states =
            new List<
                ComplianceRemainingProviderSourceSyncLiveConfigurationState>();

        foreach (var organization in organizations)
        {
            cancellationToken.ThrowIfCancellationRequested();

            await using var db =
                await _resolver
                    .CreateForTrustedMaintenanceAsync(
                        organization.OrganizationId,
                        cancellationToken);

            ComplianceDataSourcesConfiguration configuration;

            try
            {
                configuration =
                    await LoadDataSourcesAsync(
                        db,
                        organization.OrganizationId,
                        cancellationToken);
            }
            catch (Exception exception)
            {
                foreach (
                    var sourceKey
                    in RemainingSourceKeys)
                {
                    states.Add(
                        new(
                            organization.OrganizationId,
                            organization.Name,
                            organization.Slug,
                            sourceKey,
                            RulePresent:
                                false,
                            Configured:
                                false,
                            ConnectionIdentityComplete:
                                false,
                            ConnectionId:
                                null,
                            ConnectionVersionId:
                                null,
                            ConfigurationValid:
                                false,
                            FailureCode:
                                "compliance.providers.config.configuration_invalid",
                            FailureMessage:
                                exception.GetType().Name));
                }

                continue;
            }

            foreach (
                var sourceKey
                in RemainingSourceKeys)
            {
                cancellationToken.ThrowIfCancellationRequested();

                ComplianceDataSourceRule? rule;

                try
                {
                    rule =
                        configuration.Sources
                            .SingleOrDefault(
                                value =>
                                    string.Equals(
                                        value.SourceKey,
                                        sourceKey,
                                        StringComparison.Ordinal));
                }
                catch (InvalidOperationException)
                {
                    states.Add(
                        new(
                            organization.OrganizationId,
                            organization.Name,
                            organization.Slug,
                            sourceKey,
                            RulePresent:
                                true,
                            Configured:
                                false,
                            ConnectionIdentityComplete:
                                false,
                            ConnectionId:
                                null,
                            ConnectionVersionId:
                                null,
                            ConfigurationValid:
                                false,
                            FailureCode:
                                "compliance.providers.config.source_rule_ambiguous",
                            FailureMessage:
                                "More than one canonical data-source rule exists for the source."));

                    continue;
                }

                if (rule is null)
                {
                    states.Add(
                        new(
                            organization.OrganizationId,
                            organization.Name,
                            organization.Slug,
                            sourceKey,
                            RulePresent:
                                false,
                            Configured:
                                false,
                            ConnectionIdentityComplete:
                                false,
                            ConnectionId:
                                null,
                            ConnectionVersionId:
                                null,
                            ConfigurationValid:
                                false,
                            FailureCode:
                                "compliance.providers.config.source_rule_missing",
                            FailureMessage:
                                "Canonical data-source rule is missing."));

                    continue;
                }

                var hasConnectionId =
                    rule.ConnectionId.HasValue;

                var hasConnectionVersionId =
                    rule.ConnectionVersionId.HasValue;

                var configured =
                    hasConnectionId &&
                    hasConnectionVersionId;

                var connectionIdentityComplete =
                    hasConnectionId ==
                    hasConnectionVersionId;

                states.Add(
                    new(
                        organization.OrganizationId,
                        organization.Name,
                        organization.Slug,
                        sourceKey,
                        RulePresent:
                            true,
                        configured,
                        connectionIdentityComplete,
                        rule.ConnectionId,
                        rule.ConnectionVersionId,
                        ConfigurationValid:
                            connectionIdentityComplete,
                        FailureCode:
                            connectionIdentityComplete
                                ? null
                                : "compliance.providers.config.connection_identity_incomplete",
                        FailureMessage:
                            connectionIdentityComplete
                                ? null
                                : "Data-source rule contains a partial Artimation Connection identity."));
            }
        }

        return states;
    }
    public async Task<
        IReadOnlyList<
            ComplianceRemainingProviderSourceSyncLiveValidationState>>
        ValidateAllAsync(
            CancellationToken cancellationToken = default)
    {
        /*
         * Only Organizations with established canonical authority are
         * eligible. Validation must never establish tenant authority as
         * a side effect.
         */
        var organizationIds =
            await _controlPlane
                .OrganizationAuthorityStates
                .AsNoTracking()
                .OrderBy(
                    value =>
                        value.OrganizationId)
                .Select(
                    value =>
                        value.OrganizationId)
                .ToArrayAsync(
                    cancellationToken);

        var states =
            new List<
                ComplianceRemainingProviderSourceSyncLiveValidationState>();

        foreach (var organizationId in organizationIds)
        {
            cancellationToken.ThrowIfCancellationRequested();

            await using var db =
                await _resolver
                    .CreateForTrustedMaintenanceAsync(
                        organizationId,
                        cancellationToken);

            ComplianceDataSourcesConfiguration configuration;

            try
            {
                configuration =
                    await LoadDataSourcesAsync(
                        db,
                        organizationId,
                        cancellationToken);
            }
            catch (Exception exception)
            {
                foreach (
                    var sourceKey
                    in RemainingSourceKeys)
                {
                    states.Add(
                        Failure(
                            organizationId,
                            sourceKey,
                            configured:
                                false,
                            connectionIdentityComplete:
                                false,
                            connectionId:
                                null,
                            connectionVersionId:
                                null,
                            "compliance.providers.live.configuration_invalid",
                            exception.GetType().Name));
                }

                continue;
            }

            foreach (
                var sourceKey
                in RemainingSourceKeys)
            {
                cancellationToken.ThrowIfCancellationRequested();

                ComplianceDataSourceRule? rule;

                try
                {
                    rule =
                        configuration.Sources
                            .SingleOrDefault(
                                value =>
                                    string.Equals(
                                        value.SourceKey,
                                        sourceKey,
                                        StringComparison.Ordinal));
                }
                catch (InvalidOperationException)
                {
                    states.Add(
                        Failure(
                            organizationId,
                            sourceKey,
                            configured:
                                false,
                            connectionIdentityComplete:
                                false,
                            connectionId:
                                null,
                            connectionVersionId:
                                null,
                            "compliance.providers.live.source_rule_ambiguous",
                            "More than one canonical data-source rule exists for the source."));

                    continue;
                }

                if (rule is null)
                {
                    states.Add(
                        Failure(
                            organizationId,
                            sourceKey,
                            configured:
                                false,
                            connectionIdentityComplete:
                                false,
                            connectionId:
                                null,
                            connectionVersionId:
                                null,
                            "compliance.providers.live.source_rule_missing",
                            "Canonical data-source rule is missing."));

                    continue;
                }

                var hasConnectionId =
                    rule.ConnectionId.HasValue;

                var hasConnectionVersionId =
                    rule.ConnectionVersionId.HasValue;

                var configured =
                    hasConnectionId ||
                    hasConnectionVersionId;

                var connectionIdentityComplete =
                    hasConnectionId ==
                    hasConnectionVersionId;

                /*
                 * A completely unbound source is valid configuration and is
                 * deliberately skipped. A partially bound source is invalid
                 * and fails closed.
                 */
                if (!configured)
                {
                    states.Add(
                        new(
                            organizationId,
                            sourceKey,
                            Configured:
                                false,
                            ConnectionIdentityComplete:
                                true,
                            ConnectionId:
                                null,
                            ConnectionVersionId:
                                null,
                            RunCount:
                                0,
                            RunScopesValidated:
                                true,
                            RunsPersisted:
                                true,
                            SourceHealthValidated:
                                true,
                            BoundSourceObjectCount:
                                0,
                            ObservationCount:
                                0,
                            Passed:
                                true,
                            FailureCode:
                                null,
                            FailureMessage:
                                null));

                    continue;
                }

                if (!connectionIdentityComplete)
                {
                    states.Add(
                        Failure(
                            organizationId,
                            sourceKey,
                            configured:
                                true,
                            connectionIdentityComplete:
                                false,
                            rule.ConnectionId,
                            rule.ConnectionVersionId,
                            "compliance.providers.live.connection_identity_incomplete",
                            "Configured source must contain both ConnectionId and ConnectionVersionId."));

                    continue;
                }

                states.Add(
                    await ValidateConfiguredSourceAsync(
                        db,
                        organizationId,
                        rule,
                        cancellationToken));
            }
        }

        return states;
    }

    private async Task<
        ComplianceRemainingProviderSourceSyncLiveValidationState>
        ValidateConfiguredSourceAsync(
            TenantDbContext db,
            Guid organizationId,
            ComplianceDataSourceRule rule,
            CancellationToken cancellationToken)
    {
        try
        {
            var sourceKey =
                ComplianceOperationsSourceSyncDispatcherTenantService
                    .NormalizeSourceKey(
                        rule.SourceKey);

            if (
                string.Equals(
                    sourceKey,
                    ComplianceOperationsSourceKeys.Entra,
                    StringComparison.Ordinal))
            {
                return Failure(
                    organizationId,
                    sourceKey,
                    configured:
                        true,
                    connectionIdentityComplete:
                        true,
                    rule.ConnectionId,
                    rule.ConnectionVersionId,
                    "compliance.providers.live.entra_not_permitted",
                    "Entra is validated by its dedicated deep-integrity pipeline.");
            }

            var expectedRunCount =
                ExpectedRunCount(
                    sourceKey);

            /*
             * Unique maintenance key guarantees a real collection rather
             * than replaying an earlier successful run.
             *
             * No RequestedByUserId or ActorOrganizationId is fabricated.
             */
            var idempotencyKey =
                $"maintenance:provider-live:{sourceKey.ToLowerInvariant()}:{Guid.NewGuid():N}";

            var dispatch =
                await _dispatcher
                    .DispatchAsync(
                        db,
                        new ComplianceOperationsSourceSyncDispatchCommand(
                            organizationId,
                            sourceKey,
                            ComplianceOperationsSyncModes.Manual,
                            idempotencyKey),
                        cancellationToken);

            var runScopesValidated =
                string.Equals(
                    dispatch.SourceKey,
                    sourceKey,
                    StringComparison.Ordinal) &&
                string.Equals(
                    dispatch.RequestedMode,
                    ComplianceOperationsSyncModes.Manual,
                    StringComparison.Ordinal) &&
                string.Equals(
                    dispatch.EffectiveMode,
                    ComplianceOperationsSyncModes.Manual,
                    StringComparison.Ordinal) &&
                dispatch.Runs.Count ==
                    expectedRunCount &&
                dispatch.Runs.All(
                    value =>
                        !string.IsNullOrWhiteSpace(
                            value.ScopeKey) &&
                        string.Equals(
                            value.Mode,
                            ComplianceOperationsSyncModes.Manual,
                            StringComparison.Ordinal) &&
                        string.Equals(
                            value.Status,
                            ComplianceOperationsSyncRunStatuses
                                .Succeeded,
                            StringComparison.Ordinal) &&
                        !value.WasReplay) &&
                dispatch.Runs
                    .Select(
                        value =>
                            value.ScopeKey)
                    .Distinct(
                        StringComparer.Ordinal)
                    .Count() ==
                    expectedRunCount;

            Require(
                runScopesValidated,
                "compliance.providers.live.dispatch_invalid",
                "Provider dispatcher did not return the expected successful canonical run set.");

            var runIds =
                dispatch.Runs
                    .Select(
                        value =>
                            value.SyncRunId)
                    .Distinct()
                    .ToArray();

            Require(
                runIds.Length ==
                    expectedRunCount,
                "compliance.providers.live.run_identity_invalid",
                "Provider dispatcher returned an invalid sync-run identity set.");

            var persistedRuns =
                await db
                    .Set<ComplianceSourceSyncRun>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                organizationId &&
                            runIds.Contains(
                                value.Id))
                    .ToArrayAsync(
                        cancellationToken);

            var runsPersisted =
                persistedRuns.Length ==
                    expectedRunCount &&
                persistedRuns.All(
                    value =>
                        string.Equals(
                            value.SourceKey,
                            sourceKey,
                            StringComparison.Ordinal) &&
                        string.Equals(
                            value.Mode,
                            ComplianceOperationsSyncModes.Manual,
                            StringComparison.Ordinal) &&
                        string.Equals(
                            value.Status,
                            ComplianceOperationsSyncRunStatuses
                                .Succeeded,
                            StringComparison.Ordinal) &&
                        value.CompletedAtUtc.HasValue &&
                        value.ConnectionId ==
                            rule.ConnectionId &&
                        value.ConnectionVersionId ==
                            rule.ConnectionVersionId &&
                        value.FailureCode is null &&
                        value.FailureSummary is null);

            Require(
                runsPersisted,
                "compliance.providers.live.persisted_runs_invalid",
                "Persisted provider runs do not match the successful canonical dispatcher result.");

            var authorityKeys =
                persistedRuns
                    .Select(
                        value =>
                            value.SourceAuthorityKey)
                    .Where(
                        value =>
                            !string.IsNullOrWhiteSpace(
                                value))
                    .Distinct(
                        StringComparer.OrdinalIgnoreCase)
                    .ToArray();

            Require(
                authorityKeys.Length == 1,
                "compliance.providers.live.source_authority_invalid",
                "Provider sync runs did not converge on exactly one source authority.");

            var sourceAuthorityKey =
                authorityKeys[0];

            var healthRows =
                await db
                    .Set<ComplianceSourceHealth>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                organizationId &&
                            value.SourceKey ==
                                sourceKey &&
                            value.SourceAuthorityKey ==
                                sourceAuthorityKey &&
                            value.ConnectionId ==
                                rule.ConnectionId &&
                            value.ConnectionVersionId ==
                                rule.ConnectionVersionId)
                    .ToArrayAsync(
                        cancellationToken);

            var sourceHealthValidated =
                healthRows.Length > 0 &&
                healthRows.All(
                    value =>
                        string.Equals(
                            value.Status,
                            ComplianceOperationsSourceHealthStatuses
                                .Healthy,
                            StringComparison.Ordinal) &&
                        !value.ActiveSyncRunId.HasValue &&
                        value.LastSuccessfulSyncAtUtc.HasValue &&
                        value.LastAttemptAtUtc.HasValue &&
                        value.ConsecutiveFailures == 0 &&
                        value.LastFailureCode is null);

            Require(
                sourceHealthValidated,
                "compliance.providers.live.source_health_invalid",
                "Provider source health does not represent a completed successful sync.");

            var boundSourceObjectCount =
                await db
                    .Set<ComplianceSourceBinding>()
                    .AsNoTracking()
                    .CountAsync(
                        value =>
                            value.TargetOrganizationId ==
                                organizationId &&
                            value.SourceKey ==
                                sourceKey &&
                            value.SourceAuthorityKey ==
                                sourceAuthorityKey &&
                            value.BindingState ==
                                ComplianceOperationsSourceBindingStates
                                    .Bound,
                        cancellationToken);

            var observationCount =
                await db
                    .Set<ComplianceSourceObservation>()
                    .AsNoTracking()
                    .CountAsync(
                        value =>
                            value.TargetOrganizationId ==
                                organizationId &&
                            value.SourceKey ==
                                sourceKey &&
                            value.SyncRunId.HasValue &&
                            runIds.Contains(
                                value.SyncRunId.Value),
                        cancellationToken);

            return new(
                organizationId,
                sourceKey,
                Configured:
                    true,
                ConnectionIdentityComplete:
                    true,
                rule.ConnectionId,
                rule.ConnectionVersionId,
                dispatch.Runs.Count,
                runScopesValidated,
                runsPersisted,
                sourceHealthValidated,
                boundSourceObjectCount,
                observationCount,
                Passed:
                    true,
                FailureCode:
                    null,
                FailureMessage:
                    null);
        }
        catch (ComplianceMicrosoftRuntimeException exception)
        {
            return Failure(
                organizationId,
                rule.SourceKey,
                configured:
                    true,
                connectionIdentityComplete:
                    true,
                rule.ConnectionId,
                rule.ConnectionVersionId,
                exception.Code,
                exception.Message);
        }
        catch (Exception exception)
        {
            return Failure(
                organizationId,
                rule.SourceKey,
                configured:
                    true,
                connectionIdentityComplete:
                    true,
                rule.ConnectionId,
                rule.ConnectionVersionId,
                "compliance.providers.live.unexpected_failure",
                $"{exception.GetType().Name}: {exception.Message}");
        }
    }

    private static int ExpectedRunCount(
        string sourceKey)
    {
        if (
            string.Equals(
                sourceKey,
                ComplianceOperationsSourceKeys.Intune,
                StringComparison.Ordinal))
        {
            return 2;
        }

        if (
            string.Equals(
                sourceKey,
                ComplianceOperationsSourceKeys.Defender,
                StringComparison.Ordinal))
        {
            return 1;
        }

        if (
            string.Equals(
                sourceKey,
                ComplianceOperationsSourceKeys.Azure,
                StringComparison.Ordinal))
        {
            return 2;
        }

        if (
            string.Equals(
                sourceKey,
                ComplianceOperationsSourceKeys.SharePoint,
                StringComparison.Ordinal))
        {
            return 1;
        }

        throw new InvalidOperationException(
            $"Unsupported remaining provider source '{sourceKey}'.");
    }

    private static async Task<
        ComplianceDataSourcesConfiguration>
        LoadDataSourcesAsync(
            TenantDbContext db,
            Guid organizationId,
            CancellationToken cancellationToken)
    {
        var persisted =
            await db
                .Set<ComplianceOperationsSettingsSection>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            organizationId &&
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

        return
            JsonSerializer.Deserialize<
                ComplianceDataSourcesConfiguration>(
                    normalized.ConfigurationJson,
                    ComplianceOperationsSettingsDefaults
                        .JsonOptions)
            ??
            throw new InvalidOperationException(
                "Compliance Operations Data Sources configuration could not be loaded.");
    }

    private static void Require(
        bool condition,
        string code,
        string message)
    {
        if (!condition)
        {
            throw new
                ComplianceRemainingProviderSourceSyncLiveValidationException(
                    code,
                    message);
        }
    }

    private static
        ComplianceRemainingProviderSourceSyncLiveValidationState
        Failure(
            Guid organizationId,
            string sourceKey,
            bool configured,
            bool connectionIdentityComplete,
            Guid? connectionId,
            Guid? connectionVersionId,
            string code,
            string message) =>
        new(
            organizationId,
            sourceKey,
            configured,
            connectionIdentityComplete,
            connectionId,
            connectionVersionId,
            RunCount:
                0,
            RunScopesValidated:
                false,
            RunsPersisted:
                false,
            SourceHealthValidated:
                false,
            BoundSourceObjectCount:
                0,
            ObservationCount:
                0,
            Passed:
                false,
            FailureCode:
                code,
            FailureMessage:
                message);

    private sealed class
        ComplianceRemainingProviderSourceSyncLiveValidationException
        : Exception
    {
        public
            ComplianceRemainingProviderSourceSyncLiveValidationException(
                string code,
                string message)
            : base(
                message)
        {
            Code =
                code;
        }

        public string Code { get; }
    }
}