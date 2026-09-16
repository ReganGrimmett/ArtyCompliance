using System.Text.Json;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Xunit;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceOperationsSettingsFoundationTests
{
    [Fact]
    public void CatalogContainsTwelveSections()
    {
        Assert.Equal(
            12,
            ComplianceOperationsSettingsCatalog.Definitions.Count);
    }

    [Fact]
    public void CatalogKeysAreUnique()
    {
        Assert.Equal(
            ComplianceOperationsSettingsCatalog.Definitions.Count,
            ComplianceOperationsSettingsCatalog.Definitions
                .Select(x => x.Key)
                .Distinct(StringComparer.Ordinal)
                .Count());
    }

    [Fact]
    public void DefaultsExistForEverySection()
    {
        foreach (
            var definition
            in ComplianceOperationsSettingsCatalog.Definitions)
        {
            var value =
                ComplianceOperationsSettingsDefaults
                    .GetConfiguration(
                        definition.Key);

            Assert.Equal(
                JsonValueKind.Object,
                value.ValueKind);

            _ =
                ComplianceOperationsSettingsSchema.Normalize(
                    definition.Key,
                    value);
        }
    }

    [Fact]
    public void AlertDefaultsEnableEverySupportedType()
    {
        var value =
            ComplianceOperationsSettingsDefaults
                .GetConfiguration(
                    ComplianceOperationsSettingsSectionKeys.AlertRules)
                .Deserialize<ComplianceAlertRulesConfiguration>(
                    ComplianceOperationsSettingsDefaults.JsonOptions)!;

        Assert.Equal(
            ComplianceOperationsSettingsDefaults
                .SupportedChangeTypes.Count,
            value.Rules.Count);

        Assert.All(
            value.Rules,
            rule =>
                Assert.True(
                    rule.IsEnabled));
    }

    [Fact]
    public void FirmwareIsNotAlertable()
    {
        Assert.DoesNotContain(
            ComplianceOperationsSettingsDefaults.SupportedChangeTypes,
            value =>
                value.Contains(
                    "firmware",
                    StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void DeviceCoverageDefaultsToIntuneAndDefender()
    {
        var value =
            ComplianceOperationsSettingsDefaults
                .GetConfiguration(
                    ComplianceOperationsSettingsSectionKeys.DeviceCoverageRules)
                .Deserialize<ComplianceDeviceCoverageRulesConfiguration>(
                    ComplianceOperationsSettingsDefaults.JsonOptions)!;

        Assert.Equal(
            new[]
            {
                "Intune",
                "Defender"
            },
            value.RequiredSourceKeys);
    }

    [Fact]
    public void AssessmentIntegrationDefaultsToManual()
    {
        var value =
            ComplianceOperationsSettingsDefaults
                .GetConfiguration(
                    ComplianceOperationsSettingsSectionKeys.AssessmentIntegration)
                .Deserialize<ComplianceAssessmentIntegrationConfiguration>(
                    ComplianceOperationsSettingsDefaults.JsonOptions)!;

        Assert.Equal(
            "Manual",
            value.Mode);
    }

    [Fact]
    public void DataSourceDefaultsContainAllCanonicalSources()
    {
        var value =
            ComplianceOperationsSettingsDefaults
                .GetConfiguration(
                    ComplianceOperationsSettingsSectionKeys.DataSources)
                .Deserialize<ComplianceDataSourcesConfiguration>(
                    ComplianceOperationsSettingsDefaults.JsonOptions)!;

        Assert.Equal(
            ComplianceOperationsSettingsDefaults.SourceKeys
                .OrderBy(x => x),
            value.Sources
                .Select(x => x.SourceKey)
                .OrderBy(x => x));
    }

    [Fact]
    public void ResponsibilitiesDefaultsContainEveryOperationalArea()
    {
        var value =
            ComplianceOperationsSettingsDefaults
                .GetConfiguration(
                    ComplianceOperationsSettingsSectionKeys.Responsibilities)
                .Deserialize<ComplianceResponsibilitiesConfiguration>(
                    ComplianceOperationsSettingsDefaults.JsonOptions)!;

        Assert.Equal(
            ComplianceOperationsSettingsDefaults.OperationalAreas,
            value.Areas.Select(x => x.OperationalArea));
    }

    [Fact]
    public void PrivilegeCatalogDoesNotContainRiskScore()
    {
        var json =
            ComplianceOperationsSettingsDefaults
                .GetConfiguration(
                    ComplianceOperationsSettingsSectionKeys.PrivilegeCatalog)
                .GetRawText();

        Assert.DoesNotContain(
            "riskScore",
            json,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void UnknownSectionIsRejected()
    {
        var value =
            JsonSerializer.SerializeToElement(
                new { });

        Assert.Throws<
            ComplianceOperationsSettingsValidationException>(
                () =>
                    ComplianceOperationsSettingsSchema.Normalize(
                        "unknown",
                        value));
    }

    [Fact]
    public void AutomaticAssessmentIntegrationIsRejected()
    {
        var value =
            JsonSerializer.SerializeToElement(
                new ComplianceAssessmentIntegrationConfiguration
                {
                    Mode = "Automatic"
                },
                ComplianceOperationsSettingsDefaults.JsonOptions);

        Assert.Throws<
            ComplianceOperationsSettingsValidationException>(
                () =>
                    ComplianceOperationsSettingsSchema.Normalize(
                        ComplianceOperationsSettingsSectionKeys.AssessmentIntegration,
                        value));
    }

    [Fact]
    public void InvalidServiceAccountThresholdIsRejected()
    {
        var value =
            JsonSerializer.SerializeToElement(
                new ComplianceServiceAccountRulesConfiguration
                {
                    EnabledSignalKeys =
                    [
                        "name-pattern"
                    ],
                    CandidateThreshold = 2
                },
                ComplianceOperationsSettingsDefaults.JsonOptions);

        Assert.Throws<
            ComplianceOperationsSettingsValidationException>(
                () =>
                    ComplianceOperationsSettingsSchema.Normalize(
                        ComplianceOperationsSettingsSectionKeys.ServiceAccountRules,
                        value));
    }

    [Fact]
    public void DuplicateAlertChangeTypeIsRejected()
    {
        var defaults =
            ComplianceOperationsSettingsDefaults
                .GetConfiguration(
                    ComplianceOperationsSettingsSectionKeys.AlertRules)
                .Deserialize<ComplianceAlertRulesConfiguration>(
                    ComplianceOperationsSettingsDefaults.JsonOptions)!;

        defaults.Rules.Add(
            new ComplianceAlertRuleDefinition
            {
                ChangeType =
                    defaults.Rules[0].ChangeType,
                IsEnabled = true
            });

        var value =
            JsonSerializer.SerializeToElement(
                defaults,
                ComplianceOperationsSettingsDefaults.JsonOptions);

        Assert.Throws<
            ComplianceOperationsSettingsValidationException>(
                () =>
                    ComplianceOperationsSettingsSchema.Normalize(
                        ComplianceOperationsSettingsSectionKeys.AlertRules,
                        value));
    }

    [Fact]
    public void UnknownDataSourceIsRejected()
    {
        var defaults =
            ComplianceOperationsSettingsDefaults
                .GetConfiguration(
                    ComplianceOperationsSettingsSectionKeys.DataSources)
                .Deserialize<ComplianceDataSourcesConfiguration>(
                    ComplianceOperationsSettingsDefaults.JsonOptions)!;

        defaults.Sources[0].SourceKey =
            "UnknownSource";

        var value =
            JsonSerializer.SerializeToElement(
                defaults,
                ComplianceOperationsSettingsDefaults.JsonOptions);

        Assert.Throws<
            ComplianceOperationsSettingsValidationException>(
                () =>
                    ComplianceOperationsSettingsSchema.Normalize(
                        ComplianceOperationsSettingsSectionKeys.DataSources,
                        value));
    }

    [Fact]
    public void WeeklyReviewScheduleIsAccepted()
    {
        var value =
            JsonSerializer.SerializeToElement(
                new ComplianceReviewSchedulesConfiguration
                {
                    Schedules =
                    [
                        new()
                        {
                            Id = Guid.NewGuid(),
                            Name = "Weekly User Review",
                            ScopeKey = "Users",
                            ResponsibilityArea = "Users",
                            RecurrenceRule = "FREQ=WEEKLY",
                            RecurrenceAnchorUtc =
                                new DateTime(
                                    2026,
                                    9,
                                    21,
                                    13,
                                    0,
                                    0,
                                    DateTimeKind.Utc),
                            TimeZoneId = "UTC",
                            DueAfterDays = 7,
                            ScopeFilterJson = "{}",
                            IsEnabled = true
                        }
                    ]
                },
                ComplianceOperationsSettingsDefaults.JsonOptions);

        var result =
            ComplianceOperationsSettingsSchema.Normalize(
                ComplianceOperationsSettingsSectionKeys.ReviewSchedules,
                value);

        Assert.False(
            string.IsNullOrWhiteSpace(
                result.ConfigurationJson));
    }

    [Fact]
    public void HourlyReviewScheduleIsRejected()
    {
        var value =
            JsonSerializer.SerializeToElement(
                new ComplianceReviewSchedulesConfiguration
                {
                    Schedules =
                    [
                        new()
                        {
                            Id = Guid.NewGuid(),
                            Name = "Hourly Review",
                            ScopeKey = "Users",
                            ResponsibilityArea = "Users",
                            RecurrenceRule = "FREQ=HOURLY",
                            RecurrenceAnchorUtc =
                                new DateTime(
                                    2026,
                                    9,
                                    21,
                                    13,
                                    0,
                                    0,
                                    DateTimeKind.Utc),
                            TimeZoneId = "UTC",
                            DueAfterDays = 7,
                            ScopeFilterJson = "{}",
                            IsEnabled = true
                        }
                    ]
                },
                ComplianceOperationsSettingsDefaults.JsonOptions);

        Assert.Throws<
            ComplianceOperationsSettingsValidationException>(
                () =>
                    ComplianceOperationsSettingsSchema.Normalize(
                        ComplianceOperationsSettingsSectionKeys.ReviewSchedules,
                        value));
    }

    [Fact]
    public void ResponsibilityPrincipalsAreExtractedForServerValidation()
    {
        var defaults =
            ComplianceOperationsSettingsDefaults
                .GetConfiguration(
                    ComplianceOperationsSettingsSectionKeys.Responsibilities)
                .Deserialize<ComplianceResponsibilitiesConfiguration>(
                    ComplianceOperationsSettingsDefaults.JsonOptions)!;

        var organizationId =
            Guid.NewGuid();

        var userId =
            Guid.NewGuid();

        var roleId =
            Guid.NewGuid();

        defaults.Areas[0].PrimaryReviewer =
            new ComplianceSettingsPrincipalReference
            {
                Kind = ComplianceSettingsPrincipalKinds.User,
                OrganizationId = organizationId,
                Id = userId
            };

        defaults.Areas[0].ReviewerRoles.Add(
            new ComplianceSettingsPrincipalReference
            {
                Kind = ComplianceSettingsPrincipalKinds.Role,
                OrganizationId = organizationId,
                Id = roleId
            });

        var value =
            JsonSerializer.SerializeToElement(
                defaults,
                ComplianceOperationsSettingsDefaults.JsonOptions);

        var result =
            ComplianceOperationsSettingsSchema.Normalize(
                ComplianceOperationsSettingsSectionKeys.Responsibilities,
                value);

        Assert.Equal(
            2,
            result.PrincipalReferences.Count);
    }

    [Fact]
    public void DeviceCoverageMayBeExplicitlyDisabled()
    {
        var value =
            JsonSerializer.SerializeToElement(
                new ComplianceDeviceCoverageRulesConfiguration
                {
                    RequiredSourceKeys = []
                },
                ComplianceOperationsSettingsDefaults.JsonOptions);

        var result =
            ComplianceOperationsSettingsSchema.Normalize(
                ComplianceOperationsSettingsSectionKeys.DeviceCoverageRules,
                value);

        Assert.False(
            string.IsNullOrWhiteSpace(
                result.ConfigurationJson));
    }

    [Fact]
    public void SoftwareVersionApprovalIsOffByDefault()
    {
        var value =
            ComplianceOperationsSettingsDefaults
                .GetConfiguration(
                    ComplianceOperationsSettingsSectionKeys.SoftwareRules)
                .Deserialize<ComplianceSoftwareRulesConfiguration>(
                    ComplianceOperationsSettingsDefaults.JsonOptions)!;

        Assert.False(
            value.VersionLevelApprovalEnabled);
    }

    [Fact]
    public void InactivityThresholdsAreNotInventedByDefault()
    {
        var value =
            ComplianceOperationsSettingsDefaults
                .GetConfiguration(
                    ComplianceOperationsSettingsSectionKeys.InactivityRules)
                .Deserialize<ComplianceInactivityRulesConfiguration>(
                    ComplianceOperationsSettingsDefaults.JsonOptions)!;

        Assert.Null(
            value.UserInactiveDays);

        Assert.Null(
            value.DeviceInactiveDays);
    }

    [Fact]
    public void EscalationTimingIsNotInventedByDefault()
    {
        var value =
            ComplianceOperationsSettingsDefaults
                .GetConfiguration(
                    ComplianceOperationsSettingsSectionKeys.Escalations)
                .Deserialize<ComplianceEscalationsConfiguration>(
                    ComplianceOperationsSettingsDefaults.JsonOptions)!;

        Assert.Empty(
            value.ReminderDaysBeforeDue);

        Assert.Null(
            value.EscalateDaysPastDue);
    }

    [Fact]
    public void ReviewTemplatesStartEmpty()
    {
        var value =
            ComplianceOperationsSettingsDefaults
                .GetConfiguration(
                    ComplianceOperationsSettingsSectionKeys.ReviewTemplates)
                .Deserialize<ComplianceReviewTemplatesConfiguration>(
                    ComplianceOperationsSettingsDefaults.JsonOptions)!;

        Assert.Empty(
            value.Templates);
    }

    [Fact]
    public void ReviewSchedulesStartEmpty()
    {
        var value =
            ComplianceOperationsSettingsDefaults
                .GetConfiguration(
                    ComplianceOperationsSettingsSectionKeys.ReviewSchedules)
                .Deserialize<ComplianceReviewSchedulesConfiguration>(
                    ComplianceOperationsSettingsDefaults.JsonOptions)!;

        Assert.Empty(
            value.Schedules);
    }

    [Fact]
    public void ReviewScheduleRequiresRecurrenceStartDate()
    {
        var value =
            JsonSerializer.SerializeToElement(
                new ComplianceReviewSchedulesConfiguration
                {
                    Schedules =
                    [
                        new()
                        {
                            Id = Guid.NewGuid(),
                            Name = "Missing Start",
                            ScopeKey = "Users",
                            ResponsibilityArea = "Users",
                            RecurrenceRule = "FREQ=WEEKLY",
                            TimeZoneId = "UTC",
                            DueAfterDays = 7,
                            ScopeFilterJson = "{}",
                            IsEnabled = true
                        }
                    ]
                },
                ComplianceOperationsSettingsDefaults.JsonOptions);

        Assert.Throws<
            ComplianceOperationsSettingsValidationException>(
                () =>
                    ComplianceOperationsSettingsSchema.Normalize(
                        ComplianceOperationsSettingsSectionKeys
                            .ReviewSchedules,
                        value));
    }

    [Fact]
    public void ReviewTemplateRequiresRecurrenceStartDate()
    {
        var value =
            JsonSerializer.SerializeToElement(
                new ComplianceReviewTemplatesConfiguration
                {
                    Templates =
                    [
                        new()
                        {
                            Id = Guid.NewGuid(),
                            Name = "Missing Start",
                            ScopeKey = "Users",
                            ResponsibilityArea = "Users",
                            RecurrenceRule = "FREQ=WEEKLY",
                            TimeZoneId = "UTC",
                            DueAfterDays = 7,
                            ScopeFilterJson = "{}",
                            ReminderOffsetsDays = [3],
                            IsEnabled = true
                        }
                    ]
                },
                ComplianceOperationsSettingsDefaults.JsonOptions);

        Assert.Throws<
            ComplianceOperationsSettingsValidationException>(
                () =>
                    ComplianceOperationsSettingsSchema.Normalize(
                        ComplianceOperationsSettingsSectionKeys
                            .ReviewTemplates,
                        value));
    }

    [Fact]
    public void ScheduledReviewDueAfterDaysCannotBeNegative()
    {
        var value =
            JsonSerializer.SerializeToElement(
                new ComplianceReviewSchedulesConfiguration
                {
                    Schedules =
                    [
                        new()
                        {
                            Id = Guid.NewGuid(),
                            Name = "Negative Due",
                            ScopeKey = "Users",
                            ResponsibilityArea = "Users",
                            RecurrenceRule = "FREQ=WEEKLY",
                            RecurrenceAnchorUtc =
                                DateTime.UtcNow,
                            TimeZoneId = "UTC",
                            DueAfterDays = -1,
                            ScopeFilterJson = "{}",
                            IsEnabled = true
                        }
                    ]
                },
                ComplianceOperationsSettingsDefaults.JsonOptions);

        Assert.Throws<
            ComplianceOperationsSettingsValidationException>(
                () =>
                    ComplianceOperationsSettingsSchema.Normalize(
                        ComplianceOperationsSettingsSectionKeys
                            .ReviewSchedules,
                        value));
    }

    [Fact]
    public void ScheduledReviewScopeFilterMustBeJsonObject()
    {
        var value =
            JsonSerializer.SerializeToElement(
                new ComplianceReviewSchedulesConfiguration
                {
                    Schedules =
                    [
                        new()
                        {
                            Id = Guid.NewGuid(),
                            Name = "Invalid Filter",
                            ScopeKey = "Users",
                            ResponsibilityArea = "Users",
                            RecurrenceRule = "FREQ=WEEKLY",
                            RecurrenceAnchorUtc =
                                DateTime.UtcNow,
                            TimeZoneId = "UTC",
                            DueAfterDays = 7,
                            ScopeFilterJson = "[]",
                            IsEnabled = true
                        }
                    ]
                },
                ComplianceOperationsSettingsDefaults.JsonOptions);

        Assert.Throws<
            ComplianceOperationsSettingsValidationException>(
                () =>
                    ComplianceOperationsSettingsSchema.Normalize(
                        ComplianceOperationsSettingsSectionKeys
                            .ReviewSchedules,
                        value));
    }

    [Fact]
    public void ScheduledReviewTimeZoneIsNormalized()
    {
        var value =
            JsonSerializer.SerializeToElement(
                new ComplianceReviewSchedulesConfiguration
                {
                    Schedules =
                    [
                        new()
                        {
                            Id = Guid.NewGuid(),
                            Name = "Normalized Zone",
                            ScopeKey = "Users",
                            ResponsibilityArea = "Users",
                            RecurrenceRule = "FREQ=WEEKLY",
                            RecurrenceAnchorUtc =
                                new DateTime(
                                    2026,
                                    9,
                                    21,
                                    13,
                                    0,
                                    0,
                                    DateTimeKind.Utc),
                            TimeZoneId = "UTC",
                            DueAfterDays = 7,
                            ScopeFilterJson =
                                "{ \"userTypes\": [\"Guest\"] }",
                            IsEnabled = true
                        }
                    ]
                },
                ComplianceOperationsSettingsDefaults.JsonOptions);

        var normalized =
            ComplianceOperationsSettingsSchema.Normalize(
                ComplianceOperationsSettingsSectionKeys
                    .ReviewSchedules,
                value);

        var configuration =
            JsonSerializer.Deserialize<
                ComplianceReviewSchedulesConfiguration>(
                    normalized.ConfigurationJson,
                    ComplianceOperationsSettingsDefaults
                        .JsonOptions)!;

        Assert.Equal(
            "UTC",
            Assert.Single(
                    configuration.Schedules)
                .TimeZoneId);

        Assert.Equal(
            "{\"userTypes\":[\"Guest\"]}",
            Assert.Single(
                    configuration.Schedules)
                .ScopeFilterJson);
    }}