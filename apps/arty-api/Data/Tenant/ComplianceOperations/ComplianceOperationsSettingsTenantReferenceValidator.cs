using System.Text.Json;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.ComplianceOperations.Microsoft;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public sealed class
    ComplianceOperationsSettingsTenantReferenceException
    : Exception
{
    public ComplianceOperationsSettingsTenantReferenceException(
        string code,
        string message)
        : base(message)
    {
        Code =
            code;
    }

    public string Code { get; }
}

public static class
    ComplianceOperationsSettingsTenantReferenceValidator
{
    public static async Task ValidateAsync(
        TenantDbContext db,
        Guid targetOrganizationId,
        string sectionKey,
        string normalizedConfigurationJson,
        CancellationToken cancellationToken = default, IArtimationConnectionExecutionAuthority? connectionAuthority = null)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        if (
            targetOrganizationId ==
                Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(
                nameof(targetOrganizationId));
        }

        if (
            string.Equals(
                sectionKey,
                ComplianceOperationsSettingsSectionKeys
                    .InactivityRules,
                StringComparison.Ordinal))
        {
            var value =
                Deserialize<
                    ComplianceInactivityRulesConfiguration>(
                        normalizedConfigurationJson);

            await ValidateUsersAsync(
                db,
                targetOrganizationId,
                value.ExcludedCanonicalUserIds,
                "compliance.settings.inactivity.user_exclusion_invalid",
                "An excluded User is not an active canonical User in the target Organization.",
                cancellationToken);

            await ValidateDevicesAsync(
                db,
                targetOrganizationId,
                value.ExcludedCanonicalDeviceIds,
                cancellationToken);

            return;
        }

        if (
            string.Equals(
                sectionKey,
                ComplianceOperationsSettingsSectionKeys
                    .ServiceAccountRules,
                StringComparison.Ordinal))
        {
            var value =
                Deserialize<
                    ComplianceServiceAccountRulesConfiguration>(
                        normalizedConfigurationJson);

            await ValidateUsersAsync(
                db,
                targetOrganizationId,
                value.ExcludedCanonicalUserIds,
                "compliance.settings.service_accounts.exclusion_invalid",
                "A Service Account exclusion is not an active canonical User in the target Organization.",
                cancellationToken);

            return;
        }

        if (
            string.Equals(
                sectionKey,
                ComplianceOperationsSettingsSectionKeys
                    .DataSources,
                StringComparison.Ordinal))
        {
            await ValidateDataSourcesAsync(
                db,
                targetOrganizationId,
                Deserialize<
                    ComplianceDataSourcesConfiguration>(
                        normalizedConfigurationJson),
                cancellationToken, connectionAuthority);
        }
    }

    public static async Task<bool>
        DataSourceBindingsChangedAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            string normalizedConfigurationJson,
            CancellationToken cancellationToken = default)
    {
        var next =
            Deserialize<
                ComplianceDataSourcesConfiguration>(
                    normalizedConfigurationJson);

        var currentSection =
            await db.Set<
                    ComplianceOperationsSettingsSection>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.SectionKey ==
                            ComplianceOperationsSettingsSectionKeys
                                .DataSources,
                    cancellationToken);

        var current =
            Deserialize<
                ComplianceDataSourcesConfiguration>(
                    currentSection
                        ?.ConfigurationJson ??
                    ComplianceOperationsSettingsDefaults
                        .GetConfigurationJson(
                            ComplianceOperationsSettingsSectionKeys
                                .DataSources));

        var currentMap =
            current.Sources
                .ToDictionary(
                    value =>
                        value.SourceKey,
                    value =>
                        (
                            value.ConnectionId,
                            value.ConnectionVersionId
                        ),
                    StringComparer.Ordinal);

        foreach (var source in next.Sources)
        {
            if (
                !currentMap.TryGetValue(
                    source.SourceKey,
                    out var currentBinding) ||
                currentBinding.ConnectionId !=
                    source.ConnectionId ||
                currentBinding.ConnectionVersionId !=
                    source.ConnectionVersionId)
            {
                return true;
            }
        }

        return false;
    }

    private static async Task ValidateUsersAsync(
        TenantDbContext db,
        Guid targetOrganizationId,
        IReadOnlyCollection<Guid> userIds,
        string code,
        string message,
        CancellationToken cancellationToken)
    {
        if (userIds.Count == 0)
        {
            return;
        }

        var existing =
            await db.Set<ComplianceUser>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        !value.IsDeleted &&
                        userIds.Contains(
                            value.Id))
                .Select(
                    value =>
                        value.Id)
                .ToArrayAsync(
                    cancellationToken);

        if (
            existing.Length !=
                userIds.Count ||
            !userIds.All(
                existing.Contains))
        {
            throw new
                ComplianceOperationsSettingsTenantReferenceException(
                    code,
                    message);
        }
    }

    private static async Task ValidateDevicesAsync(
        TenantDbContext db,
        Guid targetOrganizationId,
        IReadOnlyCollection<Guid> deviceIds,
        CancellationToken cancellationToken)
    {
        if (deviceIds.Count == 0)
        {
            return;
        }

        var existing =
            await db.Set<ComplianceDevice>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        !value.IsDeleted &&
                        deviceIds.Contains(
                            value.Id))
                .Select(
                    value =>
                        value.Id)
                .ToArrayAsync(
                    cancellationToken);

        if (
            existing.Length !=
                deviceIds.Count ||
            !deviceIds.All(
                existing.Contains))
        {
            throw new
                ComplianceOperationsSettingsTenantReferenceException(
                    "compliance.settings.inactivity.device_exclusion_invalid",
                    "An excluded Device is not an active canonical Device in the target Organization.");
        }
    }

    private static async Task ValidateDataSourcesAsync(
        TenantDbContext db,
        Guid targetOrganizationId,
        ComplianceDataSourcesConfiguration value,
        CancellationToken cancellationToken, IArtimationConnectionExecutionAuthority? connectionAuthority)
    {
        var microsoftResolver =
            new ComplianceMicrosoftConnectionTenantService(connectionAuthority);

        var defenderResolver =
            new ComplianceDefenderConnectionTenantService();

        var azureResolver =
            new ComplianceAzureConnectionTenantService();

        foreach (var source in value.Sources)
        {
            if (
                !source.ConnectionId.HasValue &&
                !source.ConnectionVersionId.HasValue)
            {
                continue;
            }

            try
            {
                if (
                    string.Equals(
                        source.SourceKey,
                        ComplianceOperationsSourceKeys
                            .Defender,
                        StringComparison.Ordinal))
                {
                    _ =
                        await defenderResolver.ResolveAsync(
                            db,
                            targetOrganizationId,
                            source.ConnectionId!.Value,
                            source.ConnectionVersionId!.Value,
                            cancellationToken);
                }
                else if (
                    string.Equals(
                        source.SourceKey,
                        ComplianceOperationsSourceKeys
                            .Azure,
                        StringComparison.Ordinal))
                {
                    _ =
                        await azureResolver.ResolveAsync(
                            db,
                            targetOrganizationId,
                            source.ConnectionId!.Value,
                            source.ConnectionVersionId!.Value,
                            cancellationToken);
                }
                else
                {
                    _ =
                        await microsoftResolver.ResolveAsync(
                            db,
                            targetOrganizationId,
                            source.ConnectionId!.Value,
                            source.ConnectionVersionId!.Value,
                            cancellationToken);
                }
            }
            catch (ComplianceMicrosoftRuntimeException exception) when (exception.StatusCode != 503)
            {
                throw new
                    ComplianceOperationsSettingsTenantReferenceException(
                        "compliance.settings.data_sources.connection_invalid",
                        $"Data Source '{source.SourceKey}' references a connection that is not an executable current connection for the target Organization. {exception.Message}");
            }
        }
    }

    private static T Deserialize<T>(
        string json)
        where T : class
    {
        try
        {
            return JsonSerializer.Deserialize<T>(
                       json,
                       ComplianceOperationsSettingsDefaults
                           .JsonOptions)
                   ??
                   throw new
                       ComplianceOperationsSettingsTenantReferenceException(
                           "compliance.settings.reference_configuration_invalid",
                           "Normalized Compliance Operations settings could not be resolved for reference validation.");
        }
        catch (JsonException)
        {
            throw new
                ComplianceOperationsSettingsTenantReferenceException(
                    "compliance.settings.reference_configuration_invalid",
                    "Normalized Compliance Operations settings could not be resolved for reference validation.");
        }
    }
}