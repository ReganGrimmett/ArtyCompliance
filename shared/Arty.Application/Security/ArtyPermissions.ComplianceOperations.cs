namespace Arty.Application.Security;

public static partial class ArtyPermissions
{
    public static class ComplianceOperations
    {
        public static class Workspace
        {
            public const string View = "compliance.operations.view";
            public const string ViewPortfolio = "compliance.operations.portfolio.view";
            public const string ViewProviderSelf = "compliance.operations.provider-self.view";
        }

        public static class Users
        {
            public const string View = "compliance.operations.inventory.users.view";
            public const string Export = "compliance.operations.inventory.users.export";
            public const string Govern = "compliance.operations.inventory.users.govern";
            public const string Classify = "compliance.operations.inventory.users.classify";
            public const string ReviewChanges = "compliance.operations.inventory.users.review-changes";
            public const string ViewSourceDetails = "compliance.operations.inventory.users.source-details.view";
            public const string Certify = "compliance.operations.inventory.users.certify";
        }

        public static class Devices
        {
            public const string View = "compliance.operations.inventory.devices.view";
            public const string Export = "compliance.operations.inventory.devices.export";
            public const string Govern = "compliance.operations.inventory.devices.govern";
            public const string Classify = "compliance.operations.inventory.devices.classify";
            public const string Reconcile = "compliance.operations.inventory.devices.reconcile";
            public const string ReviewChanges = "compliance.operations.inventory.devices.review-changes";
            public const string ViewSourceDetails = "compliance.operations.inventory.devices.source-details.view";
            public const string Certify = "compliance.operations.inventory.devices.certify";
        }

        public static class Groups
        {
            public const string View = "compliance.operations.inventory.groups.view";
            public const string Export = "compliance.operations.inventory.groups.export";
            public const string ReviewChanges = "compliance.operations.inventory.groups.review-changes";
            public const string ViewSourceDetails = "compliance.operations.inventory.groups.source-details.view";
            public const string Certify = "compliance.operations.inventory.groups.certify";
        }

        public static class PrivilegedAccess
        {
            public const string View = "compliance.operations.inventory.privileged-access.view";
            public const string Export = "compliance.operations.inventory.privileged-access.export";
            public const string ReviewChanges = "compliance.operations.inventory.privileged-access.review-changes";
            public const string ViewSourceDetails = "compliance.operations.inventory.privileged-access.source-details.view";
            public const string Certify = "compliance.operations.inventory.privileged-access.certify";
        }

        public static class ServiceAccounts
        {
            public const string View = "compliance.operations.inventory.service-accounts.view";
            public const string Export = "compliance.operations.inventory.service-accounts.export";
            public const string Govern = "compliance.operations.inventory.service-accounts.govern";
            public const string Confirm = "compliance.operations.inventory.service-accounts.confirm";
            public const string Exclude = "compliance.operations.inventory.service-accounts.exclude";
            public const string ReviewChanges = "compliance.operations.inventory.service-accounts.review-changes";
            public const string ViewSourceDetails = "compliance.operations.inventory.service-accounts.source-details.view";
            public const string Certify = "compliance.operations.inventory.service-accounts.certify";
        }

        public static class Software
        {
            public const string View = "compliance.operations.inventory.software.view";
            public const string Export = "compliance.operations.inventory.software.export";
            public const string AuthorizeProduct = "compliance.operations.inventory.software.authorize-product";
            public const string AuthorizeVersion = "compliance.operations.inventory.software.authorize-version";
            public const string MarkUnauthorized = "compliance.operations.inventory.software.mark-unauthorized";
            public const string ReviewChanges = "compliance.operations.inventory.software.review-changes";
            public const string ViewSourceDetails = "compliance.operations.inventory.software.source-details.view";
            public const string Certify = "compliance.operations.inventory.software.certify";
        }

        public static class Inventory
        {
            public const string ViewOverview = "compliance.operations.inventory.overview.view";
        }

        public static class ChangeReviews
        {
            public const string View = "compliance.operations.change-reviews.view";
            public const string Export = "compliance.operations.change-reviews.export";
            public const string ViewSourceEvidence = "compliance.operations.change-reviews.source-evidence.view";
            public const string Approve = "compliance.operations.change-reviews.approve";
            public const string Decline = "compliance.operations.change-reviews.decline";
            public const string BulkApprove = "compliance.operations.change-reviews.bulk-approve";
            public const string ManageSupportCase = "compliance.operations.change-reviews.support-case.manage";
        }

        public static class ScheduledReviews
        {
            public const string View = "compliance.operations.scheduled-reviews.view";
            public const string Export = "compliance.operations.scheduled-reviews.export";
            public const string Execute = "compliance.operations.scheduled-reviews.execute";
            public const string BulkApprove = "compliance.operations.scheduled-reviews.bulk-approve";
            public const string Attest = "compliance.operations.scheduled-reviews.attest";
            public const string ManageTemplates = "compliance.operations.scheduled-reviews.templates.manage";
            public const string ManageSchedules = "compliance.operations.scheduled-reviews.schedules.manage";
        }

        public static class SettingsResponsibilities
        {
            public const string View = "compliance.operations.settings.responsibilities.view";
            public const string Manage = "compliance.operations.settings.responsibilities.manage";
        }

        public static class SettingsReviewSchedules
        {
            public const string View = "compliance.operations.settings.review-schedules.view";
            public const string Manage = "compliance.operations.settings.review-schedules.manage";
        }

        public static class SettingsReviewTemplates
        {
            public const string View = "compliance.operations.settings.review-templates.view";
            public const string Manage = "compliance.operations.settings.review-templates.manage";
        }

        public static class SettingsAlertRules
        {
            public const string View = "compliance.operations.settings.alert-rules.view";
            public const string Manage = "compliance.operations.settings.alert-rules.manage";
        }

        public static class SettingsDeviceCoverageRules
        {
            public const string View = "compliance.operations.settings.device-coverage-rules.view";
            public const string Manage = "compliance.operations.settings.device-coverage-rules.manage";
        }

        public static class SettingsInactivityRules
        {
            public const string View = "compliance.operations.settings.inactivity-rules.view";
            public const string Manage = "compliance.operations.settings.inactivity-rules.manage";
        }

        public static class SettingsPrivilegeCatalog
        {
            public const string View = "compliance.operations.settings.privilege-catalog.view";
            public const string Manage = "compliance.operations.settings.privilege-catalog.manage";
        }

        public static class SettingsServiceAccountRules
        {
            public const string View = "compliance.operations.settings.service-account-rules.view";
            public const string Manage = "compliance.operations.settings.service-account-rules.manage";
        }

        public static class SettingsSoftwareRules
        {
            public const string View = "compliance.operations.settings.software-rules.view";
            public const string Manage = "compliance.operations.settings.software-rules.manage";
        }

        public static class SettingsEscalations
        {
            public const string View = "compliance.operations.settings.escalations.view";
            public const string Manage = "compliance.operations.settings.escalations.manage";
        }

        public static class SettingsAssessmentIntegration
        {
            public const string View = "compliance.operations.settings.assessment-integration.view";
            public const string Manage = "compliance.operations.settings.assessment-integration.manage";
        }

        public static class SettingsDataSources
        {
            public const string View = "compliance.operations.settings.data-sources.view";
            public const string Manage = "compliance.operations.settings.data-sources.manage";
        }

        public static class Sources
        {
            public const string ViewHealth = "compliance.operations.sources.health.view";
            public const string Sync = "compliance.operations.sources.sync";
            public const string Configure = "compliance.operations.sources.configure";
            public const string ViewTechnical = "compliance.operations.sources.technical.view";
        }

        public static class Audit
        {
            public const string View = "compliance.operations.audit.view";
            public const string ViewTechnical = "compliance.operations.audit.technical.view";
            public const string ViewAlertViewers = "compliance.operations.audit.alert-viewers.view";
        }

        public static class SavedViews
        {
            public const string ManagePrivate = "compliance.operations.saved-views.private.manage";
            public const string ViewShared = "compliance.operations.saved-views.shared.view";
            public const string PublishShared = "compliance.operations.saved-views.shared.publish";
            public const string ManageShared = "compliance.operations.saved-views.shared.manage";
        }

        public static class AssessmentImport
        {
            public const string Browse = "compliance.operations.assessment-import.browse";
            public const string Import = "compliance.operations.assessment-import.import";
        }

        public static class Vulnerability
        {
            public const string ViewShell = "compliance.operations.vulnerability.shell.view";
        }

    }
}
