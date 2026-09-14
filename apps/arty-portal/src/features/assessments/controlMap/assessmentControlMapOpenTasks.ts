import type { AssessmentExecutionWorkspace } from '../../../services/api/assessmentExecution'
import type { AssessmentControlMapPresenceFilter } from './assessmentControlMapState'

/** The API supplies the actual Work.View key. Never infer task access from a role name. */
export function canReadAssessmentControlMapOpenTasks(
  execution: AssessmentExecutionWorkspace,
  permissions: readonly string[] | null | undefined,
): boolean {
  const permission = execution.openWorkItemViewPermission
  return execution.canViewOpenWorkItems === true &&
    typeof permission === 'string' && permission.length > 0 &&
    Array.isArray(permissions) && permissions.includes(permission)
}

export function isKnownAssessmentOpenWorkItemCount(value: unknown): value is number {
  return typeof value === 'number' && Number.isSafeInteger(value) && value >= 0
}

/**
 * Count fields belong to this execution snapshot. Missing or malformed counts invalidate
 * the optional task filter, not the authorized Framework itself. No partial snapshot is
 * published as a known zero. Counts are direct associations, never summed across links.
 */
export function readAssessmentControlMapOpenTasks(
  execution: AssessmentExecutionWorkspace,
  permitted: boolean,
): { available: boolean; counts: ReadonlyMap<string, number | null> } {
  const ids = new Set(execution.nodes.map(node => node.assessmentFrameworkNodeId))
  const available = permitted && execution.canViewOpenWorkItems === true &&
    ids.size === execution.nodes.length &&
    execution.nodes.every(node => typeof node.assessmentFrameworkNodeId === 'string' &&
      node.assessmentFrameworkNodeId.length > 0 &&
      isKnownAssessmentOpenWorkItemCount(node.openWorkItemCount))
  const counts = new Map<string, number | null>()
  for (const node of execution.nodes) {
    counts.set(node.assessmentFrameworkNodeId, available && isKnownAssessmentOpenWorkItemCount(node.openWorkItemCount)
      ? node.openWorkItemCount : null)
  }
  return { available, counts }
}

/** Zero, positive and unknown are distinct. The legacy workItemCount is never consulted. */
export function matchesAssessmentControlMapOpenTasks(
  count: unknown,
  filter: AssessmentControlMapPresenceFilter,
): boolean {
  if (filter === 'any') return true
  if (!isKnownAssessmentOpenWorkItemCount(count)) return false
  return filter === 'has' ? count > 0 : filter === 'none' && count === 0
}
