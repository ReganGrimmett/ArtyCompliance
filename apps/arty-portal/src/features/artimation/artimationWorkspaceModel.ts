import { artyPermissions as P, hasAllPermissions, hasAnyPermission } from '../../auth/permissions'
import type { ArtySessionValue, ArtySecurityContext } from '../../auth/ArtySessionContext'

export const artimationRoot = '/compliance/artimation'
export const artimationReadPermissions = [P.artimationAutomationEdit, P.artimationAutomationView, P.artimationScriptView,
  P.artimationConnectionView, P.artimationScheduleManage, P.artimationRunsView, P.artimationEvidenceView, P.artimationAuditView, P.artimationRunnerAdmin]
export function canEnterArtimation(permissions: readonly string[] | null | undefined) {
  return hasAnyPermission(permissions, artimationReadPermissions)
}
export function canReadArtimationOverview(permissions: readonly string[] | null | undefined) {
  return hasAllPermissions(permissions, [P.artimationAutomationView, P.artifactView])
}
export function artimationSessionStamp(session: ArtySessionValue) {
  const context = session.context
  if (!context || session.busy || session.initializing || !session.workspaceSessionKey) return null
  // Token participates only in local invalidation; never persist or display this stamp.
  return JSON.stringify([session.workspaceSessionKey, context.targetOrganizationId,
    context.actorOrganizationId, context.accessPath, context.accessGrantId, context.designation,
    [...context.permissions].sort(), context.token])
}
export function legacyArtimationDestination(path: string, search = '', hash = '') {
  const suffix = path === '/artimation' ? '' : path.slice('/artimation'.length)
  return `${artimationRoot}${suffix}${search}${hash}`
}
export function isArtimationDirectOwner(context: ArtySecurityContext | null) {
  return Boolean(context && context.actorOrganizationId === context.targetOrganizationId &&
    context.accessPath === 'DirectMember' && !context.accessGrantId)
}
export function canAuthorArtimation(context: ArtySecurityContext | null, permission: string) {
  return isArtimationDirectOwner(context) && Boolean(context?.permissions.includes(permission))
}

export function canCollectArtimation(permissions: readonly string[] | undefined) {
  return hasAllPermissions(permissions, [P.artimationCollect, P.artimationAutomationView, P.artimationConnectionView, P.artifactView])
}