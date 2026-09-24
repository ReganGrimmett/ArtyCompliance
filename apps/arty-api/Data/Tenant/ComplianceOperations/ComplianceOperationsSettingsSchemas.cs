using System.Text.RegularExpressions;
using System.Text.Json;
using System.Text.Json.Serialization;
using Arty.Application.ComplianceOperations;
using Arty.Application.OperatingCalendar;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public static class ComplianceSettingsPrincipalKinds
{
    public const string User = "User";
    public const string Role = "Role";
}

public sealed class ComplianceSettingsPrincipalReference
{
    public string Kind { get; set; } = string.Empty;
    public Guid OrganizationId { get; set; }
    public Guid Id { get; set; }
}

public sealed class ComplianceOperationalResponsibility
{
    public string OperationalArea { get; set; } = string.Empty;
    public ComplianceSettingsPrincipalReference? PrimaryReviewer { get; set; }
    public ComplianceSettingsPrincipalReference? BackupReviewer { get; set; }
    public List<ComplianceSettingsPrincipalReference> ReviewerRoles { get; set; } = [];
    public ComplianceSettingsPrincipalReference? EscalationManager { get; set; }
    public List<ComplianceSettingsPrincipalReference> EscalationRoles { get; set; } = [];
}

public sealed class ComplianceResponsibilitiesConfiguration
{
    public List<ComplianceOperationalResponsibility> Areas { get; set; } = [];
}

public sealed class ComplianceReviewScheduleDefinition
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ScopeKey { get; set; } = string.Empty;
    public string ResponsibilityArea { get; set; } = string.Empty;
    public Guid? ReviewTemplateId { get; set; }
    public string RecurrenceRule { get; set; } = string.Empty;
    public DateTime? RecurrenceAnchorUtc { get; set; }
    public string TimeZoneId { get; set; } = "UTC";
    public int DueAfterDays { get; set; }
    public string ScopeFilterJson { get; set; } = "{}";
    public bool IsEnabled { get; set; } = true;
}

public sealed class ComplianceReviewSchedulesConfiguration
{
    public List<ComplianceReviewScheduleDefinition> Schedules { get; set; } = [];
}

public sealed class ComplianceReviewTemplateDefinition
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ScopeKey { get; set; } = string.Empty;
    public string ResponsibilityArea { get; set; } = string.Empty;
    public string RecurrenceRule { get; set; } = string.Empty;
    public DateTime? RecurrenceAnchorUtc { get; set; }
    public string TimeZoneId { get; set; } = "UTC";
    public int DueAfterDays { get; set; }
    public string ScopeFilterJson { get; set; } = "{}";
    public List<int> ReminderOffsetsDays { get; set; } = [];
    public bool IsEnabled { get; set; } = true;
}

public sealed class ComplianceReviewTemplatesConfiguration
{
    public List<ComplianceReviewTemplateDefinition> Templates { get; set; } = [];
}

public sealed class ComplianceAlertRuleDefinition
{
    public string ChangeType { get; set; } = string.Empty;
    public bool IsEnabled { get; set; } = true;
    public List<ComplianceSettingsPrincipalReference> Recipients { get; set; } = [];
}

public sealed class ComplianceAlertRulesConfiguration
{
    // Missing on older persisted JSON means the required workspace-wide default.
    // Reads do not rewrite historical settings or increment their version.
    public string PendingChangeBannerScope { get; set; } =
        CompliancePendingChangeBannerScopes.Workspace;

    public List<ComplianceAlertRuleDefinition> Rules { get; set; } = [];
}

public sealed class ComplianceDeviceCoverageRulesConfiguration
{
    public List<string> RequiredSourceKeys { get; set; } = [];
}

public sealed class ComplianceInactivityRulesConfiguration
{
    public int? UserInactiveDays { get; set; }
    public int? DeviceInactiveDays { get; set; }
    public bool RequireReview { get; set; } = true;
    public List<Guid> ExcludedCanonicalUserIds { get; set; } = [];
    public List<Guid> ExcludedCanonicalDeviceIds { get; set; } = [];
    public string? ExcludedAccountReviewRecurrenceRule { get; set; }
}

public sealed class CompliancePrivilegeCatalogEntry
{
    public string StableRoleKey { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Sensitivity { get; set; } = string.Empty;
    public string ClassificationKey { get; set; } = string.Empty;
    public bool IsEnabled { get; set; } = true;
}

public sealed class CompliancePrivilegeCatalogConfiguration
{
    public List<CompliancePrivilegeCatalogEntry> Entries { get; set; } = [];
}

public sealed class ComplianceServiceAccountRulesConfiguration
{
    // STEP240OBR33CR2B1_REVIEW_POLICY_CONFIGURATION
    // Missing historical fields remain unconfigured rather than inheriting new authority.
    public List<string> AllowedReviewCadenceKeys { get; set; } = [];
    public string? DefaultReviewCadenceKey { get; set; }
    // Null means no separate Arty governance-expiration deadline.
    public string? GovernanceExpirationCadenceKey { get; set; }

    public List<string> EnabledSignalKeys { get; set; } = [];

    // STEP240OBR33CR2B2LR1_NAMING_CONVENTION_CONFIGURATION
    public List<ComplianceServiceAccountNamingConventionPattern>
        NamingConventionPatterns { get; set; } = [];

    /*
     * Regex expressions evaluated against the canonical User display
     * name and UPN. This replaces connector-owned hardcoded naming
     * heuristics and makes name detection tenant configurable.
     *
     * Initializer preserves backward compatibility for persisted
     * Service Account Rules JSON created before Step 240GE.F1.
     */
    public List<string> NamePatterns { get; set; } =
        ComplianceOperationsSettingsDefaults
            .DefaultServiceAccountNamePatterns
            .ToList();

    public int CandidateThreshold { get; set; }

    public List<Guid> ExcludedCanonicalUserIds { get; set; } = [];
}

public sealed class ComplianceSoftwareRulesConfiguration
{
    public bool ReviewNewProducts { get; set; } = true;
    public bool VersionLevelApprovalEnabled { get; set; }
    public bool AllowExceptions { get; set; } = true;
}

public sealed class ComplianceEscalationsConfiguration
{
    public List<int> ReminderDaysBeforeDue { get; set; } = [];
    public int? EscalateDaysPastDue { get; set; }
    public List<ComplianceSettingsPrincipalReference> Recipients { get; set; } = [];
}

public sealed class ComplianceAssessmentIntegrationConfiguration
{
    public string Mode { get; set; } = "Manual";
}

public sealed class ComplianceDataSourceRule
{
    public string SourceKey { get; set; } = string.Empty;
    public bool IsVisible { get; set; } = true;
    public int? StaleAfterHours { get; set; }
    public int ReconciliationEveryHours { get; set; } = 24;

    [JsonIgnore(
        Condition =
            JsonIgnoreCondition.WhenWritingNull)]
    public Guid? ConnectionId { get; set; }

    [JsonIgnore(
        Condition =
            JsonIgnoreCondition.WhenWritingNull)]
    public Guid? ConnectionVersionId { get; set; }
}

public sealed class ComplianceDataSourcesConfiguration
{
    public List<ComplianceDataSourceRule> Sources { get; set; } = [];
}

public sealed record ComplianceOperationsSettingsNormalizedSection(
    string ConfigurationJson,
    IReadOnlyList<ComplianceSettingsPrincipalReference> PrincipalReferences);

public sealed class ComplianceOperationsSettingsValidationException
    : Exception
{
    public ComplianceOperationsSettingsValidationException(
        string code,
        string message)
        : base(message)
    {
        Code = code;
    }

    public string Code { get; }
}

public static class ComplianceOperationsSettingsDefaults
{
    public static JsonSerializerOptions JsonOptions { get; } =
        new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = false
        };

    public static IReadOnlyList<string> OperationalAreas { get; } =
        Array.AsReadOnly(
            new[]
            {
                "Users",
                "Devices",
                "Groups",
                "PrivilegedAccess",
                "ServiceAccounts",
                "Software",
                "ChangeReviews",
                "ScheduledReviews"
            });

    public static IReadOnlyList<string> ReviewScopeKeys { get; } =
        Array.AsReadOnly(
            new[]
            {
                "Users",
                "Devices",
                "Groups",
                "PrivilegedAccess",
                "ServiceAccounts",
                "Software"
            });

    public static IReadOnlyList<string> SourceKeys { get; } =
        Arty.Application.ComplianceOperations
            .ComplianceOperationsSourceKeys
            .All;

    public static IReadOnlyList<string> ServiceAccountSignalKeys { get; } =
        Array.AsReadOnly(
            new[]
            {
                "name-pattern",
                "naming-convention-deviation",
                "sign-in-pattern",
                "application-association",
                "privileged-assignment",
                "source-type"
            });

    public static IReadOnlyList<string>
        DefaultServiceAccountNamePatterns { get; } =
        Array.AsReadOnly(
            new[]
            {
                @"(^|[._\-\s])(svc|service|serviceaccount|service-account)([._\-\s]|$)"
            });
    public static IReadOnlyList<string> SupportedChangeTypes { get; } =
        Array.AsReadOnly(
            new[]
            {
                "users.new",
                "users.disabled",
                "users.deleted",
                "users.re-enabled",
                "users.inactive-threshold",
                "users.license-changed",
                "users.user-type-changed",
                "users.guest-changed",
                "users.profile-changed",
                "users.classification-changed",

                "groups.member-added",
                "groups.member-removed",
                "groups.owner-changed",
                "groups.privileged-assignment-changed",
                "groups.sharepoint-access-changed",

                "privileged.directory-role-changed",
                "privileged.azure-rbac-changed",
                "privileged.pim-assignment-state-changed",
                "privileged.assignment-path-changed",

                "devices.new",
                "devices.deleted",
                "devices.missing-required-coverage",
                "devices.classification-changed",
                "devices.reconciliation-changed",

                "service-accounts.candidate-detected",
                "service-accounts.classification-changed",
                "service-accounts.governance-changed",

                "software.new-product",
                "software.version-detected",
                "software.unauthorized-detected",
                "software.authorization-changed"
            });

    public static JsonElement GetConfiguration(
        string sectionKey)
    {
        object value =
            sectionKey switch
            {
                ComplianceOperationsSettingsSectionKeys.Responsibilities =>
                    Responsibilities(),

                ComplianceOperationsSettingsSectionKeys.ReviewSchedules =>
                    new ComplianceReviewSchedulesConfiguration(),

                ComplianceOperationsSettingsSectionKeys.ReviewTemplates =>
                    new ComplianceReviewTemplatesConfiguration(),

                ComplianceOperationsSettingsSectionKeys.AlertRules =>
                    AlertRules(),

                ComplianceOperationsSettingsSectionKeys.DeviceCoverageRules =>
                    new ComplianceDeviceCoverageRulesConfiguration
                    {
                        RequiredSourceKeys =
                        [
                            "Intune",
                            "Defender"
                        ]
                    },

                ComplianceOperationsSettingsSectionKeys.InactivityRules =>
                    new ComplianceInactivityRulesConfiguration
                    {
                        UserInactiveDays = null,
                        DeviceInactiveDays = null,
                        RequireReview = true,
                        ExcludedCanonicalUserIds = [],
                        ExcludedCanonicalDeviceIds = [],
                        ExcludedAccountReviewRecurrenceRule = null
                    },

                ComplianceOperationsSettingsSectionKeys.PrivilegeCatalog =>
                    PrivilegeCatalog(),

                ComplianceOperationsSettingsSectionKeys.ServiceAccountRules =>
                    new ComplianceServiceAccountRulesConfiguration
                    {
                        EnabledSignalKeys =
                        [
                            "name-pattern",
                            "sign-in-pattern",
                            "application-association",
                            "privileged-assignment",
                            "source-type"
                        ],
                        NamePatterns =
                            DefaultServiceAccountNamePatterns
                                .ToList(),

                        CandidateThreshold = 2,
                        ExcludedCanonicalUserIds = []
                    },

                ComplianceOperationsSettingsSectionKeys.SoftwareRules =>
                    new ComplianceSoftwareRulesConfiguration
                    {
                        ReviewNewProducts = true,
                        VersionLevelApprovalEnabled = false,
                        AllowExceptions = true
                    },

                ComplianceOperationsSettingsSectionKeys.Escalations =>
                    new ComplianceEscalationsConfiguration
                    {
                        ReminderDaysBeforeDue = [],
                        EscalateDaysPastDue = null,
                        Recipients = []
                    },

                ComplianceOperationsSettingsSectionKeys.AssessmentIntegration =>
                    new ComplianceAssessmentIntegrationConfiguration
                    {
                        Mode = "Manual"
                    },

                ComplianceOperationsSettingsSectionKeys.DataSources =>
                    DataSources(),

                _ =>
                    throw Validation(
                        "compliance.settings.section_invalid",
                        "Compliance Operations settings section is invalid.")
            };

        return JsonSerializer.SerializeToElement(
            value,
            value.GetType(),
            JsonOptions);
    }

    public static string GetConfigurationJson(
        string sectionKey) =>
        GetConfiguration(sectionKey)
            .GetRawText();

    private static ComplianceResponsibilitiesConfiguration Responsibilities()
    {
        return new ComplianceResponsibilitiesConfiguration
        {
            Areas =
                OperationalAreas
                    .Select(
                        area =>
                            new ComplianceOperationalResponsibility
                            {
                                OperationalArea = area,
                                PrimaryReviewer = null,
                                BackupReviewer = null,
                                ReviewerRoles = [],
                                EscalationManager = null,
                                EscalationRoles = []
                            })
                    .ToList()
        };
    }

    private static ComplianceAlertRulesConfiguration AlertRules()
    {
        return new ComplianceAlertRulesConfiguration
        {
            Rules =
                SupportedChangeTypes
                    .Select(
                        changeType =>
                            new ComplianceAlertRuleDefinition
                            {
                                ChangeType = changeType,
                                IsEnabled = true,
                                Recipients = []
                            })
                    .ToList()
        };
    }

    private static CompliancePrivilegeCatalogConfiguration PrivilegeCatalog()
    {
        return new CompliancePrivilegeCatalogConfiguration
        {
            Entries =
            [
                new()
                {
                    StableRoleKey = "entra.global-administrator",
                    DisplayName = "Global Administrator",
                    Sensitivity = "Critical",
                    ClassificationKey = "DirectoryAdministration",
                    IsEnabled = true
                },
                new()
                {
                    StableRoleKey = "entra.privileged-role-administrator",
                    DisplayName = "Privileged Role Administrator",
                    Sensitivity = "Critical",
                    ClassificationKey = "DirectoryAdministration",
                    IsEnabled = true
                },
                new()
                {
                    StableRoleKey = "azure.owner",
                    DisplayName = "Azure Owner",
                    Sensitivity = "Critical",
                    ClassificationKey = "AzureAuthorization",
                    IsEnabled = true
                },
                new()
                {
                    StableRoleKey = "azure.user-access-administrator",
                    DisplayName = "Azure User Access Administrator",
                    Sensitivity = "High",
                    ClassificationKey = "AzureAuthorization",
                    IsEnabled = true
                }
            ]
        };
    }

    private static ComplianceDataSourcesConfiguration DataSources()
    {
        return new ComplianceDataSourcesConfiguration
        {
            Sources =
                SourceKeys
                    .Select(
                        source =>
                            new ComplianceDataSourceRule
                            {
                                SourceKey = source,
                                IsVisible = true,
                                StaleAfterHours = null,
                                ReconciliationEveryHours = 24
                            })
                    .ToList()
        };
    }

    private static ComplianceOperationsSettingsValidationException
        Validation(
            string code,
            string message) =>
        new(code, message);
}

public static class ComplianceOperationsSettingsSchema
{
    private const int MaximumJsonCharacters =
        65536;

    private static readonly IReadOnlySet<string> SensitivityKeys =
        new HashSet<string>(
            new[]
            {
                "Critical",
                "High",
                "Elevated",
                "Standard"
            },
            StringComparer.Ordinal);

    public static ComplianceOperationsSettingsNormalizedSection Normalize(
        string sectionKey,
        JsonElement configuration)
    {
        if (
            !ComplianceOperationsSettingsCatalog.IsDefined(sectionKey)
        )
        {
            throw Validation(
                "compliance.settings.section_invalid",
                "Compliance Operations settings section is invalid.");
        }

        if (configuration.ValueKind != JsonValueKind.Object)
        {
            throw Validation(
                "compliance.settings.configuration_invalid",
                "Compliance Operations settings configuration must be a JSON object.");
        }

        var raw =
            configuration.GetRawText();

        if (raw.Length > MaximumJsonCharacters)
        {
            throw Validation(
                "compliance.settings.configuration_too_large",
                "Compliance Operations settings configuration exceeds the maximum supported size.");
        }

        try
        {
            return sectionKey switch
            {
                ComplianceOperationsSettingsSectionKeys.Responsibilities =>
                    NormalizeResponsibilities(
                        Deserialize<ComplianceResponsibilitiesConfiguration>(
                            configuration)),

                ComplianceOperationsSettingsSectionKeys.ReviewSchedules =>
                    NormalizeReviewSchedules(
                        Deserialize<ComplianceReviewSchedulesConfiguration>(
                            configuration)),

                ComplianceOperationsSettingsSectionKeys.ReviewTemplates =>
                    NormalizeReviewTemplates(
                        Deserialize<ComplianceReviewTemplatesConfiguration>(
                            configuration)),

                ComplianceOperationsSettingsSectionKeys.AlertRules =>
                    NormalizeAlertRules(
                        Deserialize<ComplianceAlertRulesConfiguration>(
                            configuration)),

                ComplianceOperationsSettingsSectionKeys.DeviceCoverageRules =>
                    NormalizeDeviceCoverage(
                        Deserialize<ComplianceDeviceCoverageRulesConfiguration>(
                            configuration)),

                ComplianceOperationsSettingsSectionKeys.InactivityRules =>
                    NormalizeInactivity(
                        Deserialize<ComplianceInactivityRulesConfiguration>(
                            configuration)),

                ComplianceOperationsSettingsSectionKeys.PrivilegeCatalog =>
                    NormalizePrivilegeCatalog(
                        Deserialize<CompliancePrivilegeCatalogConfiguration>(
                            configuration)),

                ComplianceOperationsSettingsSectionKeys.ServiceAccountRules =>
                    NormalizeServiceAccountRules(
                        Deserialize<ComplianceServiceAccountRulesConfiguration>(
                            configuration)),

                ComplianceOperationsSettingsSectionKeys.SoftwareRules =>
                    NormalizeSoftwareRules(
                        Deserialize<ComplianceSoftwareRulesConfiguration>(
                            configuration)),

                ComplianceOperationsSettingsSectionKeys.Escalations =>
                    NormalizeEscalations(
                        Deserialize<ComplianceEscalationsConfiguration>(
                            configuration)),

                ComplianceOperationsSettingsSectionKeys.AssessmentIntegration =>
                    NormalizeAssessmentIntegration(
                        Deserialize<ComplianceAssessmentIntegrationConfiguration>(
                            configuration)),

                ComplianceOperationsSettingsSectionKeys.DataSources =>
                    NormalizeDataSources(
                        Deserialize<ComplianceDataSourcesConfiguration>(
                            configuration)),

                _ =>
                    throw Validation(
                        "compliance.settings.section_invalid",
                        "Compliance Operations settings section is invalid.")
            };
        }
        catch (JsonException)
        {
            throw Validation(
                "compliance.settings.configuration_invalid",
                "Compliance Operations settings configuration does not match the required schema.");
        }
    }

    private static T Deserialize<T>(
        JsonElement configuration)
        where T : class
    {
        return configuration.Deserialize<T>(
                   ComplianceOperationsSettingsDefaults.JsonOptions)
               ??
               throw Validation(
                   "compliance.settings.configuration_invalid",
                   "Compliance Operations settings configuration is required.");
    }

    private static ComplianceOperationsSettingsNormalizedSection
        NormalizeResponsibilities(
            ComplianceResponsibilitiesConfiguration value)
    {
        RequireNotNull(value.Areas, "Responsibilities areas");

        if (
            value.Areas.Count !=
            ComplianceOperationsSettingsDefaults.OperationalAreas.Count
        )
        {
            throw Validation(
                "compliance.settings.responsibilities.area_set_invalid",
                "Responsibilities must contain every canonical operational area exactly once.");
        }

        EnsureUnique(
            value.Areas.Select(x => x.OperationalArea),
            "compliance.settings.responsibilities.area_duplicate",
            "Responsibilities contain duplicate operational areas.");

        var principals =
            new List<ComplianceSettingsPrincipalReference>();

        foreach (var area in value.Areas)
        {
            if (
                !ComplianceOperationsSettingsDefaults.OperationalAreas
                    .Contains(
                        area.OperationalArea,
                        StringComparer.Ordinal)
            )
            {
                throw Validation(
                    "compliance.settings.responsibilities.area_invalid",
                    "Responsibilities contain an unsupported operational area.");
            }

            AddPrincipal(
                principals,
                area.PrimaryReviewer,
                ComplianceSettingsPrincipalKinds.User);

            AddPrincipal(
                principals,
                area.BackupReviewer,
                ComplianceSettingsPrincipalKinds.User);

            RequireNotNull(
                area.ReviewerRoles,
                "Reviewer roles");

            foreach (var role in area.ReviewerRoles)
            {
                AddPrincipal(
                    principals,
                    role,
                    ComplianceSettingsPrincipalKinds.Role);
            }

            AddPrincipal(
                principals,
                area.EscalationManager,
                ComplianceSettingsPrincipalKinds.User);

            RequireNotNull(
                area.EscalationRoles,
                "Escalation roles");

            foreach (var role in area.EscalationRoles)
            {
                AddPrincipal(
                    principals,
                    role,
                    ComplianceSettingsPrincipalKinds.Role);
            }
        }

        return Pack(
            value,
            principals);
    }

    private static ComplianceOperationsSettingsNormalizedSection
        NormalizeReviewSchedules(
            ComplianceReviewSchedulesConfiguration value)
    {
        RequireNotNull(
            value.Schedules,
            "Review schedules");

        if (value.Schedules.Count > 200)
        {
            throw Validation(
                "compliance.settings.review_schedules.limit_exceeded",
                "No more than 200 review schedules may be configured.");
        }

        EnsureUnique(
            value.Schedules.Select(x => x.Id),
            "compliance.settings.review_schedules.id_duplicate",
            "Review schedule identifiers must be unique.");

        foreach (var schedule in value.Schedules)
        {
            EnsureGuid(
                schedule.Id,
                "compliance.settings.review_schedules.id_invalid",
                "Review schedule identifier is invalid.");

            EnsureText(
                schedule.Name,
                200,
                "Review schedule name");

            EnsureReviewScope(
                schedule.ScopeKey);

            EnsureOperationalArea(
                schedule.ResponsibilityArea);

            if (
                schedule.ReviewTemplateId.HasValue &&
                schedule.ReviewTemplateId.Value == Guid.Empty
            )
            {
                throw Validation(
                    "compliance.settings.review_schedules.template_invalid",
                    "Review schedule template identifier is invalid.");
            }

            EnsureRecurrence(
                schedule.RecurrenceRule,
                required: true);

            EnsureUtc(
                schedule.RecurrenceAnchorUtc,
                "Review schedule recurrence anchor");

            if (!schedule.RecurrenceAnchorUtc.HasValue)
            {
                throw Validation(
                    "compliance.settings.review_schedules.anchor_required",
                    "Review schedules require a UTC recurrence start date.");
            }

            schedule.TimeZoneId =
                NormalizeTimeZone(
                    schedule.TimeZoneId,
                    "Review schedule time zone");

            EnsureRange(
                schedule.DueAfterDays,
                0,
                3650,
                "Review schedule due-after days");

            schedule.ScopeFilterJson =
                NormalizeScopeFilterJson(
                    schedule.ScopeKey,
                    schedule.ScopeFilterJson,
                    "Review schedule scope filter");
        }

        return Pack(
            value,
            []);
    }

    private static ComplianceOperationsSettingsNormalizedSection
        NormalizeReviewTemplates(
            ComplianceReviewTemplatesConfiguration value)
    {
        RequireNotNull(
            value.Templates,
            "Review templates");

        if (value.Templates.Count > 200)
        {
            throw Validation(
                "compliance.settings.review_templates.limit_exceeded",
                "No more than 200 review templates may be configured.");
        }

        EnsureUnique(
            value.Templates.Select(x => x.Id),
            "compliance.settings.review_templates.id_duplicate",
            "Review template identifiers must be unique.");

        foreach (var template in value.Templates)
        {
            EnsureGuid(
                template.Id,
                "compliance.settings.review_templates.id_invalid",
                "Review template identifier is invalid.");

            EnsureText(
                template.Name,
                200,
                "Review template name");

            EnsureReviewScope(
                template.ScopeKey);

            EnsureOperationalArea(
                template.ResponsibilityArea);

            EnsureRecurrence(
                template.RecurrenceRule,
                required: true);

            EnsureUtc(
                template.RecurrenceAnchorUtc,
                "Review template recurrence anchor");

            if (!template.RecurrenceAnchorUtc.HasValue)
            {
                throw Validation(
                    "compliance.settings.review_templates.anchor_required",
                    "Review templates require a UTC recurrence start date.");
            }

            template.TimeZoneId =
                NormalizeTimeZone(
                    template.TimeZoneId,
                    "Review template time zone");

            EnsureRange(
                template.DueAfterDays,
                0,
                3650,
                "Review template due-after days");

            template.ScopeFilterJson =
                NormalizeScopeFilterJson(
                    template.ScopeKey,
                    template.ScopeFilterJson,
                    "Review template scope filter");

            RequireNotNull(
                template.ReminderOffsetsDays,
                "Review template reminder offsets");

            EnsureUnique(
                template.ReminderOffsetsDays,
                "compliance.settings.review_templates.reminder_duplicate",
                "Review template reminder offsets must be unique.");

            foreach (var day in template.ReminderOffsetsDays)
            {
                EnsureRange(
                    day,
                    0,
                    3650,
                    "Review template reminder offset");
            }
        }

        return Pack(
            value,
            []);
    }

    private static ComplianceOperationsSettingsNormalizedSection
        NormalizeAlertRules(
            ComplianceAlertRulesConfiguration value)
    {
        CompliancePendingChangeBannerScopes.RequireValid(
            value.PendingChangeBannerScope);

        RequireNotNull(
            value.Rules,
            "Alert rules");

        EnsureUnique(
            value.Rules.Select(x => x.ChangeType),
            "compliance.settings.alert_rules.change_type_duplicate",
            "Alert rules contain duplicate change types.");

        var expected =
            ComplianceOperationsSettingsDefaults
                .SupportedChangeTypes
                .ToHashSet(
                    StringComparer.Ordinal);

        var actual =
            value.Rules
                .Select(x => x.ChangeType)
                .ToHashSet(
                    StringComparer.Ordinal);

        if (!expected.SetEquals(actual))
        {
            throw Validation(
                "compliance.settings.alert_rules.change_type_set_invalid",
                "Alert rules must contain every supported change type exactly once.");
        }

        var principals =
            new List<ComplianceSettingsPrincipalReference>();

        foreach (var rule in value.Rules)
        {
            RequireNotNull(
                rule.Recipients,
                "Alert recipients");

            foreach (var recipient in rule.Recipients)
            {
                AddPrincipal(
                    principals,
                    recipient,
                    expectedKind: null);
            }
        }

        return Pack(
            value,
            principals);
    }

    private static ComplianceOperationsSettingsNormalizedSection
        NormalizeDeviceCoverage(
            ComplianceDeviceCoverageRulesConfiguration value)
    {
        RequireNotNull(
            value.RequiredSourceKeys,
            "Required device source keys");

        EnsureUnique(
            value.RequiredSourceKeys,
            "compliance.settings.device_coverage.source_duplicate",
            "Required device source keys must be unique.");

        foreach (var source in value.RequiredSourceKeys)
        {
            if (
                !ComplianceOperationsSettingsDefaults
                    .SourceKeys
                    .Contains(
                        source,
                        StringComparer.Ordinal)
            )
            {
                throw Validation(
                    "compliance.settings.device_coverage.source_invalid",
                    "Device coverage references an unsupported source.");
            }
        }

        return Pack(
            value,
            []);
    }

    private static ComplianceOperationsSettingsNormalizedSection
        NormalizeInactivity(
            ComplianceInactivityRulesConfiguration value)
    {
        EnsureOptionalRange(
            value.UserInactiveDays,
            1,
            3650,
            "User inactivity threshold");

        EnsureOptionalRange(
            value.DeviceInactiveDays,
            1,
            3650,
            "Device inactivity threshold");

        RequireNotNull(
            value.ExcludedCanonicalUserIds,
            "Excluded canonical users");

        RequireNotNull(
            value.ExcludedCanonicalDeviceIds,
            "Excluded canonical devices");

        EnsureGuidCollection(
            value.ExcludedCanonicalUserIds,
            "Excluded canonical users");

        EnsureGuidCollection(
            value.ExcludedCanonicalDeviceIds,
            "Excluded canonical devices");

        EnsureRecurrence(
            value.ExcludedAccountReviewRecurrenceRule,
            required: false);

        return Pack(
            value,
            []);
    }

    private static ComplianceOperationsSettingsNormalizedSection
        NormalizePrivilegeCatalog(
            CompliancePrivilegeCatalogConfiguration value)
    {
        RequireNotNull(
            value.Entries,
            "Privilege catalog entries");

        if (value.Entries.Count > 1000)
        {
            throw Validation(
                "compliance.settings.privilege_catalog.limit_exceeded",
                "Privilege catalog cannot exceed 1000 entries.");
        }

        EnsureUnique(
            value.Entries.Select(x => x.StableRoleKey),
            "compliance.settings.privilege_catalog.role_duplicate",
            "Privilege catalog stable role keys must be unique.");

        foreach (var entry in value.Entries)
        {
            EnsureText(
                entry.StableRoleKey,
                200,
                "Privilege catalog stable role key");

            EnsureText(
                entry.DisplayName,
                250,
                "Privilege catalog display name");

            EnsureText(
                entry.ClassificationKey,
                100,
                "Privilege catalog classification");

            if (
                !SensitivityKeys.Contains(
                    entry.Sensitivity)
            )
            {
                throw Validation(
                    "compliance.settings.privilege_catalog.sensitivity_invalid",
                    "Privilege catalog sensitivity is invalid.");
            }
        }

        return Pack(
            value,
            []);
    }

    private static ComplianceOperationsSettingsNormalizedSection
        NormalizeServiceAccountRules(
            ComplianceServiceAccountRulesConfiguration value)
    {
        RequireNotNull(
            value.EnabledSignalKeys,
            "Service account detection signals");

        RequireNotNull(
            value.NamePatterns,
            "Service account name patterns");

        if (value.EnabledSignalKeys.Count == 0)
        {
            throw Validation(
                "compliance.settings.service_accounts.signals_required",
                "At least one service-account detection signal must remain enabled.");
        }

        EnsureUnique(
            value.EnabledSignalKeys,
            "compliance.settings.service_accounts.signal_duplicate",
            "Service-account detection signals must be unique.");

        foreach (var signal in value.EnabledSignalKeys)
        {
            if (
                !ComplianceOperationsSettingsDefaults
                    .ServiceAccountSignalKeys
                    .Contains(
                        signal,
                        StringComparer.Ordinal))
            {
                throw Validation(
                    "compliance.settings.service_accounts.signal_invalid",
                    "Service-account detection configuration contains an unsupported signal.");
            }
        }

        if (value.NamePatterns.Count > 32)
        {
            throw Validation(
                "compliance.settings.service_accounts.name_pattern_limit",
                "Service-account name-pattern configuration cannot exceed 32 expressions.");
        }

        value.NamePatterns =
            value.NamePatterns
                .Select(
                    pattern =>
                        pattern?.Trim() ??
                        string.Empty)
                .ToList();

        if (
            value.EnabledSignalKeys.Contains(
                "name-pattern",
                StringComparer.Ordinal) &&
            value.NamePatterns.Count == 0)
        {
            throw Validation(
                "compliance.settings.service_accounts.name_pattern_required",
                "At least one service-account name pattern is required while name-pattern detection is enabled.");
        }

        EnsureUnique(
            value.NamePatterns,
            "compliance.settings.service_accounts.name_pattern_duplicate",
            "Service-account name patterns must be unique.");

        foreach (var pattern in value.NamePatterns)
        {
            EnsureText(
                pattern,
                500,
                "Service account name pattern");

            try
            {
                _ =
                    new Regex(
                        pattern,
                        RegexOptions.IgnoreCase |
                        RegexOptions.CultureInvariant,
                        TimeSpan.FromMilliseconds(
                            100));
            }
            catch (ArgumentException)
            {
                throw Validation(
                    "compliance.settings.service_accounts.name_pattern_invalid",
                    "Service-account name-pattern configuration contains an invalid regular expression.");
            }
        }

        if (
            value.CandidateThreshold < 1 ||
            value.CandidateThreshold >
                value.EnabledSignalKeys.Count)
        {
            throw Validation(
                "compliance.settings.service_accounts.threshold_invalid",
                "Service-account candidate threshold must be between one and the number of enabled signals.");
        }

        RequireNotNull(
            value.ExcludedCanonicalUserIds,
            "Service-account exclusions");

        EnsureGuidCollection(
            value.ExcludedCanonicalUserIds,
            "Service-account exclusions");

        // STEP240OBR33CR2B1_REVIEW_POLICY_NORMALIZATION
        var reviewPolicy = ComplianceServiceAccountReviewPolicyRules.Normalize(
            value.AllowedReviewCadenceKeys,
            value.DefaultReviewCadenceKey);
        value.AllowedReviewCadenceKeys = reviewPolicy.AllowedReviewCadenceKeys.ToList();
        value.DefaultReviewCadenceKey = reviewPolicy.DefaultReviewCadenceKey;
        value.GovernanceExpirationCadenceKey =
            ComplianceServiceAccountReviewScheduling.NormalizeExpirationCadence(
                value.GovernanceExpirationCadenceKey, reviewPolicy.IsConfigured);

        // STEP240OBR33CR2B2LR1_NAMING_CONVENTION_NORMALIZATION
        value.NamingConventionPatterns =
            ComplianceServiceAccountNamingConventionRules
                .Normalize(
                    value.NamingConventionPatterns,
                    value.EnabledSignalKeys.Contains(
                        ComplianceServiceAccountNamingConventionRules.SignalKey,
                        StringComparer.Ordinal))
                .ToList();
        return Pack(
            value,
            []);
    }
    private static ComplianceOperationsSettingsNormalizedSection
        NormalizeSoftwareRules(
            ComplianceSoftwareRulesConfiguration value)
    {
        return Pack(
            value,
            []);
    }

    private static ComplianceOperationsSettingsNormalizedSection
        NormalizeEscalations(
            ComplianceEscalationsConfiguration value)
    {
        RequireNotNull(
            value.ReminderDaysBeforeDue,
            "Escalation reminder days");

        EnsureUnique(
            value.ReminderDaysBeforeDue,
            "compliance.settings.escalations.reminder_duplicate",
            "Escalation reminder days must be unique.");

        foreach (var day in value.ReminderDaysBeforeDue)
        {
            EnsureRange(
                day,
                0,
                3650,
                "Escalation reminder day");
        }

        EnsureOptionalRange(
            value.EscalateDaysPastDue,
            0,
            3650,
            "Escalation past-due threshold");

        RequireNotNull(
            value.Recipients,
            "Escalation recipients");

        var principals =
            new List<ComplianceSettingsPrincipalReference>();

        foreach (var recipient in value.Recipients)
        {
            AddPrincipal(
                principals,
                recipient,
                expectedKind: null);
        }

        return Pack(
            value,
            principals);
    }

    private static ComplianceOperationsSettingsNormalizedSection
        NormalizeAssessmentIntegration(
            ComplianceAssessmentIntegrationConfiguration value)
    {
        if (
            !string.Equals(
                value.Mode,
                "Manual",
                StringComparison.Ordinal)
        )
        {
            throw Validation(
                "compliance.settings.assessment_integration.mode_invalid",
                "Assessment Integration is Manual in the current Compliance Operations scope.");
        }

        return Pack(
            value,
            []);
    }

    private static ComplianceOperationsSettingsNormalizedSection
        NormalizeDataSources(
            ComplianceDataSourcesConfiguration value)
    {
        RequireNotNull(
            value.Sources,
            "Data source settings");

        EnsureUnique(
            value.Sources.Select(x => x.SourceKey),
            "compliance.settings.data_sources.source_duplicate",
            "Data source settings contain duplicate sources.");

        var expected =
            ComplianceOperationsSettingsDefaults
                .SourceKeys
                .ToHashSet(
                    StringComparer.Ordinal);

        var actual =
            value.Sources
                .Select(x => x.SourceKey)
                .ToHashSet(
                    StringComparer.Ordinal);

        if (!expected.SetEquals(actual))
        {
            throw Validation(
                "compliance.settings.data_sources.source_set_invalid",
                "Data source settings must contain every canonical source exactly once.");
        }

        foreach (var source in value.Sources)
        {
            EnsureOptionalRange(
                source.StaleAfterHours,
                1,
                8760,
                "Data source stale threshold");
            if (
                source.ReconciliationEveryHours < 1 ||
                source.ReconciliationEveryHours > 720)
            {
                throw Validation(
                    "compliance.settings.data_sources.reconciliation_cadence_invalid",
                    "Data source reconciliation cadence must be between 1 and 720 hours.");
            }
            var hasConnectionId =
                source.ConnectionId.HasValue;

            var hasConnectionVersionId =
                source.ConnectionVersionId.HasValue;

            if (
                hasConnectionId !=
                    hasConnectionVersionId)
            {
                throw Validation(
                    "compliance.settings.data_sources.connection_pair_invalid",
                    "Data source connection and connection-version identifiers must be configured together.");
            }

            if (
                hasConnectionId &&
                (
                    source.ConnectionId ==
                        Guid.Empty ||
                    source.ConnectionVersionId ==
                        Guid.Empty
                ))
            {
                throw Validation(
                    "compliance.settings.data_sources.connection_identity_invalid",
                    "Configured data source connection identities must be non-empty GUIDs.");
            }
        }

        return Pack(
            value,
            []);
    }

    private static ComplianceOperationsSettingsNormalizedSection Pack<T>(
        T value,
        IReadOnlyList<ComplianceSettingsPrincipalReference> principals)
    {
        var json =
            JsonSerializer.Serialize(
                value,
                ComplianceOperationsSettingsDefaults.JsonOptions);

        var distinct =
            principals
                .GroupBy(
                    value =>
                        new
                        {
                            value.Kind,
                            value.OrganizationId,
                            value.Id
                        })
                .Select(group => group.First())
                .ToArray();

        return new(
            json,
            distinct);
    }

    private static void AddPrincipal(
        ICollection<ComplianceSettingsPrincipalReference> destination,
        ComplianceSettingsPrincipalReference? principal,
        string? expectedKind)
    {
        if (principal is null)
        {
            return;
        }

        if (
            principal.OrganizationId == Guid.Empty ||
            principal.Id == Guid.Empty
        )
        {
            throw Validation(
                "compliance.settings.principal.identity_invalid",
                "Settings principal references require valid Organization and principal identifiers.");
        }

        if (
            principal.Kind is not
                ComplianceSettingsPrincipalKinds.User and not
                ComplianceSettingsPrincipalKinds.Role
        )
        {
            throw Validation(
                "compliance.settings.principal.kind_invalid",
                "Settings principal kind must be User or Role.");
        }

        if (
            expectedKind is not null &&
            !string.Equals(
                principal.Kind,
                expectedKind,
                StringComparison.Ordinal)
        )
        {
            throw Validation(
                "compliance.settings.principal.kind_invalid",
                $"Settings principal must be a {expectedKind}.");
        }

        destination.Add(principal);
    }

    private static void EnsureOperationalArea(
        string area)
    {
        if (
            !ComplianceOperationsSettingsDefaults
                .OperationalAreas
                .Contains(
                    area,
                    StringComparer.Ordinal)
        )
        {
            throw Validation(
                "compliance.settings.operational_area_invalid",
                "Operational area is not supported.");
        }
    }

    private static void EnsureReviewScope(
        string scope)
    {
        if (
            !ComplianceOperationsSettingsDefaults
                .ReviewScopeKeys
                .Contains(
                    scope,
                    StringComparer.Ordinal)
        )
        {
            throw Validation(
                "compliance.settings.review_scope_invalid",
                "Scheduled review scope is not supported.");
        }
    }

    private static void EnsureRecurrence(
        string? recurrenceRule,
        bool required)
    {
        if (
            required &&
            string.IsNullOrWhiteSpace(recurrenceRule)
        )
        {
            throw Validation(
                "compliance.settings.recurrence_required",
                "A recurrence rule is required.");
        }

        if (
            !CalendarRecurrenceRules.IsSupported(
                recurrenceRule)
        )
        {
            throw Validation(
                "compliance.settings.recurrence_invalid",
                "Recurrence rule is not supported by the Arty calendar recurrence contract.");
        }

        if (!string.IsNullOrWhiteSpace(recurrenceRule))
        {
            try
            {
                _ =
                    CalendarRecurrenceSchedule.Parse(
                        recurrenceRule);
            }
            catch (ArgumentException)
            {
                throw Validation(
                    "compliance.settings.recurrence_invalid",
                    "Recurrence rule contains fields or values that are not executable by the Arty calendar recurrence contract.");
            }
        }
    }

    private static string NormalizeTimeZone(
        string? value,
        string field)
    {
        EnsureText(
            value,
            200,
            field);

        try
        {
            return CalendarSchedulingRules
                .NormalizeTimeZoneId(
                    value!);
        }
        catch (ArgumentException)
        {
            throw Validation(
                "compliance.settings.time_zone_invalid",
                $"{field} is invalid or unavailable.");
        }
    }

    private static string NormalizeScopeFilterJson(
        string scopeKey,
        string? value,
        string field)
    {
        try
        {
            return ComplianceScheduledReviewScopeFilters
                .Normalize(
                    scopeKey,
                    value);
        }
        catch (
            ArgumentException exception)
        {
            throw Validation(
                "compliance.settings.review_scope_filter_invalid",
                $"{field} is invalid. {exception.Message}");
        }
        catch (
            JsonException)
        {
            throw Validation(
                "compliance.settings.review_scope_filter_invalid",
                $"{field} must contain valid JSON.");
        }
    }
    private static void EnsureUtc(
        DateTime? value,
        string field)
    {
        if (
            value.HasValue &&
            value.Value.Kind != DateTimeKind.Utc
        )
        {
            throw Validation(
                "compliance.settings.utc_required",
                $"{field} must be UTC.");
        }
    }

    private static void EnsureText(
        string? value,
        int maximumLength,
        string field)
    {
        if (
            string.IsNullOrWhiteSpace(value) ||
            value.Length > maximumLength
        )
        {
            throw Validation(
                "compliance.settings.text_invalid",
                $"{field} is required and cannot exceed {maximumLength} characters.");
        }
    }

    private static void EnsureGuid(
        Guid value,
        string code,
        string message)
    {
        if (value == Guid.Empty)
        {
            throw Validation(
                code,
                message);
        }
    }

    private static void EnsureGuidCollection(
        IReadOnlyCollection<Guid> values,
        string field)
    {
        if (
            values.Any(x => x == Guid.Empty) ||
            values.Distinct().Count() != values.Count
        )
        {
            throw Validation(
                "compliance.settings.identity_collection_invalid",
                $"{field} contain duplicate or invalid identifiers.");
        }
    }

    private static void EnsureRange(
        int value,
        int minimum,
        int maximum,
        string field)
    {
        if (
            value < minimum ||
            value > maximum
        )
        {
            throw Validation(
                "compliance.settings.range_invalid",
                $"{field} must be between {minimum} and {maximum}.");
        }
    }

    private static void EnsureOptionalRange(
        int? value,
        int minimum,
        int maximum,
        string field)
    {
        if (value.HasValue)
        {
            EnsureRange(
                value.Value,
                minimum,
                maximum,
                field);
        }
    }

    private static void EnsureUnique<T>(
        IEnumerable<T> values,
        string code,
        string message)
        where T : notnull
    {
        var set =
            new HashSet<T>();

        foreach (var value in values)
        {
            if (!set.Add(value))
            {
                throw Validation(
                    code,
                    message);
            }
        }
    }

    private static void RequireNotNull<T>(
        T? value,
        string field)
        where T : class
    {
        if (value is null)
        {
            throw Validation(
                "compliance.settings.collection_required",
                $"{field} are required.");
        }
    }

    private static ComplianceOperationsSettingsValidationException
        Validation(
            string code,
            string message) =>
        new(code, message);
}
