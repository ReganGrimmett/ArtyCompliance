using System.Collections.Frozen;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Application.ComplianceOperations;

public static class ComplianceOperationsSettingsSectionKeys
{
    public const string Responsibilities = "responsibilities";
    public const string ReviewSchedules = "review-schedules";
    public const string ReviewTemplates = "review-templates";
    public const string AlertRules = "alert-rules";
    public const string DeviceCoverageRules = "device-coverage-rules";
    public const string InactivityRules = "inactivity-rules";
    public const string PrivilegeCatalog = "privilege-catalog";
    public const string ServiceAccountRules = "service-account-rules";
    public const string SoftwareRules = "software-rules";
    public const string Escalations = "escalations";
    public const string AssessmentIntegration = "assessment-integration";
    public const string DataSources = "data-sources";
}

public sealed record ComplianceOperationsSettingsSectionDefinition(
    string Key,
    string DisplayName,
    string ViewPermission,
    string ManagePermission);

public static class ComplianceOperationsSettingsCatalog
{
    public static IReadOnlyList<ComplianceOperationsSettingsSectionDefinition>
        Definitions { get; } =
        Array.AsReadOnly(
            new[]
            {
                new ComplianceOperationsSettingsSectionDefinition(
                    ComplianceOperationsSettingsSectionKeys.Responsibilities,
                    "Responsibilities",
                    P.SettingsResponsibilities.View,
                    P.SettingsResponsibilities.Manage),

                new ComplianceOperationsSettingsSectionDefinition(
                    ComplianceOperationsSettingsSectionKeys.ReviewSchedules,
                    "Review Schedules",
                    P.SettingsReviewSchedules.View,
                    P.SettingsReviewSchedules.Manage),

                new ComplianceOperationsSettingsSectionDefinition(
                    ComplianceOperationsSettingsSectionKeys.ReviewTemplates,
                    "Review Templates",
                    P.SettingsReviewTemplates.View,
                    P.SettingsReviewTemplates.Manage),

                new ComplianceOperationsSettingsSectionDefinition(
                    ComplianceOperationsSettingsSectionKeys.AlertRules,
                    "Alert Rules",
                    P.SettingsAlertRules.View,
                    P.SettingsAlertRules.Manage),

                new ComplianceOperationsSettingsSectionDefinition(
                    ComplianceOperationsSettingsSectionKeys.DeviceCoverageRules,
                    "Device Coverage Rules",
                    P.SettingsDeviceCoverageRules.View,
                    P.SettingsDeviceCoverageRules.Manage),

                new ComplianceOperationsSettingsSectionDefinition(
                    ComplianceOperationsSettingsSectionKeys.InactivityRules,
                    "Inactivity Rules",
                    P.SettingsInactivityRules.View,
                    P.SettingsInactivityRules.Manage),

                new ComplianceOperationsSettingsSectionDefinition(
                    ComplianceOperationsSettingsSectionKeys.PrivilegeCatalog,
                    "Privilege Catalog",
                    P.SettingsPrivilegeCatalog.View,
                    P.SettingsPrivilegeCatalog.Manage),

                new ComplianceOperationsSettingsSectionDefinition(
                    ComplianceOperationsSettingsSectionKeys.ServiceAccountRules,
                    "Service Account Rules",
                    P.SettingsServiceAccountRules.View,
                    P.SettingsServiceAccountRules.Manage),

                new ComplianceOperationsSettingsSectionDefinition(
                    ComplianceOperationsSettingsSectionKeys.SoftwareRules,
                    "Software Rules",
                    P.SettingsSoftwareRules.View,
                    P.SettingsSoftwareRules.Manage),

                new ComplianceOperationsSettingsSectionDefinition(
                    ComplianceOperationsSettingsSectionKeys.Escalations,
                    "Escalations",
                    P.SettingsEscalations.View,
                    P.SettingsEscalations.Manage),

                new ComplianceOperationsSettingsSectionDefinition(
                    ComplianceOperationsSettingsSectionKeys.AssessmentIntegration,
                    "Assessment Integration",
                    P.SettingsAssessmentIntegration.View,
                    P.SettingsAssessmentIntegration.Manage),

                new ComplianceOperationsSettingsSectionDefinition(
                    ComplianceOperationsSettingsSectionKeys.DataSources,
                    "Data Sources",
                    P.SettingsDataSources.View,
                    P.SettingsDataSources.Manage)
            });

    private static readonly FrozenDictionary<
        string,
        ComplianceOperationsSettingsSectionDefinition> ByKey =
        Definitions.ToFrozenDictionary(
            value => value.Key,
            StringComparer.Ordinal);

    public static ComplianceOperationsSettingsSectionDefinition? Find(
        string? key) =>
        key is not null &&
        ByKey.TryGetValue(key, out var definition)
            ? definition
            : null;

    public static bool IsDefined(string? key) =>
        Find(key) is not null;
}