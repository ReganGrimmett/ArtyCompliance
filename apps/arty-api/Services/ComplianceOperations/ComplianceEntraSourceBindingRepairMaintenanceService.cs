using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.ComplianceOperations.Microsoft;
using Arty.Application.Artimation;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.ComplianceOperations;

public sealed record
    ComplianceEntraSourceBindingRepairResult(
        Guid OrganizationId,
        Guid ConnectionId,
        Guid PreviousConnectionVersionId,
        Guid CurrentConnectionVersionId,
        int CurrentConnectionVersionNumber,
        bool BindingChanged,
        int SettingsVersion);

public sealed class
    ComplianceEntraSourceBindingRepairException
    : Exception
{
    public ComplianceEntraSourceBindingRepairException(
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

public sealed class
    ComplianceEntraSourceBindingRepairMaintenanceService(
        TenantDbContextResolver resolver,
        ComplianceEntraSourceSyncLiveValidationMaintenanceService
            liveInspector,
        ComplianceMicrosoftConnectionTenantService connections)
{
    public async Task<
        ComplianceEntraSourceBindingRepairResult>
        RepairAsync(
            string? directoryTenantId,
            string? operatorUserId,
            CancellationToken cancellationToken = default)
    {
        var operatorInspection =
            await liveInspector
                .InspectProvisioningOperatorsAsync(
                    directoryTenantId,
                    cancellationToken);

        if (
            !Guid.TryParse(
                operatorUserId,
                out var requestedOperatorUserId) ||
            requestedOperatorUserId ==
                Guid.Empty)
        {
            throw new
                ComplianceEntraSourceBindingRepairException(
                    "compliance.entra.binding_repair.operator_invalid",
                    "A valid Arty operator user ID is required.");
        }

        var operatorCandidate =
            operatorInspection.Candidates
                .SingleOrDefault(
                    value =>
                        value.UserId ==
                        requestedOperatorUserId);

        if (operatorCandidate is null)
        {
            throw new
                ComplianceEntraSourceBindingRepairException(
                    "compliance.entra.binding_repair.operator_not_authorized",
                    "The requested Arty operator is not an active member of the target Organization.");
        }

        var targetOrganizationId =
            operatorInspection.OrganizationId;

        await using var db =
            await resolver
                .CreateForTrustedMaintenanceAsync(
                    targetOrganizationId,
                    cancellationToken);

        var settingsService =
            new ComplianceOperationsSettingsTenantService(
                db);

        var currentDataSources =
            await settingsService.GetSectionAsync(
                targetOrganizationId,
                ComplianceOperationsSettingsSectionKeys
                    .DataSources,
                "Data Sources",
                cancellationToken);

        if (
            currentDataSources.IsDefault ||
            !currentDataSources.ConcurrencyToken.HasValue)
        {
            throw new
                ComplianceEntraSourceBindingRepairException(
                    "compliance.entra.binding_repair.settings_not_persisted",
                    "Persisted Data Sources settings with a concurrency token are required before repairing the Entra connection binding.");
        }

        var configuration =
            currentDataSources.Configuration
                .Deserialize<
                    ComplianceDataSourcesConfiguration>(
                        ComplianceOperationsSettingsDefaults
                            .JsonOptions)
            ??
            throw new
                ComplianceEntraSourceBindingRepairException(
                    "compliance.entra.binding_repair.settings_invalid",
                    "Persisted Data Sources settings could not be read.");

        var entraRules =
            configuration.Sources
                .Where(
                    value =>
                        string.Equals(
                            value.SourceKey,
                            ComplianceOperationsSourceKeys
                                .Entra,
                            StringComparison.Ordinal))
                .ToArray();

        if (entraRules.Length != 1)
        {
            throw new
                ComplianceEntraSourceBindingRepairException(
                    "compliance.entra.binding_repair.rule_invalid",
                    "Compliance Operations must contain exactly one canonical Entra data-source rule.");
        }

        var entraRule =
            entraRules[0];

        if (
            !entraRule.ConnectionId.HasValue ||
            !entraRule.ConnectionVersionId.HasValue)
        {
            throw new
                ComplianceEntraSourceBindingRepairException(
                    "compliance.entra.binding_repair.source_not_configured",
                    "The Entra data source must have an existing Artimation Connection binding before it can be repaired.");
        }

        var connection =
            await db.ArtimationConnections
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            entraRule.ConnectionId.Value &&
                        value.TargetOrganizationId ==
                            targetOrganizationId,
                    cancellationToken)
            ??
            throw new
                ComplianceEntraSourceBindingRepairException(
                    "compliance.entra.binding_repair.connection_missing",
                    "The configured Microsoft Artimation Connection was not found for the target Organization.");

        if (
            !string.Equals(
                connection.Status,
                ArtimationConnectionStatuses.Active,
                StringComparison.Ordinal) ||
            !connection.CurrentPublishedVersionNumber.HasValue)
        {
            throw new
                ComplianceEntraSourceBindingRepairException(
                    "compliance.entra.binding_repair.connection_not_active",
                    "The configured Microsoft Artimation Connection does not have an active published version.");
        }

        var currentVersion =
            await db.ArtimationConnectionVersions
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.ArtimationConnectionId ==
                            connection.Id &&
                        value.VersionNumber ==
                            connection
                                .CurrentPublishedVersionNumber
                                .Value,
                    cancellationToken)
            ??
            throw new
                ComplianceEntraSourceBindingRepairException(
                    "compliance.entra.binding_repair.current_version_missing",
                    "The current published Microsoft Artimation Connection version could not be resolved.");

        /*
         * This is intentionally an executable-version validation,
         * not a bypass. The canonical Artimation current-version
         * policy remains authoritative.
         */
        _ =
            await connections.ResolveAsync(
                db,
                targetOrganizationId,
                connection.Id,
                currentVersion.Id,
                cancellationToken);

        var previousVersionId =
            entraRule.ConnectionVersionId.Value;

        if (
            previousVersionId ==
            currentVersion.Id)
        {
            return new(
                targetOrganizationId,
                connection.Id,
                previousVersionId,
                currentVersion.Id,
                currentVersion.VersionNumber,
                false,
                currentDataSources.Version);
        }

        entraRule.ConnectionVersionId =
            currentVersion.Id;

        var normalized =
            ComplianceOperationsSettingsSchema.Normalize(
                ComplianceOperationsSettingsSectionKeys
                    .DataSources,
                JsonSerializer.SerializeToElement(
                    configuration,
                    ComplianceOperationsSettingsDefaults
                        .JsonOptions));

        var actor =
            new ComplianceOperationsSettingsActor(
                requestedOperatorUserId,
                targetOrganizationId,
                "DirectMember",
                null,
                null);

        var saved =
            await settingsService.SaveSectionAsync(
                targetOrganizationId,
                ComplianceOperationsSettingsSectionKeys
                    .DataSources,
                "Data Sources",
                normalized.ConfigurationJson,
                currentDataSources.ConcurrencyToken,
                actor,
                cancellationToken);

        return new(
            targetOrganizationId,
            connection.Id,
            previousVersionId,
            currentVersion.Id,
            currentVersion.VersionNumber,
            true,
            saved.Version);
    }
}
