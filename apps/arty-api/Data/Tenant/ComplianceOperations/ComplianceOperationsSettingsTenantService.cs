using System.Text.Json;
using Arty.Contracts.ComplianceOperations;
using Microsoft.EntityFrameworkCore;

using Arty.Application.ComplianceOperations;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public sealed class ComplianceOperationsSettingsTenantConcurrencyException
    : Exception
{
    public ComplianceOperationsSettingsTenantConcurrencyException(
        string message,
        Exception? innerException = null)
        : base(message, innerException)
    {
    }
}

public sealed class ComplianceOperationsSettingsTenantPersistenceException
    : Exception
{
    public ComplianceOperationsSettingsTenantPersistenceException(
        string message,
        Exception? innerException = null)
        : base(message, innerException)
    {
    }
}

public sealed class ComplianceOperationsSettingsTenantService
{
    private readonly TenantDbContext _db;

    public ComplianceOperationsSettingsTenantService(
        TenantDbContext db)
    {
        _db =
            db ??
            throw new ArgumentNullException(
                nameof(db));
    }

    public async Task<ComplianceOperationsSettingsSectionResponse>
        GetSectionAsync(
            Guid targetOrganizationId,
            string sectionKey,
            string displayName,
            CancellationToken cancellationToken = default)
    {
        EnsureTarget(targetOrganizationId);

        var value =
            await _db
                .Set<ComplianceOperationsSettingsSection>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.TargetOrganizationId ==
                            targetOrganizationId &&
                        x.SectionKey ==
                            sectionKey,
                    cancellationToken);

        return value is null
            ? DefaultResponse(
                targetOrganizationId,
                sectionKey,
                displayName)
            : Project(
                value,
                displayName);
    }

    public async Task<ComplianceOperationsSettingsSectionResponse>
        SaveSectionAsync(
            Guid targetOrganizationId,
            string sectionKey,
            string displayName,
            string normalizedConfigurationJson,
            Guid? expectedConcurrencyToken,
            ComplianceOperationsSettingsActor actor,
            CancellationToken cancellationToken = default)
    {
        EnsureTarget(targetOrganizationId);
        ValidateActor(actor);

        var current =
            await _db
                .Set<ComplianceOperationsSettingsSection>()
                .SingleOrDefaultAsync(
                    x =>
                        x.TargetOrganizationId ==
                            targetOrganizationId &&
                        x.SectionKey ==
                            sectionKey,
                    cancellationToken);

        var defaultJson =
            ComplianceOperationsSettingsDefaults
                .GetConfigurationJson(
                    sectionKey);

        if (current is null)
        {
            if (expectedConcurrencyToken.HasValue)
            {
                throw new
                    ComplianceOperationsSettingsTenantConcurrencyException(
                        "Compliance Operations settings do not yet have a persisted version. Reload before retrying.");
            }

            if (
                string.Equals(
                    normalizedConfigurationJson,
                    defaultJson,
                    StringComparison.Ordinal)
            )
            {
                return DefaultResponse(
                    targetOrganizationId,
                    sectionKey,
                    displayName);
            }

            var now =
                DateTime.UtcNow;

            current =
                new ComplianceOperationsSettingsSection
                {
                    TargetOrganizationId =
                        targetOrganizationId,

                    SectionKey =
                        sectionKey,

                    SchemaVersion =
                        1,

                    ConfigurationJson =
                        normalizedConfigurationJson,

                    Version =
                        1,

                    CreatedByUserId =
                        actor.UserId,

                    CreatedAtUtc =
                        now,

                    UpdatedByUserId =
                        actor.UserId,

                    UpdatedAtUtc =
                        now,

                    ConcurrencyToken =
                        Guid.NewGuid()
                };

            _db.Set<ComplianceOperationsSettingsSection>()
                .Add(current);

            AddAudit(
                current,
                "compliance.settings.created",
                defaultJson,
                normalizedConfigurationJson,
                actor,
                now);

            AddSettingsChangedEvent(
                current,
                ComplianceOperationsSettingsChangeKinds.Created,
                defaultJson,
                normalizedConfigurationJson,
                actor,
                now);

            await ReevaluateDeviceCoverageBeforeSettingsPersistenceAsync(
                targetOrganizationId,
                sectionKey,
                normalizedConfigurationJson,
                now,
                cancellationToken);

            await ReevaluateDeviceInactivityBeforeSettingsPersistenceAsync(
                targetOrganizationId,
                sectionKey,
                normalizedConfigurationJson,
                now,
                cancellationToken);

            await ReevaluateUnauthorizedSoftwareBeforeSettingsPersistenceAsync(
                targetOrganizationId,
                sectionKey,
                normalizedConfigurationJson,
                now,
                cancellationToken);

            await ReevaluateServiceAccountsBeforeSettingsPersistenceAsync(
                targetOrganizationId,
                sectionKey,
                normalizedConfigurationJson,
                now,
                cancellationToken);

            await SaveAsync(
                cancellationToken);

            return Project(
                current,
                displayName);
        }

        if (
            !expectedConcurrencyToken.HasValue ||
            expectedConcurrencyToken.Value ==
                Guid.Empty ||
            current.ConcurrencyToken !=
                expectedConcurrencyToken.Value
        )
        {
            throw new
                ComplianceOperationsSettingsTenantConcurrencyException(
                    "Compliance Operations settings changed since they were loaded. Reload before retrying.");
        }

        if (
            ConfigurationJsonSemanticallyEquals(
                sectionKey,
                current.ConfigurationJson,
                normalizedConfigurationJson)
        )
        {
            return Project(
                current,
                displayName);
        }

        var before =
            current.ConfigurationJson;

        var updatedAtUtc =
            DateTime.UtcNow;

        current.ConfigurationJson =
            normalizedConfigurationJson;

        current.Version =
            checked(
                current.Version + 1);

        current.UpdatedByUserId =
            actor.UserId;

        current.UpdatedAtUtc =
            updatedAtUtc;

        current.ConcurrencyToken =
            Guid.NewGuid();

        AddAudit(
            current,
            "compliance.settings.updated",
            before,
            normalizedConfigurationJson,
            actor,
            updatedAtUtc);

        AddSettingsChangedEvent(
            current,
            ComplianceOperationsSettingsChangeKinds.Updated,
            before,
            normalizedConfigurationJson,
            actor,
            updatedAtUtc);

        await ReevaluateDeviceCoverageBeforeSettingsPersistenceAsync(
            targetOrganizationId,
            sectionKey,
            normalizedConfigurationJson,
            updatedAtUtc,
            cancellationToken);

        await ReevaluateDeviceInactivityBeforeSettingsPersistenceAsync(
            targetOrganizationId,
            sectionKey,
            normalizedConfigurationJson,
            updatedAtUtc,
            cancellationToken);

        await ReevaluateUnauthorizedSoftwareBeforeSettingsPersistenceAsync(
            targetOrganizationId,
            sectionKey,
            normalizedConfigurationJson,
            updatedAtUtc,
            cancellationToken);

        await ReevaluateServiceAccountsBeforeSettingsPersistenceAsync(
            targetOrganizationId,
            sectionKey,
            normalizedConfigurationJson,
            updatedAtUtc,
            cancellationToken);

        await SaveAsync(
            cancellationToken);

        return Project(
            current,
            displayName);
    }

    private static bool ConfigurationJsonSemanticallyEquals(
        string sectionKey,
        string persistedJson,
        string normalizedJson)
    {
        using var persistedDocument =
            JsonDocument.Parse(
                persistedJson);

        using var normalizedDocument =
            JsonDocument.Parse(
                normalizedJson);

        // Adding the default banner policy to an older Alert Rules document
        // must not create a synthetic settings update, event or audit entry.
        if (
            string.Equals(sectionKey, ComplianceOperationsSettingsSectionKeys.AlertRules,
                StringComparison.Ordinal) &&
            persistedDocument.RootElement.ValueKind == JsonValueKind.Object &&
            normalizedDocument.RootElement.ValueKind == JsonValueKind.Object &&
            !persistedDocument.RootElement.TryGetProperty("pendingChangeBannerScope", out _) &&
            normalizedDocument.RootElement.TryGetProperty("pendingChangeBannerScope", out var nextScope) &&
            nextScope.ValueKind == JsonValueKind.String &&
            string.Equals(nextScope.GetString(), CompliancePendingChangeBannerScopes.Workspace,
                StringComparison.Ordinal))
        {
            var compatible = System.Text.Json.Nodes.JsonNode.Parse(normalizedJson)!.AsObject();
            compatible.Remove("pendingChangeBannerScope");
            using var compatibleDocument = JsonDocument.Parse(compatible.ToJsonString());
            return JsonElement.DeepEquals(
                persistedDocument.RootElement, compatibleDocument.RootElement);
        }

        return JsonElement.DeepEquals(
            persistedDocument.RootElement,
            normalizedDocument.RootElement);
    }
    private void AddAudit(
        ComplianceOperationsSettingsSection section,
        string eventType,
        string beforeJson,
        string afterJson,
        ComplianceOperationsSettingsActor actor,
        DateTime occurredAtUtc)
    {
        _db.Set<ComplianceOperationsSettingsAuditEvent>()
            .Add(
                new ComplianceOperationsSettingsAuditEvent
                {
                    TargetOrganizationId =
                        section.TargetOrganizationId,

                    SectionKey =
                        section.SectionKey,

                    EventType =
                        eventType,

                    Version =
                        section.Version,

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

                    BeforeJson =
                        beforeJson,

                    AfterJson =
                        afterJson,

                    OccurredAtUtc =
                        occurredAtUtc
                });
    }

    private void AddSettingsChangedEvent(
        ComplianceOperationsSettingsSection section,
        string changeKind,
        string beforeJson,
        string afterJson,
        ComplianceOperationsSettingsActor actor,
        DateTime occurredAtUtc)
    {
        _db.Set<ComplianceOperationsSettingsChangedEvent>()
            .Add(
                new ComplianceOperationsSettingsChangedEvent
                {
                    EventName =
                        ComplianceOperationsSettingsEventNames
                            .SettingsChanged,

                    EventSchemaVersion =
                        1,

                    TargetOrganizationId =
                        section.TargetOrganizationId,

                    SectionKey =
                        section.SectionKey,

                    SettingsVersion =
                        section.Version,

                    ChangeKind =
                        changeKind,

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

                    BeforeJson =
                        beforeJson,

                    AfterJson =
                        afterJson,

                    OccurredAtUtc =
                        occurredAtUtc
                });
    }

    // STEP240GDB_DEVICE_INACTIVITY_SETTINGS_REEVALUATION
    private async Task
        ReevaluateDeviceInactivityBeforeSettingsPersistenceAsync(
            Guid targetOrganizationId,
            string sectionKey,
            string normalizedConfigurationJson,
            DateTime evaluatedAtUtc,
            CancellationToken cancellationToken)
    {
        var inactivityChanged =
            string.Equals(
                sectionKey,
                ComplianceOperationsSettingsSectionKeys
                    .InactivityRules,
                StringComparison.Ordinal);

        var responsibilitiesChanged =
            string.Equals(
                sectionKey,
                ComplianceOperationsSettingsSectionKeys
                    .Responsibilities,
                StringComparison.Ordinal);

        if (
            !inactivityChanged &&
            !responsibilitiesChanged)
        {
            return;
        }

        var automation =
            new ComplianceOperationsDeviceInactivityAutomationService();

        if (inactivityChanged)
        {
            var configuration =
                JsonSerializer.Deserialize<
                    ComplianceInactivityRulesConfiguration>(
                        normalizedConfigurationJson,
                        ComplianceOperationsSettingsDefaults
                            .JsonOptions)
                ??
                throw new
                    ComplianceOperationsSettingsTenantPersistenceException(
                        "Normalized Inactivity Rules could not be deserialized for Device inactivity reevaluation.");

            await automation
                .EvaluateTargetWithConfigurationAsync(
                    _db,
                    targetOrganizationId,
                    configuration,
                    evaluatedAtUtc,
                    cancellationToken);

            return;
        }

        var responsibilities =
            JsonSerializer.Deserialize<
                ComplianceResponsibilitiesConfiguration>(
                    normalizedConfigurationJson,
                    ComplianceOperationsSettingsDefaults
                        .JsonOptions)
            ??
            throw new
                ComplianceOperationsSettingsTenantPersistenceException(
                    "Normalized Responsibilities could not be deserialized for Device inactivity reassignment.");

        var inactivitySection =
            await GetSectionAsync(
                targetOrganizationId,
                ComplianceOperationsSettingsSectionKeys
                    .InactivityRules,
                "Inactivity Rules",
                cancellationToken);

        var inactivity =
            inactivitySection.Configuration
                .Deserialize<
                    ComplianceInactivityRulesConfiguration>(
                        ComplianceOperationsSettingsDefaults
                            .JsonOptions)
            ??
            throw new
                ComplianceOperationsSettingsTenantPersistenceException(
                    "Current Inactivity Rules could not be deserialized for Device responsibility reevaluation.");

        await automation
            .EvaluateTargetWithConfigurationAsync(
                _db,
                targetOrganizationId,
                inactivity,
                responsibilities,
                evaluatedAtUtc,
                cancellationToken);
    }
    // STEP240GGB_UNAUTHORIZED_SOFTWARE_SETTINGS_REEVALUATION
    private async Task
        ReevaluateUnauthorizedSoftwareBeforeSettingsPersistenceAsync(
            Guid targetOrganizationId,
            string sectionKey,
            string normalizedConfigurationJson,
            DateTime evaluatedAtUtc,
            CancellationToken cancellationToken)
    {
        var softwareRulesChanged =
            string.Equals(
                sectionKey,
                ComplianceOperationsSettingsSectionKeys
                    .SoftwareRules,
                StringComparison.Ordinal);

        var responsibilitiesChanged =
            string.Equals(
                sectionKey,
                ComplianceOperationsSettingsSectionKeys
                    .Responsibilities,
                StringComparison.Ordinal);

        if (
            !softwareRulesChanged &&
            !responsibilitiesChanged)
        {
            return;
        }

        var automation =
            new ComplianceOperationsUnauthorizedSoftwareAutomationService();

        if (softwareRulesChanged)
        {
            var nextSoftwareRules =
                JsonSerializer.Deserialize<
                    ComplianceSoftwareRulesConfiguration>(
                        normalizedConfigurationJson,
                        ComplianceOperationsSettingsDefaults
                            .JsonOptions)
                ??
                throw new
                    ComplianceOperationsSettingsTenantPersistenceException(
                        "Normalized Software Rules could not be deserialized for unauthorized Software reevaluation.");

            var responsibilitiesSection =
                await GetSectionAsync(
                    targetOrganizationId,
                    ComplianceOperationsSettingsSectionKeys
                        .Responsibilities,
                    "Responsibilities",
                    cancellationToken);

            var currentResponsibilities =
                responsibilitiesSection.Configuration
                    .Deserialize<
                        ComplianceResponsibilitiesConfiguration>(
                            ComplianceOperationsSettingsDefaults
                                .JsonOptions)
                ??
                throw new
                    ComplianceOperationsSettingsTenantPersistenceException(
                        "Current Responsibilities could not be deserialized for unauthorized Software reevaluation.");

            await automation
                .EvaluateTargetWithConfigurationAsync(
                    _db,
                    targetOrganizationId,
                    nextSoftwareRules,
                    currentResponsibilities,
                    evaluatedAtUtc,
                    cancellationToken);

            return;
        }

        var nextResponsibilities =
            JsonSerializer.Deserialize<
                ComplianceResponsibilitiesConfiguration>(
                    normalizedConfigurationJson,
                    ComplianceOperationsSettingsDefaults
                        .JsonOptions)
            ??
            throw new
                ComplianceOperationsSettingsTenantPersistenceException(
                    "Normalized Responsibilities could not be deserialized for unauthorized Software reassignment.");

        var softwareRulesSection =
            await GetSectionAsync(
                targetOrganizationId,
                ComplianceOperationsSettingsSectionKeys
                    .SoftwareRules,
                "Software Rules",
                cancellationToken);

        var currentSoftwareRules =
            softwareRulesSection.Configuration
                .Deserialize<
                    ComplianceSoftwareRulesConfiguration>(
                        ComplianceOperationsSettingsDefaults
                            .JsonOptions)
            ??
            throw new
                ComplianceOperationsSettingsTenantPersistenceException(
                    "Current Software Rules could not be deserialized for unauthorized Software reassignment.");

        await automation
            .EvaluateTargetWithConfigurationAsync(
                _db,
                targetOrganizationId,
                currentSoftwareRules,
                nextResponsibilities,
                evaluatedAtUtc,
                cancellationToken);
    }
    // STEP240GEF1_SERVICE_ACCOUNT_SETTINGS_REEVALUATION
    private async Task
        ReevaluateServiceAccountsBeforeSettingsPersistenceAsync(
            Guid targetOrganizationId,
            string sectionKey,
            string normalizedConfigurationJson,
            DateTime evaluatedAtUtc,
            CancellationToken cancellationToken)
    {
        if (
            !string.Equals(
                sectionKey,
                ComplianceOperationsSettingsSectionKeys
                    .ServiceAccountRules,
                StringComparison.Ordinal))
        {
            return;
        }

        var rules =
            JsonSerializer.Deserialize<
                ComplianceServiceAccountRulesConfiguration>(
                    normalizedConfigurationJson,
                    ComplianceOperationsSettingsDefaults
                        .JsonOptions)
            ??
            throw new
                ComplianceOperationsSettingsTenantPersistenceException(
                    "Normalized Service Account Rules could not be deserialized for detection reevaluation.");

        var evaluator =
            new ComplianceOperationsServiceAccountDetectionService();

        await evaluator.EvaluateTargetAsync(
            _db,
            targetOrganizationId,
            rules,
            evaluatedAtUtc,
            cancellationToken);
    }
    // STEP240GCHB_DEVICE_COVERAGE_SETTINGS_REEVALUATION
    private async Task
        ReevaluateDeviceCoverageBeforeSettingsPersistenceAsync(
            Guid targetOrganizationId,
            string sectionKey,
            string normalizedConfigurationJson,
            DateTime evaluatedAtUtc,
            CancellationToken cancellationToken)
    {
        if (
            !string.Equals(
                sectionKey,
                ComplianceOperationsSettingsSectionKeys
                    .DeviceCoverageRules,
                StringComparison.Ordinal))
        {
            return;
        }

        var configuration =
            JsonSerializer.Deserialize<
                ComplianceDeviceCoverageRulesConfiguration>(
                    normalizedConfigurationJson,
                    ComplianceOperationsSettingsDefaults
                        .JsonOptions)
            ??
            throw new
                ComplianceOperationsSettingsTenantPersistenceException(
                    "Normalized Device Coverage Rules could not be deserialized for coverage reevaluation.");

        var automation =
            new ComplianceOperationsDeviceCoverageAutomationService();

        await automation
            .EvaluateTargetWithRequiredSourcesAsync(
                _db,
                targetOrganizationId,
                configuration.RequiredSourceKeys,
                evaluatedAtUtc,
                cancellationToken);
    }
    private async Task SaveAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            await _db.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new
                ComplianceOperationsSettingsTenantConcurrencyException(
                    "Compliance Operations settings changed during the operation.",
                    exception);
        }
        catch (DbUpdateException exception)
        {
            throw new
                ComplianceOperationsSettingsTenantPersistenceException(
                    "Compliance Operations settings could not be persisted safely.",
                    exception);
        }
    }

    private static ComplianceOperationsSettingsSectionResponse
        DefaultResponse(
            Guid targetOrganizationId,
            string sectionKey,
            string displayName)
    {
        _ = targetOrganizationId;

        return new(
            sectionKey,
            displayName,
            1,
            true,
            0,
            null,
            ComplianceOperationsSettingsDefaults
                .GetConfiguration(
                    sectionKey),
            null,
            null);
    }

    private static ComplianceOperationsSettingsSectionResponse
        Project(
            ComplianceOperationsSettingsSection value,
            string displayName)
    {
        using var document =
            JsonDocument.Parse(
                value.ConfigurationJson);

        return new(
            value.SectionKey,
            displayName,
            value.SchemaVersion,
            false,
            value.Version,
            value.ConcurrencyToken,
            document.RootElement.Clone(),
            value.UpdatedAtUtc,
            value.UpdatedByUserId);
    }

    private static void EnsureTarget(
        Guid targetOrganizationId)
    {
        if (targetOrganizationId == Guid.Empty)
        {
            throw new ArgumentException(
                "A valid target Organization is required.",
                nameof(targetOrganizationId));
        }
    }

    private static void ValidateActor(
        ComplianceOperationsSettingsActor actor)
    {
        ArgumentNullException.ThrowIfNull(
            actor);

        if (
            actor.UserId == Guid.Empty ||
            actor.ActorOrganizationId == Guid.Empty ||
            string.IsNullOrWhiteSpace(
                actor.AccessPath)
        )
        {
            throw new ArgumentException(
                "Compliance Operations settings require a fully attributed actor context.",
                nameof(actor));
        }

        if (
            string.Equals(
                actor.AccessPath,
                "ExternalGrant",
                StringComparison.Ordinal)
        )
        {
            throw new UnauthorizedAccessException(
                "External grants cannot manage Compliance Operations settings.");
        }
    }
}
