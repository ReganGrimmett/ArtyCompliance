// Synthetic authorization responses for tests. Never used as application data.
import {
  artyPermissions,
} from '../../../auth/permissions'

import type { ComplianceRequestScope } from './complianceOperationsAccess'

export const targetId = '10000000-0000-0000-0000-000000000001'
export const actorId = '20000000-0000-0000-0000-000000000001'
export const userId = '30000000-0000-0000-0000-000000000001'
export const grantId = '40000000-0000-0000-0000-000000000001'

export function requirements(): Record<string, string[]> {
  return {
  "compliance.operations.view": [
    "compliance.operations.view"
  ],
  "compliance.operations.portfolio.view": [
    "compliance.operations.portfolio.view",
    "compliance.operations.view",
    artyPermissions.providerOperationsView
  ],
  "compliance.operations.provider-self.view": [
    "compliance.operations.provider-self.view",
    "compliance.operations.view",
    artyPermissions.providerOperationsView
  ],
  "compliance.operations.inventory.users.view": [
    "compliance.operations.inventory.users.view",
    "compliance.operations.view"
  ],
  "compliance.operations.inventory.users.export": [
    "compliance.operations.inventory.users.export",
    "compliance.operations.view",
    "compliance.operations.inventory.users.view"
  ],
  "compliance.operations.inventory.users.govern": [
    "compliance.operations.inventory.users.govern",
    "compliance.operations.view",
    "compliance.operations.inventory.users.view"
  ],
  "compliance.operations.inventory.users.classify": [
    "compliance.operations.inventory.users.classify",
    "compliance.operations.view",
    "compliance.operations.inventory.users.view"
  ],
  "compliance.operations.inventory.users.review-changes": [
    "compliance.operations.inventory.users.review-changes",
    "compliance.operations.view",
    "compliance.operations.inventory.users.view"
  ],
  "compliance.operations.inventory.users.source-details.view": [
    "compliance.operations.inventory.users.source-details.view",
    "compliance.operations.view",
    "compliance.operations.inventory.users.view"
  ],
  "compliance.operations.inventory.users.certify": [
    "compliance.operations.inventory.users.certify",
    "compliance.operations.view",
    "compliance.operations.inventory.users.view"
  ],
  "compliance.operations.inventory.devices.view": [
    "compliance.operations.inventory.devices.view",
    "compliance.operations.view"
  ],
  "compliance.operations.inventory.devices.export": [
    "compliance.operations.inventory.devices.export",
    "compliance.operations.view",
    "compliance.operations.inventory.devices.view"
  ],
  "compliance.operations.inventory.devices.govern": [
    "compliance.operations.inventory.devices.govern",
    "compliance.operations.view",
    "compliance.operations.inventory.devices.view"
  ],
  "compliance.operations.inventory.devices.classify": [
    "compliance.operations.inventory.devices.classify",
    "compliance.operations.view",
    "compliance.operations.inventory.devices.view"
  ],
  "compliance.operations.inventory.devices.reconcile": [
    "compliance.operations.inventory.devices.reconcile",
    "compliance.operations.view",
    "compliance.operations.inventory.devices.view"
  ],
  "compliance.operations.inventory.devices.review-changes": [
    "compliance.operations.inventory.devices.review-changes",
    "compliance.operations.view",
    "compliance.operations.inventory.devices.view"
  ],
  "compliance.operations.inventory.devices.source-details.view": [
    "compliance.operations.inventory.devices.source-details.view",
    "compliance.operations.view",
    "compliance.operations.inventory.devices.view"
  ],
  "compliance.operations.inventory.devices.certify": [
    "compliance.operations.inventory.devices.certify",
    "compliance.operations.view",
    "compliance.operations.inventory.devices.view"
  ],
  "compliance.operations.inventory.groups.view": [
    "compliance.operations.inventory.groups.view",
    "compliance.operations.view"
  ],
  "compliance.operations.inventory.groups.export": [
    "compliance.operations.inventory.groups.export",
    "compliance.operations.view",
    "compliance.operations.inventory.groups.view"
  ],
  "compliance.operations.inventory.groups.review-changes": [
    "compliance.operations.inventory.groups.review-changes",
    "compliance.operations.view",
    "compliance.operations.inventory.groups.view"
  ],
  "compliance.operations.inventory.groups.source-details.view": [
    "compliance.operations.inventory.groups.source-details.view",
    "compliance.operations.view",
    "compliance.operations.inventory.groups.view"
  ],
  "compliance.operations.inventory.groups.certify": [
    "compliance.operations.inventory.groups.certify",
    "compliance.operations.view",
    "compliance.operations.inventory.groups.view"
  ],
  "compliance.operations.inventory.privileged-access.view": [
    "compliance.operations.inventory.privileged-access.view",
    "compliance.operations.view"
  ],
  "compliance.operations.inventory.privileged-access.export": [
    "compliance.operations.inventory.privileged-access.export",
    "compliance.operations.view",
    "compliance.operations.inventory.privileged-access.view"
  ],
  "compliance.operations.inventory.privileged-access.review-changes": [
    "compliance.operations.inventory.privileged-access.review-changes",
    "compliance.operations.view",
    "compliance.operations.inventory.privileged-access.view"
  ],
  "compliance.operations.inventory.privileged-access.source-details.view": [
    "compliance.operations.inventory.privileged-access.source-details.view",
    "compliance.operations.view",
    "compliance.operations.inventory.privileged-access.view"
  ],
  "compliance.operations.inventory.privileged-access.certify": [
    "compliance.operations.inventory.privileged-access.certify",
    "compliance.operations.view",
    "compliance.operations.inventory.privileged-access.view"
  ],
  "compliance.operations.inventory.service-accounts.view": [
    "compliance.operations.inventory.service-accounts.view",
    "compliance.operations.view"
  ],
  "compliance.operations.inventory.service-accounts.export": [
    "compliance.operations.inventory.service-accounts.export",
    "compliance.operations.view",
    "compliance.operations.inventory.service-accounts.view"
  ],
  "compliance.operations.inventory.service-accounts.govern": [
    "compliance.operations.inventory.service-accounts.govern",
    "compliance.operations.view",
    "compliance.operations.inventory.service-accounts.view"
  ],
  "compliance.operations.inventory.service-accounts.confirm": [
    "compliance.operations.inventory.service-accounts.confirm",
    "compliance.operations.view",
    "compliance.operations.inventory.service-accounts.view"
  ],
  "compliance.operations.inventory.service-accounts.exclude": [
    "compliance.operations.inventory.service-accounts.exclude",
    "compliance.operations.view",
    "compliance.operations.inventory.service-accounts.view"
  ],
  "compliance.operations.inventory.service-accounts.review-changes": [
    "compliance.operations.inventory.service-accounts.review-changes",
    "compliance.operations.view",
    "compliance.operations.inventory.service-accounts.view"
  ],
  "compliance.operations.inventory.service-accounts.source-details.view": [
    "compliance.operations.inventory.service-accounts.source-details.view",
    "compliance.operations.view",
    "compliance.operations.inventory.service-accounts.view"
  ],
  "compliance.operations.inventory.service-accounts.certify": [
    "compliance.operations.inventory.service-accounts.certify",
    "compliance.operations.view",
    "compliance.operations.inventory.service-accounts.view"
  ],
  "compliance.operations.inventory.software.view": [
    "compliance.operations.inventory.software.view",
    "compliance.operations.view"
  ],
  "compliance.operations.inventory.software.export": [
    "compliance.operations.inventory.software.export",
    "compliance.operations.view",
    "compliance.operations.inventory.software.view"
  ],
  "compliance.operations.inventory.software.authorize-product": [
    "compliance.operations.inventory.software.authorize-product",
    "compliance.operations.view",
    "compliance.operations.inventory.software.view"
  ],
  "compliance.operations.inventory.software.authorize-version": [
    "compliance.operations.inventory.software.authorize-version",
    "compliance.operations.view",
    "compliance.operations.inventory.software.view"
  ],
  "compliance.operations.inventory.software.mark-unauthorized": [
    "compliance.operations.inventory.software.mark-unauthorized",
    "compliance.operations.view",
    "compliance.operations.inventory.software.view",
    "finding.view",
    "finding.create"
  ],
  "compliance.operations.inventory.software.review-changes": [
    "compliance.operations.inventory.software.review-changes",
    "compliance.operations.view",
    "compliance.operations.inventory.software.view"
  ],
  "compliance.operations.inventory.software.source-details.view": [
    "compliance.operations.inventory.software.source-details.view",
    "compliance.operations.view",
    "compliance.operations.inventory.software.view"
  ],
  "compliance.operations.inventory.software.certify": [
    "compliance.operations.inventory.software.certify",
    "compliance.operations.view",
    "compliance.operations.inventory.software.view"
  ],
  "compliance.operations.inventory.overview.view": [
    "compliance.operations.inventory.overview.view",
    "compliance.operations.view"
  ],
  "compliance.operations.change-reviews.view": [
    "compliance.operations.change-reviews.view",
    "compliance.operations.view"
  ],
  "compliance.operations.change-reviews.export": [
    "compliance.operations.change-reviews.export",
    "compliance.operations.view",
    "compliance.operations.change-reviews.view"
  ],
  "compliance.operations.change-reviews.source-evidence.view": [
    "compliance.operations.change-reviews.source-evidence.view",
    "compliance.operations.view",
    "compliance.operations.change-reviews.view"
  ],
  "compliance.operations.change-reviews.approve": [
    "compliance.operations.change-reviews.approve",
    "compliance.operations.view",
    "compliance.operations.change-reviews.view"
  ],
  "compliance.operations.change-reviews.decline": [
    "compliance.operations.change-reviews.decline",
    "compliance.operations.view",
    "compliance.operations.change-reviews.view"
  ],
  "compliance.operations.change-reviews.bulk-approve": [
    "compliance.operations.change-reviews.bulk-approve",
    "compliance.operations.view",
    "compliance.operations.change-reviews.view",
    "compliance.operations.change-reviews.approve"
  ],
  "compliance.operations.change-reviews.support-case.manage": [
    "compliance.operations.change-reviews.support-case.manage",
    "compliance.operations.view",
    "compliance.operations.change-reviews.view"
  ],
  "compliance.operations.scheduled-reviews.view": [
    "compliance.operations.scheduled-reviews.view",
    "compliance.operations.view"
  ],
  "compliance.operations.scheduled-reviews.export": [
    "compliance.operations.scheduled-reviews.export",
    "compliance.operations.view",
    "compliance.operations.scheduled-reviews.view"
  ],
  "compliance.operations.scheduled-reviews.execute": [
    "compliance.operations.scheduled-reviews.execute",
    "compliance.operations.view",
    "compliance.operations.scheduled-reviews.view"
  ],
  "compliance.operations.scheduled-reviews.bulk-approve": [
    "compliance.operations.scheduled-reviews.bulk-approve",
    "compliance.operations.view",
    "compliance.operations.scheduled-reviews.view",
    "compliance.operations.scheduled-reviews.execute"
  ],
  "compliance.operations.scheduled-reviews.attest": [
    "compliance.operations.scheduled-reviews.attest",
    "compliance.operations.view",
    "compliance.operations.scheduled-reviews.view",
    "compliance.operations.scheduled-reviews.execute"
  ],
  "compliance.operations.scheduled-reviews.templates.manage": [
    "compliance.operations.scheduled-reviews.templates.manage",
    "compliance.operations.view",
    "compliance.operations.scheduled-reviews.view",
    "compliance.operations.settings.review-templates.manage",
    "compliance.operations.settings.review-templates.view"
  ],
  "compliance.operations.scheduled-reviews.schedules.manage": [
    "compliance.operations.scheduled-reviews.schedules.manage",
    "compliance.operations.view",
    "compliance.operations.scheduled-reviews.view",
    "compliance.operations.settings.review-schedules.manage",
    "compliance.operations.settings.review-schedules.view"
  ],
  "compliance.operations.settings.responsibilities.view": [
    "compliance.operations.settings.responsibilities.view",
    "compliance.operations.view"
  ],
  "compliance.operations.settings.responsibilities.manage": [
    "compliance.operations.settings.responsibilities.manage",
    "compliance.operations.view",
    "compliance.operations.settings.responsibilities.view"
  ],
  "compliance.operations.settings.review-schedules.view": [
    "compliance.operations.settings.review-schedules.view",
    "compliance.operations.view"
  ],
  "compliance.operations.settings.review-schedules.manage": [
    "compliance.operations.settings.review-schedules.manage",
    "compliance.operations.view",
    "compliance.operations.settings.review-schedules.view"
  ],
  "compliance.operations.settings.review-templates.view": [
    "compliance.operations.settings.review-templates.view",
    "compliance.operations.view"
  ],
  "compliance.operations.settings.review-templates.manage": [
    "compliance.operations.settings.review-templates.manage",
    "compliance.operations.view",
    "compliance.operations.settings.review-templates.view"
  ],
  "compliance.operations.settings.alert-rules.view": [
    "compliance.operations.settings.alert-rules.view",
    "compliance.operations.view"
  ],
  "compliance.operations.settings.alert-rules.manage": [
    "compliance.operations.settings.alert-rules.manage",
    "compliance.operations.view",
    "compliance.operations.settings.alert-rules.view"
  ],
  "compliance.operations.settings.device-coverage-rules.view": [
    "compliance.operations.settings.device-coverage-rules.view",
    "compliance.operations.view"
  ],
  "compliance.operations.settings.device-coverage-rules.manage": [
    "compliance.operations.settings.device-coverage-rules.manage",
    "compliance.operations.view",
    "compliance.operations.settings.device-coverage-rules.view"
  ],
  "compliance.operations.settings.inactivity-rules.view": [
    "compliance.operations.settings.inactivity-rules.view",
    "compliance.operations.view"
  ],
  "compliance.operations.settings.inactivity-rules.manage": [
    "compliance.operations.settings.inactivity-rules.manage",
    "compliance.operations.view",
    "compliance.operations.settings.inactivity-rules.view"
  ],
  "compliance.operations.settings.privilege-catalog.view": [
    "compliance.operations.settings.privilege-catalog.view",
    "compliance.operations.view"
  ],
  "compliance.operations.settings.privilege-catalog.manage": [
    "compliance.operations.settings.privilege-catalog.manage",
    "compliance.operations.view",
    "compliance.operations.settings.privilege-catalog.view"
  ],
  "compliance.operations.settings.service-account-rules.view": [
    "compliance.operations.settings.service-account-rules.view",
    "compliance.operations.view"
  ],
  "compliance.operations.settings.service-account-rules.manage": [
    "compliance.operations.settings.service-account-rules.manage",
    "compliance.operations.view",
    "compliance.operations.settings.service-account-rules.view"
  ],
  "compliance.operations.settings.software-rules.view": [
    "compliance.operations.settings.software-rules.view",
    "compliance.operations.view"
  ],
  "compliance.operations.settings.software-rules.manage": [
    "compliance.operations.settings.software-rules.manage",
    "compliance.operations.view",
    "compliance.operations.settings.software-rules.view"
  ],
  "compliance.operations.settings.escalations.view": [
    "compliance.operations.settings.escalations.view",
    "compliance.operations.view"
  ],
  "compliance.operations.settings.escalations.manage": [
    "compliance.operations.settings.escalations.manage",
    "compliance.operations.view",
    "compliance.operations.settings.escalations.view"
  ],
  "compliance.operations.settings.assessment-integration.view": [
    "compliance.operations.settings.assessment-integration.view",
    "compliance.operations.view"
  ],
  "compliance.operations.settings.assessment-integration.manage": [
    "compliance.operations.settings.assessment-integration.manage",
    "compliance.operations.view",
    "compliance.operations.settings.assessment-integration.view"
  ],
  "compliance.operations.settings.data-sources.view": [
    "compliance.operations.settings.data-sources.view",
    "compliance.operations.view"
  ],
  "compliance.operations.settings.data-sources.manage": [
    "compliance.operations.settings.data-sources.manage",
    "compliance.operations.view",
    "compliance.operations.settings.data-sources.view"
  ],
  "compliance.operations.sources.health.view": [
    "compliance.operations.sources.health.view",
    "compliance.operations.view"
  ],
  "compliance.operations.sources.sync": [
    "compliance.operations.sources.sync",
    "compliance.operations.view",
    "compliance.operations.sources.health.view"
  ],
  "compliance.operations.sources.configure": [
    "compliance.operations.sources.configure",
    "compliance.operations.view",
    "compliance.operations.sources.health.view",
    "compliance.operations.settings.data-sources.manage",
    "compliance.operations.settings.data-sources.view"
  ],
  "compliance.operations.sources.technical.view": [
    "compliance.operations.sources.technical.view",
    "compliance.operations.view",
    "compliance.operations.sources.health.view"
  ],
  "compliance.operations.audit.view": [
    "compliance.operations.audit.view",
    "compliance.operations.view"
  ],
  "compliance.operations.audit.technical.view": [
    "compliance.operations.audit.technical.view",
    "compliance.operations.view",
    "compliance.operations.audit.view"
  ],
  "compliance.operations.audit.alert-viewers.view": [
    "compliance.operations.audit.alert-viewers.view",
    "compliance.operations.view",
    "compliance.operations.audit.view",
    "compliance.operations.change-reviews.view"
  ],
  "compliance.operations.saved-views.private.manage": [
    "compliance.operations.saved-views.private.manage",
    "compliance.operations.view"
  ],
  "compliance.operations.saved-views.shared.view": [
    "compliance.operations.saved-views.shared.view",
    "compliance.operations.view"
  ],
  "compliance.operations.saved-views.shared.publish": [
    "compliance.operations.saved-views.shared.publish",
    "compliance.operations.view",
    "compliance.operations.saved-views.shared.view"
  ],
  "compliance.operations.saved-views.shared.manage": [
    "compliance.operations.saved-views.shared.manage",
    "compliance.operations.view",
    "compliance.operations.saved-views.shared.view"
  ],
  "compliance.operations.assessment-import.browse": [
    "compliance.operations.assessment-import.browse",
    "compliance.operations.view",
    "artifact.view",
    "assessment.view"
  ],
  "compliance.operations.assessment-import.import": [
    "compliance.operations.assessment-import.import",
    "compliance.operations.view",
    "compliance.operations.assessment-import.browse",
    "artifact.view",
    "assessment.view",
    "artifact.reuse",
    "assessment.manage"
  ],
  "compliance.operations.vulnerability.shell.view": [
    "compliance.operations.vulnerability.shell.view",
    "compliance.operations.view"
  ]
}
}

export function scope(): ComplianceRequestScope {
  return {
    sessionKey: 'fixture-session-1',
    target: { kind: 'Organization', id: targetId },
    targetOrganizationId: targetId,
    actorOrganizationId: targetId,
    accessPath: 'DirectMember',
    accessGrantId: null,
    designation: null,
    permissions: [...new Set(Object.values(requirements()).flat())],
  }
}

export function response(value = scope()) {
  return {
    targetKind: value.target.kind,
    targetId: value.target.id,
    targetName: 'Fixture target',
    userId,
    actorOrganizationId: value.actorOrganizationId,
    actorOrganizationName: 'Fixture actor',
    accessPath: value.accessPath,
    accessGrantId: value.accessGrantId,
    designation: value.designation,
    grantedPermissions: Object.keys(requirements()),
    permissionRequirements: requirements(),
    evaluatedAtUtc: '2026-09-14T00:00:00Z',
  }
}
