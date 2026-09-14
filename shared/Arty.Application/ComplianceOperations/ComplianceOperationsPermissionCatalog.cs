using System.Collections.Frozen;
using Arty.Application.Security;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Application.ComplianceOperations;

/// <summary>Presentation metadata and prerequisites for the canonical Arty permission keys.
/// This is not a grant store: actual grants remain role_permissions.</summary>
public sealed record CompliancePermissionDefinition(
    string Key,
    string Area,
    string Label,
    IReadOnlyList<string> RequiredPermissions);

public static class ComplianceOperationsPermissionCatalog
{
    public static IReadOnlyList<CompliancePermissionDefinition> Definitions { get; } =
        Array.AsReadOnly(new CompliancePermissionDefinition[]
        {
            Define(P.Workspace.View, "Workspace", "Open Compliance Operations",
                P.Workspace.View),
            Define(P.Workspace.ViewPortfolio, "Workspace", "View authorized provider portfolio summaries",
                P.Workspace.ViewPortfolio, P.Workspace.View, ArtyPermissions.ProviderOperations.View),
            Define(P.Workspace.ViewProviderSelf, "Workspace", "Open Provider Self Compliance Operations",
                P.Workspace.ViewProviderSelf, P.Workspace.View, ArtyPermissions.ProviderOperations.View),
            Define(P.Users.View, "Users", "View user inventory",
                P.Users.View, P.Workspace.View),
            Define(P.Users.Export, "Users", "Export user inventory",
                P.Users.Export, P.Workspace.View, P.Users.View),
            Define(P.Users.Govern, "Users", "Edit user governance data",
                P.Users.Govern, P.Workspace.View, P.Users.View),
            Define(P.Users.Classify, "Users", "Classify users",
                P.Users.Classify, P.Workspace.View, P.Users.View),
            Define(P.Users.ReviewChanges, "Users", "Review user changes",
                P.Users.ReviewChanges, P.Workspace.View, P.Users.View),
            Define(P.Users.ViewSourceDetails, "Users", "View restricted user source details",
                P.Users.ViewSourceDetails, P.Workspace.View, P.Users.View),
            Define(P.Users.Certify, "Users", "Certify users during scheduled reviews",
                P.Users.Certify, P.Workspace.View, P.Users.View),
            Define(P.Devices.View, "Devices", "View device inventory",
                P.Devices.View, P.Workspace.View),
            Define(P.Devices.Export, "Devices", "Export device inventory",
                P.Devices.Export, P.Workspace.View, P.Devices.View),
            Define(P.Devices.Govern, "Devices", "Edit device governance data",
                P.Devices.Govern, P.Workspace.View, P.Devices.View),
            Define(P.Devices.Classify, "Devices", "Classify devices",
                P.Devices.Classify, P.Workspace.View, P.Devices.View),
            Define(P.Devices.Reconcile, "Devices", "Reconcile duplicate device observations",
                P.Devices.Reconcile, P.Workspace.View, P.Devices.View),
            Define(P.Devices.ReviewChanges, "Devices", "Review device changes",
                P.Devices.ReviewChanges, P.Workspace.View, P.Devices.View),
            Define(P.Devices.ViewSourceDetails, "Devices", "View restricted device source details",
                P.Devices.ViewSourceDetails, P.Workspace.View, P.Devices.View),
            Define(P.Devices.Certify, "Devices", "Certify devices during scheduled reviews",
                P.Devices.Certify, P.Workspace.View, P.Devices.View),
            Define(P.Groups.View, "Groups", "View group inventory",
                P.Groups.View, P.Workspace.View),
            Define(P.Groups.Export, "Groups", "Export group inventory",
                P.Groups.Export, P.Workspace.View, P.Groups.View),
            Define(P.Groups.ReviewChanges, "Groups", "Review group changes",
                P.Groups.ReviewChanges, P.Workspace.View, P.Groups.View),
            Define(P.Groups.ViewSourceDetails, "Groups", "View restricted group source details",
                P.Groups.ViewSourceDetails, P.Workspace.View, P.Groups.View),
            Define(P.Groups.Certify, "Groups", "Certify groups during scheduled reviews",
                P.Groups.Certify, P.Workspace.View, P.Groups.View),
            Define(P.PrivilegedAccess.View, "PrivilegedAccess", "View privileged users and assignments",
                P.PrivilegedAccess.View, P.Workspace.View),
            Define(P.PrivilegedAccess.Export, "PrivilegedAccess", "Export privileged assignments",
                P.PrivilegedAccess.Export, P.Workspace.View, P.PrivilegedAccess.View),
            Define(P.PrivilegedAccess.ReviewChanges, "PrivilegedAccess", "Review privileged assignment changes",
                P.PrivilegedAccess.ReviewChanges, P.Workspace.View, P.PrivilegedAccess.View),
            Define(P.PrivilegedAccess.ViewSourceDetails, "PrivilegedAccess", "View restricted privilege source details",
                P.PrivilegedAccess.ViewSourceDetails, P.Workspace.View, P.PrivilegedAccess.View),
            Define(P.PrivilegedAccess.Certify, "PrivilegedAccess", "Certify privileged access during scheduled reviews",
                P.PrivilegedAccess.Certify, P.Workspace.View, P.PrivilegedAccess.View),
            Define(P.ServiceAccounts.View, "ServiceAccounts", "View service accounts and candidates",
                P.ServiceAccounts.View, P.Workspace.View),
            Define(P.ServiceAccounts.Export, "ServiceAccounts", "Export service account inventory",
                P.ServiceAccounts.Export, P.Workspace.View, P.ServiceAccounts.View),
            Define(P.ServiceAccounts.Govern, "ServiceAccounts", "Edit service account governance data",
                P.ServiceAccounts.Govern, P.Workspace.View, P.ServiceAccounts.View),
            Define(P.ServiceAccounts.Confirm, "ServiceAccounts", "Confirm a service account and subtype",
                P.ServiceAccounts.Confirm, P.Workspace.View, P.ServiceAccounts.View),
            Define(P.ServiceAccounts.Exclude, "ServiceAccounts", "Exclude a service account candidate",
                P.ServiceAccounts.Exclude, P.Workspace.View, P.ServiceAccounts.View),
            Define(P.ServiceAccounts.ReviewChanges, "ServiceAccounts", "Review service account changes",
                P.ServiceAccounts.ReviewChanges, P.Workspace.View, P.ServiceAccounts.View),
            Define(P.ServiceAccounts.ViewSourceDetails, "ServiceAccounts", "View restricted service account source details",
                P.ServiceAccounts.ViewSourceDetails, P.Workspace.View, P.ServiceAccounts.View),
            Define(P.ServiceAccounts.Certify, "ServiceAccounts", "Certify service accounts during scheduled reviews",
                P.ServiceAccounts.Certify, P.Workspace.View, P.ServiceAccounts.View),
            Define(P.Software.View, "Software", "View software inventory",
                P.Software.View, P.Workspace.View),
            Define(P.Software.Export, "Software", "Export software inventory",
                P.Software.Export, P.Workspace.View, P.Software.View),
            Define(P.Software.AuthorizeProduct, "Software", "Authorize software products or exceptions",
                P.Software.AuthorizeProduct, P.Workspace.View, P.Software.View),
            Define(P.Software.AuthorizeVersion, "Software", "Authorize software versions or ranges",
                P.Software.AuthorizeVersion, P.Workspace.View, P.Software.View),
            Define(P.Software.MarkUnauthorized, "Software", "Mark software unauthorized with canonical Finding",
                P.Software.MarkUnauthorized, P.Workspace.View, P.Software.View, ArtyPermissions.Finding.View, ArtyPermissions.Finding.Create),
            Define(P.Software.ReviewChanges, "Software", "Review software changes",
                P.Software.ReviewChanges, P.Workspace.View, P.Software.View),
            Define(P.Software.ViewSourceDetails, "Software", "View restricted software source details",
                P.Software.ViewSourceDetails, P.Workspace.View, P.Software.View),
            Define(P.Software.Certify, "Software", "Certify software during scheduled reviews",
                P.Software.Certify, P.Workspace.View, P.Software.View),
            Define(P.Inventory.ViewOverview, "Inventory overview", "View authorized inventory overview metrics",
                P.Inventory.ViewOverview, P.Workspace.View),
            Define(P.ChangeReviews.View, "Change Review", "View changes for authorized inventory areas",
                P.ChangeReviews.View, P.Workspace.View),
            Define(P.ChangeReviews.Export, "Change Review", "Export authorized Change Reviews",
                P.ChangeReviews.Export, P.Workspace.View, P.ChangeReviews.View),
            Define(P.ChangeReviews.ViewSourceEvidence, "Change Review", "Inspect Change Review source evidence",
                P.ChangeReviews.ViewSourceEvidence, P.Workspace.View, P.ChangeReviews.View),
            Define(P.ChangeReviews.Approve, "Change Review", "Approve a change",
                P.ChangeReviews.Approve, P.Workspace.View, P.ChangeReviews.View),
            Define(P.ChangeReviews.Decline, "Change Review", "Decline a change with linked remediation",
                P.ChangeReviews.Decline, P.Workspace.View, P.ChangeReviews.View),
            Define(P.ChangeReviews.BulkApprove, "Change Review", "Approve multiple changes individually",
                P.ChangeReviews.BulkApprove, P.Workspace.View, P.ChangeReviews.View, P.ChangeReviews.Approve),
            Define(P.ChangeReviews.ManageSupportCase, "Change Review", "Associate an external support case",
                P.ChangeReviews.ManageSupportCase, P.Workspace.View, P.ChangeReviews.View),
            Define(P.ScheduledReviews.View, "Scheduled Reviews", "View scheduled reviews",
                P.ScheduledReviews.View, P.Workspace.View),
            Define(P.ScheduledReviews.Export, "Scheduled Reviews", "Export authorized certification snapshots",
                P.ScheduledReviews.Export, P.Workspace.View, P.ScheduledReviews.View),
            Define(P.ScheduledReviews.Execute, "Scheduled Reviews", "Record certification item dispositions",
                P.ScheduledReviews.Execute, P.Workspace.View, P.ScheduledReviews.View),
            Define(P.ScheduledReviews.BulkApprove, "Scheduled Reviews", "Approve multiple certification items",
                P.ScheduledReviews.BulkApprove, P.Workspace.View, P.ScheduledReviews.View, P.ScheduledReviews.Execute),
            Define(P.ScheduledReviews.Attest, "Scheduled Reviews", "Attest and complete a certification review",
                P.ScheduledReviews.Attest, P.Workspace.View, P.ScheduledReviews.View, P.ScheduledReviews.Execute),
            Define(P.ScheduledReviews.ManageTemplates, "Scheduled Reviews", "Manage certification review templates",
                P.ScheduledReviews.ManageTemplates, P.Workspace.View, P.ScheduledReviews.View, P.SettingsReviewTemplates.Manage, P.SettingsReviewTemplates.View),
            Define(P.ScheduledReviews.ManageSchedules, "Scheduled Reviews", "Manage certification schedules",
                P.ScheduledReviews.ManageSchedules, P.Workspace.View, P.ScheduledReviews.View, P.SettingsReviewSchedules.Manage, P.SettingsReviewSchedules.View),
            Define(P.SettingsResponsibilities.View, "Settings / Responsibilities", "View responsibilities settings",
                P.SettingsResponsibilities.View, P.Workspace.View),
            Define(P.SettingsResponsibilities.Manage, "Settings / Responsibilities", "Manage responsibilities settings",
                P.SettingsResponsibilities.Manage, P.Workspace.View, P.SettingsResponsibilities.View),
            Define(P.SettingsReviewSchedules.View, "Settings / Review Schedules", "View review schedules settings",
                P.SettingsReviewSchedules.View, P.Workspace.View),
            Define(P.SettingsReviewSchedules.Manage, "Settings / Review Schedules", "Manage review schedules settings",
                P.SettingsReviewSchedules.Manage, P.Workspace.View, P.SettingsReviewSchedules.View),
            Define(P.SettingsReviewTemplates.View, "Settings / Review Templates", "View review templates settings",
                P.SettingsReviewTemplates.View, P.Workspace.View),
            Define(P.SettingsReviewTemplates.Manage, "Settings / Review Templates", "Manage review templates settings",
                P.SettingsReviewTemplates.Manage, P.Workspace.View, P.SettingsReviewTemplates.View),
            Define(P.SettingsAlertRules.View, "Settings / Alert Rules", "View alert rules settings",
                P.SettingsAlertRules.View, P.Workspace.View),
            Define(P.SettingsAlertRules.Manage, "Settings / Alert Rules", "Manage alert rules settings",
                P.SettingsAlertRules.Manage, P.Workspace.View, P.SettingsAlertRules.View),
            Define(P.SettingsDeviceCoverageRules.View, "Settings / Device Coverage Rules", "View device coverage rules settings",
                P.SettingsDeviceCoverageRules.View, P.Workspace.View),
            Define(P.SettingsDeviceCoverageRules.Manage, "Settings / Device Coverage Rules", "Manage device coverage rules settings",
                P.SettingsDeviceCoverageRules.Manage, P.Workspace.View, P.SettingsDeviceCoverageRules.View),
            Define(P.SettingsInactivityRules.View, "Settings / Inactivity Rules", "View inactivity rules settings",
                P.SettingsInactivityRules.View, P.Workspace.View),
            Define(P.SettingsInactivityRules.Manage, "Settings / Inactivity Rules", "Manage inactivity rules settings",
                P.SettingsInactivityRules.Manage, P.Workspace.View, P.SettingsInactivityRules.View),
            Define(P.SettingsPrivilegeCatalog.View, "Settings / Privilege Catalog", "View privilege catalog settings",
                P.SettingsPrivilegeCatalog.View, P.Workspace.View),
            Define(P.SettingsPrivilegeCatalog.Manage, "Settings / Privilege Catalog", "Manage privilege catalog settings",
                P.SettingsPrivilegeCatalog.Manage, P.Workspace.View, P.SettingsPrivilegeCatalog.View),
            Define(P.SettingsServiceAccountRules.View, "Settings / Service Account Rules", "View service account rules settings",
                P.SettingsServiceAccountRules.View, P.Workspace.View),
            Define(P.SettingsServiceAccountRules.Manage, "Settings / Service Account Rules", "Manage service account rules settings",
                P.SettingsServiceAccountRules.Manage, P.Workspace.View, P.SettingsServiceAccountRules.View),
            Define(P.SettingsSoftwareRules.View, "Settings / Software Rules", "View software rules settings",
                P.SettingsSoftwareRules.View, P.Workspace.View),
            Define(P.SettingsSoftwareRules.Manage, "Settings / Software Rules", "Manage software rules settings",
                P.SettingsSoftwareRules.Manage, P.Workspace.View, P.SettingsSoftwareRules.View),
            Define(P.SettingsEscalations.View, "Settings / Escalations", "View escalations settings",
                P.SettingsEscalations.View, P.Workspace.View),
            Define(P.SettingsEscalations.Manage, "Settings / Escalations", "Manage escalations settings",
                P.SettingsEscalations.Manage, P.Workspace.View, P.SettingsEscalations.View),
            Define(P.SettingsAssessmentIntegration.View, "Settings / Assessment Integration", "View assessment integration settings",
                P.SettingsAssessmentIntegration.View, P.Workspace.View),
            Define(P.SettingsAssessmentIntegration.Manage, "Settings / Assessment Integration", "Manage assessment integration settings",
                P.SettingsAssessmentIntegration.Manage, P.Workspace.View, P.SettingsAssessmentIntegration.View),
            Define(P.SettingsDataSources.View, "Settings / Data Sources", "View data sources settings",
                P.SettingsDataSources.View, P.Workspace.View),
            Define(P.SettingsDataSources.Manage, "Settings / Data Sources", "Manage data sources settings",
                P.SettingsDataSources.Manage, P.Workspace.View, P.SettingsDataSources.View),
            Define(P.Sources.ViewHealth, "Data Sources", "View source health and freshness",
                P.Sources.ViewHealth, P.Workspace.View),
            Define(P.Sources.Sync, "Data Sources", "Request source synchronization",
                P.Sources.Sync, P.Workspace.View, P.Sources.ViewHealth),
            Define(P.Sources.Configure, "Data Sources", "Configure source connectors without exposing credentials",
                P.Sources.Configure, P.Workspace.View, P.Sources.ViewHealth, P.SettingsDataSources.Manage, P.SettingsDataSources.View),
            Define(P.Sources.ViewTechnical, "Data Sources", "View restricted source diagnostics",
                P.Sources.ViewTechnical, P.Workspace.View, P.Sources.ViewHealth),
            Define(P.Audit.View, "Audit", "View Compliance Operations audit history",
                P.Audit.View, P.Workspace.View),
            Define(P.Audit.ViewTechnical, "Audit", "View restricted technical audit history",
                P.Audit.ViewTechnical, P.Workspace.View, P.Audit.View),
            Define(P.Audit.ViewAlertViewers, "Audit", "View Change Review viewer history",
                P.Audit.ViewAlertViewers, P.Workspace.View, P.Audit.View, P.ChangeReviews.View),
            Define(P.SavedViews.ManagePrivate, "Saved Views", "Manage own saved views",
                P.SavedViews.ManagePrivate, P.Workspace.View),
            Define(P.SavedViews.ViewShared, "Saved Views", "Use published target saved views",
                P.SavedViews.ViewShared, P.Workspace.View),
            Define(P.SavedViews.PublishShared, "Saved Views", "Publish a target shared view",
                P.SavedViews.PublishShared, P.Workspace.View, P.SavedViews.ViewShared),
            Define(P.SavedViews.ManageShared, "Saved Views", "Manage target shared views",
                P.SavedViews.ManageShared, P.Workspace.View, P.SavedViews.ViewShared),
            Define(P.AssessmentImport.Browse, "Assessment Import", "Browse eligible authorized outputs for manual import",
                P.AssessmentImport.Browse, P.Workspace.View, ArtyPermissions.Artifact.View, ArtyPermissions.Assessment.View),
            Define(P.AssessmentImport.Import, "Assessment Import", "Import exact snapshots through governed Assessment evidence",
                P.AssessmentImport.Import, P.Workspace.View, P.AssessmentImport.Browse, ArtyPermissions.Artifact.View, ArtyPermissions.Assessment.View, ArtyPermissions.Artifact.Reuse, ArtyPermissions.Assessment.Manage),
            Define(P.Vulnerability.ViewShell, "Vulnerability shell", "View the deferred Vulnerability Management shell",
                P.Vulnerability.ViewShell, P.Workspace.View),
        });

    private static readonly FrozenDictionary<string, CompliancePermissionDefinition> ByKey =
        Definitions.ToFrozenDictionary(value => value.Key, StringComparer.Ordinal);

    public static bool IsDefined(string? permission) =>
        permission is not null && ByKey.ContainsKey(permission);

    public static CompliancePermissionDefinition? Find(string? permission) =>
        permission is not null && ByKey.TryGetValue(permission, out var definition)
            ? definition : null;

    public static bool IsGranted(IEnumerable<string>? permissions, string? permission)
    {
        var definition = Find(permission);
        if (definition is null || permissions is null) return false;
        var granted = permissions.ToHashSet(StringComparer.Ordinal);
        return definition.RequiredPermissions.All(granted.Contains);
    }

    public static IReadOnlyList<string> EffectivePermissions(IEnumerable<string>? permissions)
    {
        var granted = (permissions ?? Array.Empty<string>()).ToHashSet(StringComparer.Ordinal);
        return Array.AsReadOnly(Definitions
            .Where(value => value.RequiredPermissions.All(granted.Contains))
            .Select(value => value.Key)
            .OrderBy(value => value, StringComparer.Ordinal)
            .ToArray());
    }

    // Invalid subject kinds never fall back to a generic workspace permission.
    public static string? SubjectView(string? subject) => subject switch
    {
        "Users" => P.Users.View,
        "Devices" => P.Devices.View,
        "Groups" => P.Groups.View,
        "PrivilegedAccess" => P.PrivilegedAccess.View,
        "ServiceAccounts" => P.ServiceAccounts.View,
        "Software" => P.Software.View,
        _ => null
    };

    public static string? SubjectReview(string? subject) => subject switch
    {
        "Users" => P.Users.ReviewChanges,
        "Devices" => P.Devices.ReviewChanges,
        "Groups" => P.Groups.ReviewChanges,
        "PrivilegedAccess" => P.PrivilegedAccess.ReviewChanges,
        "ServiceAccounts" => P.ServiceAccounts.ReviewChanges,
        "Software" => P.Software.ReviewChanges,
        _ => null
    };

    public static string? SubjectCertification(string? subject) => subject switch
    {
        "Users" => P.Users.Certify,
        "Devices" => P.Devices.Certify,
        "Groups" => P.Groups.Certify,
        "PrivilegedAccess" => P.PrivilegedAccess.Certify,
        "ServiceAccounts" => P.ServiceAccounts.Certify,
        "Software" => P.Software.Certify,
        _ => null
    };

    public static string? SubjectExport(string? subject) => subject switch
    {
        "Users" => P.Users.Export,
        "Devices" => P.Devices.Export,
        "Groups" => P.Groups.Export,
        "PrivilegedAccess" => P.PrivilegedAccess.Export,
        "ServiceAccounts" => P.ServiceAccounts.Export,
        "Software" => P.Software.Export,
        _ => null
    };

    public static string? SubjectTechnical(string? subject) => subject switch
    {
        "Users" => P.Users.ViewSourceDetails,
        "Devices" => P.Devices.ViewSourceDetails,
        "Groups" => P.Groups.ViewSourceDetails,
        "PrivilegedAccess" => P.PrivilegedAccess.ViewSourceDetails,
        "ServiceAccounts" => P.ServiceAccounts.ViewSourceDetails,
        "Software" => P.Software.ViewSourceDetails,
        _ => null
    };

    /// <summary>Apply this for each underlying record, not once for a mixed bulk request.
    /// Linked-work, ownership, OOS, concurrency, and immutable-snapshot checks remain
    /// the responsibility of the corresponding canonical domain operation.</summary>
    public static bool CanAccessSubject(
        IEnumerable<string>? permissions,
        string permission,
        string? subject)
    {
        var granted = (permissions ?? Array.Empty<string>()).ToHashSet(StringComparer.Ordinal);
        if (!IsGranted(granted, permission) || !IsGranted(granted, SubjectView(subject)))
            return false;

        if (permission is P.ChangeReviews.Approve or P.ChangeReviews.Decline
            or P.ChangeReviews.BulkApprove or P.ChangeReviews.ManageSupportCase)
            return IsGranted(granted, SubjectReview(subject));

        if (permission is P.ScheduledReviews.Execute or P.ScheduledReviews.BulkApprove
            or P.ScheduledReviews.Attest)
            return IsGranted(granted, SubjectCertification(subject));

        if (permission is P.ChangeReviews.Export or P.ScheduledReviews.Export)
            return IsGranted(granted, SubjectExport(subject));

        if (permission is P.ChangeReviews.ViewSourceEvidence or P.Audit.ViewTechnical)
            return IsGranted(granted, SubjectTechnical(subject));

        return permission is P.ChangeReviews.View or P.ScheduledReviews.View
            or P.AssessmentImport.Browse or P.AssessmentImport.Import
            or P.Audit.View or P.Audit.ViewAlertViewers;
    }

    private static CompliancePermissionDefinition Define(
        string key, string area, string label, params string[] required) =>
        new(key, area, label, Array.AsReadOnly(required));
}
