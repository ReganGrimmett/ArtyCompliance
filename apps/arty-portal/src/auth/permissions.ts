export const artyPermissions = {
  deploymentView: 'deployment.view',
  deploymentManage: 'deployment.manage',
  storageManage: 'storage.manage',
  complianceWorkspaceView: 'compliance.operations.view',
  complianceWorkspaceViewPortfolio: 'compliance.operations.portfolio.view',
  complianceWorkspaceViewProviderSelf: 'compliance.operations.provider-self.view',
  providerOperationsView: 'provider.operations.view',
  complianceUsersView: 'compliance.operations.inventory.users.view',
  complianceUsersExport: 'compliance.operations.inventory.users.export',
  complianceUsersGovern: 'compliance.operations.inventory.users.govern',
  complianceUsersClassify: 'compliance.operations.inventory.users.classify',
  complianceUsersReviewChanges: 'compliance.operations.inventory.users.review-changes',
  complianceUsersViewSourceDetails: 'compliance.operations.inventory.users.source-details.view',
  complianceUsersCertify: 'compliance.operations.inventory.users.certify',
  complianceDevicesView: 'compliance.operations.inventory.devices.view',
  complianceDevicesExport: 'compliance.operations.inventory.devices.export',
  complianceDevicesGovern: 'compliance.operations.inventory.devices.govern',
  complianceDevicesClassify: 'compliance.operations.inventory.devices.classify',
  complianceDevicesReconcile: 'compliance.operations.inventory.devices.reconcile',
  complianceDevicesReviewChanges: 'compliance.operations.inventory.devices.review-changes',
  complianceDevicesViewSourceDetails: 'compliance.operations.inventory.devices.source-details.view',
  complianceDevicesCertify: 'compliance.operations.inventory.devices.certify',
  complianceGroupsView: 'compliance.operations.inventory.groups.view',
  complianceGroupsExport: 'compliance.operations.inventory.groups.export',
  complianceGroupsReviewChanges: 'compliance.operations.inventory.groups.review-changes',
  complianceGroupsViewSourceDetails: 'compliance.operations.inventory.groups.source-details.view',
  complianceGroupsCertify: 'compliance.operations.inventory.groups.certify',
  compliancePrivilegedAccessView: 'compliance.operations.inventory.privileged-access.view',
  compliancePrivilegedAccessExport: 'compliance.operations.inventory.privileged-access.export',
  compliancePrivilegedAccessReviewChanges: 'compliance.operations.inventory.privileged-access.review-changes',
  compliancePrivilegedAccessViewSourceDetails: 'compliance.operations.inventory.privileged-access.source-details.view',
  compliancePrivilegedAccessCertify: 'compliance.operations.inventory.privileged-access.certify',
  complianceServiceAccountsView: 'compliance.operations.inventory.service-accounts.view',
  complianceServiceAccountsExport: 'compliance.operations.inventory.service-accounts.export',
  complianceServiceAccountsGovern: 'compliance.operations.inventory.service-accounts.govern',
  complianceServiceAccountsConfirm: 'compliance.operations.inventory.service-accounts.confirm',
  complianceServiceAccountsExclude: 'compliance.operations.inventory.service-accounts.exclude',
  complianceServiceAccountsReviewChanges: 'compliance.operations.inventory.service-accounts.review-changes',
  complianceServiceAccountsViewSourceDetails: 'compliance.operations.inventory.service-accounts.source-details.view',
  complianceServiceAccountsCertify: 'compliance.operations.inventory.service-accounts.certify',
  complianceSoftwareView: 'compliance.operations.inventory.software.view',
  complianceSoftwareExport: 'compliance.operations.inventory.software.export',
  complianceSoftwareAuthorizeProduct: 'compliance.operations.inventory.software.authorize-product',
  complianceSoftwareAuthorizeVersion: 'compliance.operations.inventory.software.authorize-version',
  complianceSoftwareMarkUnauthorized: 'compliance.operations.inventory.software.mark-unauthorized',
  complianceSoftwareReviewChanges: 'compliance.operations.inventory.software.review-changes',
  complianceSoftwareViewSourceDetails: 'compliance.operations.inventory.software.source-details.view',
  complianceSoftwareCertify: 'compliance.operations.inventory.software.certify',
  complianceInventoryViewOverview: 'compliance.operations.inventory.overview.view',
  complianceChangeReviewsView: 'compliance.operations.change-reviews.view',
  complianceChangeReviewsExport: 'compliance.operations.change-reviews.export',
  complianceChangeReviewsViewSourceEvidence: 'compliance.operations.change-reviews.source-evidence.view',
  complianceChangeReviewsApprove: 'compliance.operations.change-reviews.approve',
  complianceChangeReviewsDecline: 'compliance.operations.change-reviews.decline',
  complianceChangeReviewsBulkApprove: 'compliance.operations.change-reviews.bulk-approve',
  complianceChangeReviewsManageSupportCase: 'compliance.operations.change-reviews.support-case.manage',
  complianceScheduledReviewsView: 'compliance.operations.scheduled-reviews.view',
  complianceScheduledReviewsExport: 'compliance.operations.scheduled-reviews.export',
  complianceScheduledReviewsExecute: 'compliance.operations.scheduled-reviews.execute',
  complianceScheduledReviewsBulkApprove: 'compliance.operations.scheduled-reviews.bulk-approve',
  complianceScheduledReviewsAttest: 'compliance.operations.scheduled-reviews.attest',
  complianceScheduledReviewsManageTemplates: 'compliance.operations.scheduled-reviews.templates.manage',
  complianceScheduledReviewsManageSchedules: 'compliance.operations.scheduled-reviews.schedules.manage',
  complianceSettingsResponsibilitiesView: 'compliance.operations.settings.responsibilities.view',
  complianceSettingsResponsibilitiesManage: 'compliance.operations.settings.responsibilities.manage',
  complianceSettingsReviewSchedulesView: 'compliance.operations.settings.review-schedules.view',
  complianceSettingsReviewSchedulesManage: 'compliance.operations.settings.review-schedules.manage',
  complianceSettingsReviewTemplatesView: 'compliance.operations.settings.review-templates.view',
  complianceSettingsReviewTemplatesManage: 'compliance.operations.settings.review-templates.manage',
  complianceSettingsAlertRulesView: 'compliance.operations.settings.alert-rules.view',
  complianceSettingsAlertRulesManage: 'compliance.operations.settings.alert-rules.manage',
  complianceSettingsDeviceCoverageRulesView: 'compliance.operations.settings.device-coverage-rules.view',
  complianceSettingsDeviceCoverageRulesManage: 'compliance.operations.settings.device-coverage-rules.manage',
  complianceSettingsInactivityRulesView: 'compliance.operations.settings.inactivity-rules.view',
  complianceSettingsInactivityRulesManage: 'compliance.operations.settings.inactivity-rules.manage',
  complianceSettingsPrivilegeCatalogView: 'compliance.operations.settings.privilege-catalog.view',
  complianceSettingsPrivilegeCatalogManage: 'compliance.operations.settings.privilege-catalog.manage',
  complianceSettingsServiceAccountRulesView: 'compliance.operations.settings.service-account-rules.view',
  complianceSettingsServiceAccountRulesManage: 'compliance.operations.settings.service-account-rules.manage',
  complianceSettingsSoftwareRulesView: 'compliance.operations.settings.software-rules.view',
  complianceSettingsSoftwareRulesManage: 'compliance.operations.settings.software-rules.manage',
  complianceSettingsEscalationsView: 'compliance.operations.settings.escalations.view',
  complianceSettingsEscalationsManage: 'compliance.operations.settings.escalations.manage',
  complianceSettingsAssessmentIntegrationView: 'compliance.operations.settings.assessment-integration.view',
  complianceSettingsAssessmentIntegrationManage: 'compliance.operations.settings.assessment-integration.manage',
  complianceSettingsDataSourcesView: 'compliance.operations.settings.data-sources.view',
  complianceSettingsDataSourcesManage: 'compliance.operations.settings.data-sources.manage',
  complianceSourcesViewHealth: 'compliance.operations.sources.health.view',
  complianceSourcesSync: 'compliance.operations.sources.sync',
  complianceSourcesConfigure: 'compliance.operations.sources.configure',
  complianceSourcesViewTechnical: 'compliance.operations.sources.technical.view',
  complianceAuditView: 'compliance.operations.audit.view',
  complianceAuditViewTechnical: 'compliance.operations.audit.technical.view',
  complianceAuditViewAlertViewers: 'compliance.operations.audit.alert-viewers.view',
  complianceSavedViewsManagePrivate: 'compliance.operations.saved-views.private.manage',
  complianceSavedViewsViewShared: 'compliance.operations.saved-views.shared.view',
  complianceSavedViewsPublishShared: 'compliance.operations.saved-views.shared.publish',
  complianceSavedViewsManageShared: 'compliance.operations.saved-views.shared.manage',
  complianceAssessmentImportBrowse: 'compliance.operations.assessment-import.browse',
  complianceAssessmentImportImport: 'compliance.operations.assessment-import.import',
  complianceVulnerabilityViewShell: 'compliance.operations.vulnerability.shell.view',

  organizationView:
    'organization.view',

  organizationManage:
    'organization.manage',

  usersView:
    'users.view',

  usersManage:
    'users.manage',

  assessmentView:
    'assessment.view',

  frameworkView:
    'framework.view',

  frameworkManage:
    'framework.manage',

  frameworkPublish:
    'framework.publish',

  assessmentCreate:
    'assessment.create',

  assessmentManage:
    'assessment.manage',

  assessmentExecutionView:
    'assessment.execution.view',

  assessmentExecutionEdit:
    'assessment.execution.edit',

  assessmentExecutionDetermine:
    'assessment.execution.determine',

  findingView:
    'finding.view',
  findingCreate:
    'finding.create',
  findingManage:
    'finding.manage',
  findingReview:
    'finding.review',
  findingClose:
    'finding.close',

  poamView:
    'poam.view',
  poamCreate:
    'poam.create',
  poamManage:
    'poam.manage',
  poamValidate:
    'poam.validate',
  poamClose:
    'poam.close',

  workView: 'work.view',
  workCreate: 'work.create',
  workManage: 'work.manage',
  workAssign: 'work.assign',

  artifactView:
    'artifact.view',

  artifactUpload:
    'artifact.upload',

  artifactReview:
    'artifact.review',

  artifactApprove:
    'artifact.approve',
  artifactDownload:
    'artifact.download',

  artifactReuse:
    'artifact.reuse',

  artifactGovernanceManage:
    'artifact.governance.manage',

  artifactRetentionManage:
    'artifact.retention.manage',

  artifactFinalize:
    'artifact.finalize',

  applicabilityView:
    'applicability.view',

  applicabilityCatalogManage:
    'applicability.catalog.manage',

  applicabilityScopeManage:
    'applicability.scope.manage',

  applicabilitySettingsManage:
    'applicability.settings.manage',

  reportView:
    'report.view',

  reportExport:
    'report.export',
  artimationAutomationView:
    'artimation.automation.view',

  artimationAutomationEdit:
    'artimation.automation.edit',

  artimationAutomationPublish:
    'artimation.automation.publish',

  artimationAutomationActivate:
    'artimation.automation.activate',

  artimationAutomationDeactivate:
    'artimation.automation.deactivate',

  artimationScriptView:
    'artimation.script.view',

  artimationScriptCreate: 'artimation.script.create',
  artimationScriptValidate: 'artimation.script.validate',
  artimationScriptTest: 'artimation.script.test',
  artimationScriptPublish: 'artimation.script.publish',
  artimationScriptRetire: 'artimation.script.retire',
  artimationScriptEdit:
    'artimation.script.edit',

  artimationScriptExecute:
    'artimation.script.execute',

  artimationValidationManage:
    'artimation.validation.manage',

  artimationValidationTest:
    'artimation.validation.test',

  artimationScheduleManage:
    'artimation.schedule.manage',

  artimationSchedulePause:
    'artimation.schedule.pause',

  artimationScheduleResume:
    'artimation.schedule.resume',

  artimationCollect:
    'artimation.collect',

  artimationBulkCollect:
    'artimation.collect.bulk',

  artimationRunsView:
    'artimation.runs.view',

  artimationRunsDiagnosticsView:
    'artimation.runs.diagnostics.view',

  artimationRunsCancel:
    'artimation.runs.cancel',

  artimationRunsRetry:
    'artimation.runs.retry',

  artimationRunsRerun:
    'artimation.runs.rerun',

  artimationEvidenceView:
    'artimation.evidence.view',

  artimationEvidenceDownload:
    'artimation.evidence.download',

  artimationAuditView:
    'artimation.audit.view',

  artimationAuditExport:
    'artimation.audit.export',

  artimationConnectionView: 'artimation.connection.view',
  artimationConnectionCreate: 'artimation.connection.create',
  artimationConnectionValidate: 'artimation.connection.validate',
  artimationConnectionPublish: 'artimation.connection.publish',
  artimationConnectionActivate: 'artimation.connection.activate',
  artimationConnectionDisable: 'artimation.connection.disable',
  artimationConnectionRetire: 'artimation.connection.retire',

  artimationRunnerAdmin:
    'artimation.runner.admin',
} as const

export type ArtyPermission =
  (typeof artyPermissions)[
    keyof typeof artyPermissions
  ]

export function hasPermission(
  permissions:
    readonly string[]
    | null
    | undefined,
  requiredPermission: string,
) {
  if (
    !requiredPermission ||
    !requiredPermission.trim()
  ) {
    return false
  }

  return Boolean(
    permissions?.includes(
      requiredPermission,
    ),
  )
}

export function hasAnyPermission(
  permissions:
    readonly string[]
    | null
    | undefined,
  requiredPermissions:
    readonly string[],
) {
  if (
    requiredPermissions.length === 0
  ) {
    return false
  }

  return requiredPermissions.some(
    permission =>
      hasPermission(
        permissions,
        permission,
      ),
  )
}

export function hasAllPermissions(
  permissions:
    readonly string[]
    | null
    | undefined,
  requiredPermissions:
    readonly string[],
) {
  if (
    requiredPermissions.length === 0
  ) {
    return false
  }

  return requiredPermissions.every(
    permission =>
      hasPermission(
        permissions,
        permission,
      ),
  )
}
