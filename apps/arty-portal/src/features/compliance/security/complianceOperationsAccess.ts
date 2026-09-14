import {
  complianceOperationsPermissions as permissions,
  isComplianceOperationsPermission,
  type ComplianceOperationsPermission,
} from './complianceOperationsPermissions'

export type ComplianceTarget = Readonly<{
  kind: 'ProviderSelf' | 'Organization'
  id: string
}>

export type ComplianceRequestScope = Readonly<{
  sessionKey: string
  target: ComplianceTarget
  targetOrganizationId: string
  actorOrganizationId: string | null
  accessPath: string
  designation: string | null
  accessGrantId: string | null
  permissions: readonly string[]
}>

export type ComplianceAccess = Readonly<{
  scopeKey: string
  target: ComplianceTarget
  targetName: string
  actorOrganizationName: string
  userId: string
  evaluatedAtUtc: string
  grantedPermissions: readonly ComplianceOperationsPermission[]
  permissionRequirements: Readonly<Record<ComplianceOperationsPermission, readonly string[]>>
}>

const guid = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i
const emptyGuid = '00000000-0000-0000-0000-000000000000'
const validId = (value: unknown): value is string =>
  typeof value === 'string' && guid.test(value) && value !== emptyGuid

function object(value: unknown): value is Record<string, unknown> {
  return value !== null && typeof value === 'object' && !Array.isArray(value)
}

function stringArray(value: unknown): value is string[] {
  return Array.isArray(value) && value.every(item =>
    typeof item === 'string' && item.length > 0 && item.length <= 150 && item.trim() === item) &&
    new Set(value).size === value.length
}

export function complianceScopeKey(scope: ComplianceRequestScope): string | null {
  if (!scope.sessionKey || !validId(scope.target.id) ||
    !validId(scope.targetOrganizationId) || !validId(scope.actorOrganizationId) ||
    scope.target.id.toLowerCase() !== scope.targetOrganizationId.toLowerCase() ||
    !stringArray(scope.permissions) ||
    !scope.permissions.includes(permissions.workspaceView)) return null

  if (scope.target.kind !== 'Organization' && scope.target.kind !== 'ProviderSelf') return null

  if (scope.accessPath === 'DirectMember') {
    if (scope.target.id.toLowerCase() !== scope.actorOrganizationId.toLowerCase() ||
      scope.accessGrantId !== null || scope.designation !== null) return null
  } else if (scope.accessPath === 'ProviderDelegated') {
    if (scope.target.kind !== 'Organization' || !validId(scope.accessGrantId) ||
      scope.target.id.toLowerCase() === scope.actorOrganizationId.toLowerCase() ||
      (scope.designation !== null &&
        !['Assessor', 'Consultant', 'Reviewer', 'Other'].includes(scope.designation))) return null
  } else return null

  return JSON.stringify([
    scope.sessionKey, scope.target.kind, scope.target.id.toLowerCase(),
    scope.actorOrganizationId.toLowerCase(), scope.accessPath,
    scope.designation, scope.accessGrantId?.toLowerCase() ?? null,
  ])
}

/** A response is bound to the issuing session and must still match the live one.
 * The returned permissions only affect presentation. Every server operation reauthorizes. */
export function resolveComplianceAccess(
  value: unknown,
  issued: ComplianceRequestScope,
  current: ComplianceRequestScope,
): ComplianceAccess | null {
  const issuedKey = complianceScopeKey(issued)
  const currentKey = complianceScopeKey(current)
  if (!issuedKey || issuedKey !== currentKey || !object(value)) return null

  if (value.targetKind !== current.target.kind || !validId(value.targetId) ||
    value.targetId.toLowerCase() !== current.target.id.toLowerCase() ||
    !validId(value.actorOrganizationId) ||
    value.actorOrganizationId.toLowerCase() !== current.actorOrganizationId?.toLowerCase() ||
    value.accessPath !== current.accessPath || value.designation !== current.designation ||
    (typeof value.accessGrantId === 'string' ? value.accessGrantId.toLowerCase() : value.accessGrantId) !==
      (current.accessGrantId?.toLowerCase() ?? null) ||
    !validId(value.userId) || typeof value.targetName !== 'string' ||
    typeof value.actorOrganizationName !== 'string' ||
    typeof value.evaluatedAtUtc !== 'string' || !Number.isFinite(Date.parse(value.evaluatedAtUtc)) ||
    !stringArray(value.grantedPermissions) ||
    !value.grantedPermissions.every(isComplianceOperationsPermission) ||
    !object(value.permissionRequirements)) return null

  const requirements = {} as Record<ComplianceOperationsPermission, readonly string[]>
  for (const permission of Object.values(permissions)) {
    const required = value.permissionRequirements[permission]
    if (!Object.hasOwn(value.permissionRequirements, permission) || !stringArray(required) ||
      !required.includes(permission) || !required.includes(permissions.workspaceView)) return null
    requirements[permission] = Object.freeze([...required])
  }
  const access: ComplianceAccess = Object.freeze({
    scopeKey: issuedKey,
    target: Object.freeze({ ...current.target }),
    targetName: value.targetName,
    actorOrganizationName: value.actorOrganizationName,
    userId: value.userId,
    evaluatedAtUtc: value.evaluatedAtUtc,
    grantedPermissions: Object.freeze([...value.grantedPermissions]),
    permissionRequirements: Object.freeze(requirements),
  })
  if (!canComplianceOperation(access, current, permissions.workspaceView) ||
    (current.target.kind === 'ProviderSelf' &&
      !canComplianceOperation(access, current, permissions.workspaceViewProviderSelf))) return null
  return access
}

export function canComplianceOperation(
  access: ComplianceAccess | null,
  current: ComplianceRequestScope,
  permission: string,
): boolean {
  if (!access || access.scopeKey !== complianceScopeKey(current) ||
    !isComplianceOperationsPermission(permission) ||
    !access.grantedPermissions.includes(permission) ||
    (permission === permissions.workspaceViewPortfolio && access.target.kind !== 'ProviderSelf')) return false
  if (current.target.kind === 'ProviderSelf') {
    const self = permissions.workspaceViewProviderSelf
    if (!access.grantedPermissions.includes(self) ||
      !access.permissionRequirements[self].every(value => current.permissions.includes(value))) return false
  }
  const required = access.permissionRequirements[permission]
  return required.length > 0 && required.every(value => current.permissions.includes(value))
}

const subjectPermissions = {
  Users: [permissions.usersView, permissions.usersReviewChanges, permissions.usersCertify,
    permissions.usersExport, permissions.usersViewSourceDetails],
  Devices: [permissions.devicesView, permissions.devicesReviewChanges, permissions.devicesCertify,
    permissions.devicesExport, permissions.devicesViewSourceDetails],
  Groups: [permissions.groupsView, permissions.groupsReviewChanges, permissions.groupsCertify,
    permissions.groupsExport, permissions.groupsViewSourceDetails],
  PrivilegedAccess: [permissions.privilegedAccessView, permissions.privilegedAccessReviewChanges,
    permissions.privilegedAccessCertify, permissions.privilegedAccessExport, permissions.privilegedAccessViewSourceDetails],
  ServiceAccounts: [permissions.serviceAccountsView, permissions.serviceAccountsReviewChanges,
    permissions.serviceAccountsCertify, permissions.serviceAccountsExport, permissions.serviceAccountsViewSourceDetails],
  Software: [permissions.softwareView, permissions.softwareReviewChanges, permissions.softwareCertify,
    permissions.softwareExport, permissions.softwareViewSourceDetails],
} as const

export function canComplianceSubject(
  access: ComplianceAccess | null, current: ComplianceRequestScope,
  permission: string, subject: string,
): boolean {
  if (!Object.hasOwn(subjectPermissions, subject) ||
    !canComplianceOperation(access, current, permission)) return false
  const required = subjectPermissions[subject as keyof typeof subjectPermissions]
  if (!canComplianceOperation(access, current, required[0])) return false
  let index: 0 | 1 | 2 | 3 | 4
  switch (permission) {
    case permissions.changeReviewsApprove:
    case permissions.changeReviewsDecline:
    case permissions.changeReviewsBulkApprove:
    case permissions.changeReviewsManageSupportCase:
      index = 1; break
    case permissions.scheduledReviewsExecute:
    case permissions.scheduledReviewsBulkApprove:
    case permissions.scheduledReviewsAttest:
      index = 2; break
    case permissions.changeReviewsExport:
    case permissions.scheduledReviewsExport:
      index = 3; break
    case permissions.changeReviewsViewSourceEvidence:
    case permissions.auditViewTechnical:
      index = 4; break
    case permissions.changeReviewsView:
    case permissions.scheduledReviewsView:
    case permissions.assessmentImportBrowse:
    case permissions.assessmentImportImport:
    case permissions.auditView:
    case permissions.auditViewAlertViewers:
      index = 0; break
    default: return false
  }
  return canComplianceOperation(access, current, required[index])
}
