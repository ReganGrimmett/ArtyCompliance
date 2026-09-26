using System;
using System.IO;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsSettingsRuntimeConsumerContractTests
{
    private static readonly string Root =
        FindRepositoryRoot();

    private static readonly string ChangeReview =
        Read(
            "apps",
            "arty-api",
            "Data",
            "Tenant",
            "ComplianceOperations",
            "ComplianceOperationsChangeReviewMaterializationService.cs");

    private static readonly string ScheduledDefinitionSync =
        Read(
            "apps",
            "arty-api",
            "Data",
            "Tenant",
            "ComplianceOperations",
            "ComplianceOperationsScheduledReviewDefinitionSynchronizationService.cs");

    private static readonly string ScheduledMaterialization =
        Read(
            "apps",
            "arty-api",
            "Data",
            "Tenant",
            "ComplianceOperations",
            "ComplianceOperationsScheduledReviewMaterializationService.cs");

    private static readonly string DeviceCoverage =
        Read(
            "apps",
            "arty-api",
            "Data",
            "Tenant",
            "ComplianceOperations",
            "ComplianceOperationsDeviceCoverageAutomationService.cs");

    private static readonly string DeviceInactivity =
        Read(
            "apps",
            "arty-api",
            "Data",
            "Tenant",
            "ComplianceOperations",
            "ComplianceOperationsDeviceInactivityAutomationService.cs");

    private static readonly string RemainingInventory =
        Read(
            "apps",
            "arty-api",
            "Data",
            "Tenant",
            "ComplianceOperations",
            "ComplianceOperationsInventoryIngestionTenantService.RemainingProjections.cs");

    private static readonly string ServiceAccountInventory =
        Read(
            "apps",
            "arty-api",
            "Data",
            "Tenant",
            "ComplianceOperations",
            "ComplianceOperationsInventoryIngestionTenantService.ServiceAccounts.cs");

    private static readonly string UnauthorizedSoftware =
        Read(
            "apps",
            "arty-api",
            "Data",
            "Tenant",
            "ComplianceOperations",
            "ComplianceOperationsUnauthorizedSoftwareAutomationService.cs");

    private static readonly string SoftwareGovernance =
        Read(
            "apps",
            "arty-api",
            "Data",
            "Tenant",
            "ComplianceOperations",
            "ComplianceOperationsSoftwareGovernanceService.cs");

    private static readonly string SourceOperations =
        Read(
            "apps",
            "arty-api",
            "Services",
            "ComplianceOperations",
            "ComplianceOperationsSourceOperationsTenantService.cs");

    private static readonly string Schemas =
        Read(
            "apps",
            "arty-api",
            "Data",
            "Tenant",
            "ComplianceOperations",
            "ComplianceOperationsSettingsSchemas.cs");

    [Fact]
    public void Responsibilities_and_alert_rules_drive_change_review_materialization()
    {
        AssertConsumer(
            ChangeReview,
            "ComplianceAlertRulesConfiguration",
            "ComplianceResponsibilitiesConfiguration",
            ".AlertRules",
            ".Responsibilities",
            "IsAlertEnabled(",
            "SelectRecipients(");
    }

    [Fact]
    public void Review_schedules_and_templates_drive_scheduled_definition_synchronization()
    {
        AssertConsumer(
            ScheduledDefinitionSync,
            "ComplianceReviewSchedulesConfiguration",
            "ComplianceReviewTemplatesConfiguration",
            ".ReviewSchedules",
            ".ReviewTemplates",
            "ReviewTemplateId",
            "RecurrenceRule");
    }

    [Fact]
    public void Responsibilities_and_escalations_drive_scheduled_review_materialization()
    {
        AssertConsumer(
            ScheduledMaterialization,
            "ComplianceResponsibilitiesConfiguration",
            "ComplianceEscalationsConfiguration",
            ".Responsibilities",
            ".Escalations",
            "ReminderDaysBeforeDue",
            "EscalateDaysPastDue");
    }

    [Fact]
    public void Device_coverage_and_inactivity_rules_drive_device_automation()
    {
        AssertConsumer(
            DeviceCoverage,
            "ComplianceDeviceCoverageRulesConfiguration",
            ".DeviceCoverageRules",
            "RequiredSourceKeys");

        AssertConsumer(
            DeviceInactivity,
            "ComplianceInactivityRulesConfiguration",
            ".InactivityRules",
            "DeviceInactiveDays",
            "ExcludedCanonicalDeviceIds");
    }

    [Fact]
    public void Privilege_catalog_drives_privileged_inventory_projection()
    {
        AssertConsumer(
            RemainingInventory,
            "CompliancePrivilegeCatalogConfiguration",
            ".PrivilegeCatalog",
            "StableRoleKey",
            "IsEnabled");
    }

    [Fact]
    public void Service_account_rules_drive_detection_and_inventory_projection()
    {
        AssertConsumer(
            ServiceAccountInventory,
            "ComplianceServiceAccountRulesConfiguration",
            ".ServiceAccountRules",
            "LoadCurrentServiceAccountRulesAsync(");
    }

    [Fact]
    public void Software_rules_drive_product_intake_and_governance_runtime()
    {
        AssertConsumer(
            RemainingInventory,
            "ComplianceSoftwareRulesConfiguration",
            ".SoftwareRules",
            "ReviewNewProducts",
            "ResolveNewSoftwareProductGovernanceStatusAsync(",
            ".ReviewRequired",
            ".Authorized");

        AssertConsumer(
            UnauthorizedSoftware,
            "ComplianceSoftwareRulesConfiguration",
            ".SoftwareRules",
            "VersionLevelApprovalEnabled");

        AssertConsumer(
            SoftwareGovernance,
            "ComplianceSoftwareRulesConfiguration",
            ".SoftwareRules",
            "AllowExceptions",
            "VersionLevelApprovalEnabled");
    }

    [Fact]
    public void Data_source_settings_drive_source_health_and_reconciliation_runtime()
    {
        AssertConsumer(
            SourceOperations,
            "ComplianceDataSourcesConfiguration",
            ".DataSources",
            "ReconciliationEveryHours",
            "StaleAfterHours",
            "ConnectionVersionId");
    }

    [Fact]
    public void Assessment_integration_is_intentionally_manual_only()
    {
        Assert.Contains(
            "ComplianceAssessmentIntegrationConfiguration",
            Schemas,
            StringComparison.Ordinal);

        Assert.Contains(
            "NormalizeAssessmentIntegration(",
            Schemas,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"Manual\"",
            Schemas,
            StringComparison.Ordinal);

        Assert.Contains(
            "compliance.settings.assessment_integration.mode_invalid",
            Schemas,
            StringComparison.Ordinal);

        Assert.Contains(
            "Assessment Integration is Manual in the current Compliance Operations scope.",
            Schemas,
            StringComparison.Ordinal);
    }

    private static void AssertConsumer(
        string source,
        params string[] markers)
    {
        foreach (var marker in markers)
        {
            Assert.Contains(
                marker,
                source,
                StringComparison.Ordinal);
        }
    }

    private static string Read(
        params string[] segments) =>
        File.ReadAllText(
            Path.Combine(
                new[]
                {
                    Root
                }
                .Concat(
                    segments)
                .ToArray()));

    private static string FindRepositoryRoot()
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "apps")) &&
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "tests")))
            {
                return directory.FullName;
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "Repository root could not be resolved.");
    }
}
