namespace Arty.Application.Security;

public static partial class ArtyPermissions
{
    public static class Organization
    {
        public const string View =
            "organization.view";

        public const string Manage =
            "organization.manage";
    }

    public static class Users
    {
        public const string View =
            "users.view";

        public const string Manage =
            "users.manage";
    }

    public static class Assessment
    {
        public const string View =
            "assessment.view";

        public const string Create =
            "assessment.create";

        public const string Manage =
            "assessment.manage";
    }

    public static class Framework
    {
        public const string View =
            "framework.view";

        public const string Manage =
            "framework.manage";

        public const string Publish =
            "framework.publish";
    }

    public static class Artifact
    {
        public const string View =
            "artifact.view";

        public const string Upload =
            "artifact.upload";

        public const string Review =
            "artifact.review";

        public const string Approve =
            "artifact.approve";

        public const string Download =
            "artifact.download";

        public const string Reuse =
            "artifact.reuse";

        public const string GovernanceManage =
            "artifact.governance.manage";

        public const string RetentionManage =
            "artifact.retention.manage";

        public const string Finalize =
            "artifact.finalize";
    }

    public static class Technology
    {
        public const string View =
            "technology.view";

        public const string Manage =
            "technology.manage";
    }
    public static class Report
    {
        public const string View =
            "report.view";

        public const string Export =
            "report.export";
    }

    public static class Document
    {
        public const string View =
            "document.view";

        public const string Create =
            "document.create";

        public const string Manage =
            "document.manage";

        public const string Upload =
            "document.upload";

        public const string Review =
            "document.review";

        public const string Approve =
            "document.approve";

        public const string Finalize =
            "document.finalize";

        public const string Export =
            "document.export";

        public const string ManageTemplates =
            "document.templates.manage";
    }
    public static class Ssp
    {
        public const string View =
            "ssp.view";

        public const string Edit =
            "ssp.edit";

        public const string Generate =
            "ssp.generate";

        public const string Review =
            "ssp.review";

        public const string Approve =
            "ssp.approve";

        public const string Finalize =
            "ssp.finalize";
    }

    public static class Assurance
    {
        public const string View =
            "assurance.view";

        public const string Comment =
            "assurance.comment";

        public const string Review =
            "assurance.review";

        public const string Manage =
            "assurance.manage";

        public const string ManageGrants =
            "assurance.grants.manage";
    }
    public static class Poam    {
        public const string View =
            "poam.view";

        public const string Create =
            "poam.create";

        public const string Manage =
            "poam.manage";

        public const string Validate =
            "poam.validate";

        public const string Close =
            "poam.close";
    }

    public static class Finding
    {
        public const string View =
            "finding.view";

        public const string Create =
            "finding.create";

        public const string Manage =
            "finding.manage";

        public const string Review =
            "finding.review";

        public const string Close =
            "finding.close";
    }
    public static class Calendar
    {
        public const string View =
            "calendar.view";

        public const string Create =
            "calendar.create";

        public const string Manage =
            "calendar.manage";
    }

    public static class Work
    {
        public const string View =
            "work.view";

        public const string Create =
            "work.create";

        public const string Manage =
            "work.manage";

        public const string Assign =
            "work.assign";
    }

    public static class Applicability
    {
        public const string View =
            "applicability.view";

        public const string ManageCatalog =
            "applicability.catalog.manage";

        public const string ManageScope =
            "applicability.scope.manage";

        public const string ManageSettings =
            "applicability.settings.manage";
    }
    public static class AssessmentExecution
    {
        public const string View =
            "assessment.execution.view";

        public const string Edit =
            "assessment.execution.edit";

        public const string Determine =
            "assessment.execution.determine";
    }
    public static class Artimation
    {
        /*
         * Legacy Step 176 permissions remain defined during the
         * granular authorization transition. New Step 241
         * endpoints and capabilities must use the permission
         * groups below.
         */
        public const string View =
            "artimation.view";

        public const string Execute =
            "artimation.execute";

        public const string Manage =
            "artimation.manage";

        public const string Cancel =
            "artimation.cancel";

        public static class Automation
        {
            public const string View =
                "artimation.automation.view";

            public const string Edit =
                "artimation.automation.edit";

            public const string Publish =
                "artimation.automation.publish";

            public const string Activate =
                "artimation.automation.activate";

            public const string Deactivate =
                "artimation.automation.deactivate";
        }

        public static class Script
        {
            public const string View =
                "artimation.script.view";

            public const string Create =
                "artimation.script.create";

            public const string Edit =
                "artimation.script.edit";

            public const string Validate =
                "artimation.script.validate";

            public const string Test =
                "artimation.script.test";

            public const string Publish =
                "artimation.script.publish";

            public const string Retire =
                "artimation.script.retire";

            public const string Execute =
                "artimation.script.execute";
        }

        public static class Connection
        {
            public const string View = "artimation.connection.view";
            public const string Create = "artimation.connection.create";
            public const string Validate = "artimation.connection.validate";
            public const string Publish = "artimation.connection.publish";
            public const string Activate = "artimation.connection.activate";
            public const string Disable = "artimation.connection.disable";
            public const string Retire = "artimation.connection.retire";
        }
        public static class Validation
        {
            public const string Manage =
                "artimation.validation.manage";

            public const string Test =
                "artimation.validation.test";
        }

        public static class Schedule
        {
            public const string Manage =
                "artimation.schedule.manage";

            public const string Pause =
                "artimation.schedule.pause";

            public const string Resume =
                "artimation.schedule.resume";
        }

        public static class Collection
        {
            public const string Collect =
                "artimation.collect";

            public const string BulkCollect =
                "artimation.collect.bulk";
        }

        public static class Runs
        {
            public const string View =
                "artimation.runs.view";

            public const string ViewDiagnostics =
                "artimation.runs.diagnostics.view";

            public const string Cancel =
                "artimation.runs.cancel";

            public const string Retry =
                "artimation.runs.retry";

            public const string Rerun =
                "artimation.runs.rerun";
        }

        // STEP241D5EC_REVIEW_PERMISSION_SYMBOLS
        public static class HumanReview
        {
            public const string View = "artimation.human-review.view";
            public const string Continue = "artimation.human-review.continue";
            public const string Reject = "artimation.human-review.reject";
        }

        public static class Evidence
        {
            public const string View =
                "artimation.evidence.view";

            public const string Download =
                "artimation.evidence.download";
        }

        public static class Audit
        {
            public const string View =
                "artimation.audit.view";

            public const string Export =
                "artimation.audit.export";
        }

        public static class Runner
        {
            public const string Admin =
                "artimation.runner.admin";
        }
    }

    public static class Readiness
    {
        public const string View =
            "readiness.view";

        public const string Recalculate =
            "readiness.recalculate";
    }

public static IReadOnlyList<string> All { get; } =
        new[]
        {
            Organization.View,
            Organization.Manage,

            Users.View,
            Users.Manage,

            Assessment.View,
            Assessment.Create,
            Assessment.Manage,

            Framework.View,
            Framework.Manage,
            Framework.Publish,

            Artifact.View,
            Artifact.Upload,
            Artifact.Review,
            Artifact.Approve,
            Artifact.Download,
            Artifact.Reuse,
            Artifact.GovernanceManage,
            Artifact.RetentionManage,
            Artifact.Finalize,

            Technology.View,
            Technology.Manage,

            Report.View,
            Report.Export,

            Search.View,

            Notification.View,
            Notification.Manage,

            Productivity.View,
            Productivity.Manage,

            Integration.View,
            Integration.Import,
            ProviderOperations.View,
            ProviderOperations.Manage,
            Authority.Transfer,
            Replica.Manage,
            Replica.Reconcile,
            Deployment.View,
            Deployment.Manage,
            Storage.Manage,

            Document.View,
            Document.Create,
            Document.Manage,
            Document.Upload,
            Document.Review,
            Document.Approve,
            Document.Finalize,
            Document.Export,
            Document.ManageTemplates,

            Ssp.View,
            Ssp.Edit,
            Ssp.Generate,
            Ssp.Review,
            Ssp.Approve,
            Ssp.Finalize,
            Assurance.View,
            Assurance.Comment,
            Assurance.Review,
            Assurance.Manage,
            Assurance.ManageGrants,

            Finding.View,
            Finding.Create,
            Finding.Manage,
            Finding.Review,
            Finding.Close,

            Poam.View,
            Poam.Create,
            Poam.Manage,
            Poam.Validate,
            Poam.Close,

            Calendar.View,
            Calendar.Create,
            Calendar.Manage,

            Work.View,
            Work.Create,
            Work.Manage,
            Work.Assign,

            Applicability.View,
            Applicability.ManageCatalog,
            Applicability.ManageScope,
            Applicability.ManageSettings,
            AssessmentExecution.View,
            AssessmentExecution.Edit,
            AssessmentExecution.Determine,
            AssessmentObjective.View,
            AssessmentObjective.EditPreparationStatus,
            AssessmentObjective.EditTrendingDetermination,
            AssessmentObjective.EditImplementationStatement,
            AssessmentObjective.EditSummaryNotes,
            AssessmentObjective.EditC3PaoEvidenceStatus,
            AssessmentObjective.SetFinalDetermination,
            AssessmentObjective.EditC3PaoAssessmentNotes,
            AssessmentObjective.ViewHistory,
            Artimation.View,
            Artimation.Execute,
            Artimation.Manage,
            Artimation.Cancel,

            Artimation.Automation.View,
            Artimation.Automation.Edit,
            Artimation.Automation.Publish,
            Artimation.Automation.Activate,
            Artimation.Automation.Deactivate,

            Artimation.Script.View,
            Artimation.Script.Create,
            Artimation.Script.Edit,
            Artimation.Script.Validate,
            Artimation.Script.Test,
            Artimation.Script.Publish,
            Artimation.Script.Retire,
            Artimation.Script.Execute,

            Artimation.Connection.View,
            Artimation.Connection.Create,
            Artimation.Connection.Validate,
            Artimation.Connection.Publish,
            Artimation.Connection.Activate,
            Artimation.Connection.Disable,
            Artimation.Connection.Retire,
            Artimation.Validation.Manage,
            Artimation.Validation.Test,

            Artimation.Schedule.Manage,
            Artimation.Schedule.Pause,
            Artimation.Schedule.Resume,

            Artimation.Collection.Collect,
            Artimation.Collection.BulkCollect,

            Artimation.Runs.View,
            Artimation.Runs.ViewDiagnostics,
            Artimation.Runs.Cancel,
            Artimation.Runs.Retry,
            Artimation.Runs.Rerun,

            Artimation.HumanReview.View,
            Artimation.HumanReview.Continue,
            Artimation.HumanReview.Reject,

            Artimation.Evidence.View,
            Artimation.Evidence.Download,

            Artimation.Audit.View,
            Artimation.Audit.Export,

            Artimation.Runner.Admin,

            ComplianceOperations.Workspace.View,
            ComplianceOperations.Workspace.ViewPortfolio,
            ComplianceOperations.Workspace.ViewProviderSelf,
            ComplianceOperations.Users.View,
            ComplianceOperations.Users.Export,
            ComplianceOperations.Users.Govern,
            ComplianceOperations.Users.Classify,
            ComplianceOperations.Users.ReviewChanges,
            ComplianceOperations.Users.ViewSourceDetails,
            ComplianceOperations.Users.Certify,
            ComplianceOperations.Devices.View,
            ComplianceOperations.Devices.Export,
            ComplianceOperations.Devices.Govern,
            ComplianceOperations.Devices.Classify,
            ComplianceOperations.Devices.Reconcile,
            ComplianceOperations.Devices.ReviewChanges,
            ComplianceOperations.Devices.ViewSourceDetails,
            ComplianceOperations.Devices.Certify,
            ComplianceOperations.Groups.View,
            ComplianceOperations.Groups.Export,
            ComplianceOperations.Groups.ReviewChanges,
            ComplianceOperations.Groups.ViewSourceDetails,
            ComplianceOperations.Groups.Certify,
            ComplianceOperations.PrivilegedAccess.View,
            ComplianceOperations.PrivilegedAccess.Export,
            ComplianceOperations.PrivilegedAccess.ReviewChanges,
            ComplianceOperations.PrivilegedAccess.ViewSourceDetails,
            ComplianceOperations.PrivilegedAccess.Certify,
            ComplianceOperations.ServiceAccounts.View,
            ComplianceOperations.ServiceAccounts.Export,
            ComplianceOperations.ServiceAccounts.Govern,
            ComplianceOperations.ServiceAccounts.Confirm,
            ComplianceOperations.ServiceAccounts.Exclude,
            ComplianceOperations.ServiceAccounts.ReviewChanges,
            ComplianceOperations.ServiceAccounts.ViewSourceDetails,
            ComplianceOperations.ServiceAccounts.Certify,
            ComplianceOperations.Software.View,
            ComplianceOperations.Software.Export,
            ComplianceOperations.Software.AuthorizeProduct,
            ComplianceOperations.Software.AuthorizeVersion,
            ComplianceOperations.Software.MarkUnauthorized,
            ComplianceOperations.Software.ReviewChanges,
            ComplianceOperations.Software.ViewSourceDetails,
            ComplianceOperations.Software.Certify,
            ComplianceOperations.Inventory.ViewOverview,
            ComplianceOperations.ChangeReviews.View,
            ComplianceOperations.ChangeReviews.Export,
            ComplianceOperations.ChangeReviews.ViewSourceEvidence,
            ComplianceOperations.ChangeReviews.Approve,
            ComplianceOperations.ChangeReviews.Decline,
            ComplianceOperations.ChangeReviews.BulkApprove,
            ComplianceOperations.ChangeReviews.ManageSupportCase,
            ComplianceOperations.ScheduledReviews.View,
            ComplianceOperations.ScheduledReviews.Export,
            ComplianceOperations.ScheduledReviews.Execute,
            ComplianceOperations.ScheduledReviews.BulkApprove,
            ComplianceOperations.ScheduledReviews.Attest,
            ComplianceOperations.ScheduledReviews.ManageTemplates,
            ComplianceOperations.ScheduledReviews.ManageSchedules,
            ComplianceOperations.SettingsResponsibilities.View,
            ComplianceOperations.SettingsResponsibilities.Manage,
            ComplianceOperations.SettingsReviewSchedules.View,
            ComplianceOperations.SettingsReviewSchedules.Manage,
            ComplianceOperations.SettingsReviewTemplates.View,
            ComplianceOperations.SettingsReviewTemplates.Manage,
            ComplianceOperations.SettingsAlertRules.View,
            ComplianceOperations.SettingsAlertRules.Manage,
            ComplianceOperations.SettingsDeviceCoverageRules.View,
            ComplianceOperations.SettingsDeviceCoverageRules.Manage,
            ComplianceOperations.SettingsInactivityRules.View,
            ComplianceOperations.SettingsInactivityRules.Manage,
            ComplianceOperations.SettingsPrivilegeCatalog.View,
            ComplianceOperations.SettingsPrivilegeCatalog.Manage,
            ComplianceOperations.SettingsServiceAccountRules.View,
            ComplianceOperations.SettingsServiceAccountRules.Manage,
            ComplianceOperations.SettingsSoftwareRules.View,
            ComplianceOperations.SettingsSoftwareRules.Manage,
            ComplianceOperations.SettingsEscalations.View,
            ComplianceOperations.SettingsEscalations.Manage,
            ComplianceOperations.SettingsAssessmentIntegration.View,
            ComplianceOperations.SettingsAssessmentIntegration.Manage,
            ComplianceOperations.SettingsDataSources.View,
            ComplianceOperations.SettingsDataSources.Manage,
            ComplianceOperations.Sources.ViewHealth,
            ComplianceOperations.Sources.Sync,
            ComplianceOperations.Sources.Configure,
            ComplianceOperations.Sources.ViewTechnical,
            ComplianceOperations.Audit.View,
            ComplianceOperations.Audit.ViewTechnical,
            ComplianceOperations.Audit.ViewAlertViewers,
            ComplianceOperations.SavedViews.ManagePrivate,
            ComplianceOperations.SavedViews.ViewShared,
            ComplianceOperations.SavedViews.PublishShared,
            ComplianceOperations.SavedViews.ManageShared,
            ComplianceOperations.AssessmentImport.Browse,
            ComplianceOperations.AssessmentImport.Import,
            ComplianceOperations.Vulnerability.ViewShell,

            Readiness.View,
            Readiness.Recalculate,
        };

    private static readonly HashSet<string>
        KnownPermissions =
            new(
                All,
                StringComparer.Ordinal);

    public static bool IsDefined(
        string? permission)
    {
        return
            !string.IsNullOrWhiteSpace(
                permission) &&
            KnownPermissions.Contains(
                permission);
    }
}
