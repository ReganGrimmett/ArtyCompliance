import type {
  AssessmentControlMapProjection,
  AssessmentControlMapStatus,
} from './assessmentControlMapModel'
import type { AssessmentControlMapFilters } from './assessmentControlMapState'

export type AssessmentControlMapMatches = {
  familyIds: ReadonlySet<string>
  controlIds: ReadonlySet<string>
  objectiveIds: ReadonlySet<string>
}
export function assessmentControlMapActiveFilterCount(filters: AssessmentControlMapFilters) {
  return filters.familyAssessmentNodeIds.length + filters.statuses.length +
    filters.evidenceRequestStatuses.length + filters.assignedAssessorUserIds.length +
    filters.assessmentMethods.length + Number(filters.findings !== 'any') +
    Number(filters.openTasks !== 'any') + Number(filters.evidence !== 'any') +
    Number(filters.needsEvidence !== null) + Number(filters.updatedWithinDays !== null)
}
export function assessmentControlMapStatusTone(
  status: AssessmentControlMapStatus,
): 'success' | 'warning' | 'error' | 'info' | 'neutral' {
  switch (status) {
    case 'met': case 'trending-met': return 'success'
    case 'needs-evidence': return 'warning'
    case 'not-met': case 'trending-not-met': return 'error'
    case 'in-progress': return 'info'
    default: return 'neutral'
  }
}
function presence(value: number, filter: 'any' | 'has' | 'none') {
  return filter === 'any' || (filter === 'has' ? value > 0 : value === 0)
}
function textMatch(query: string, values: readonly (string | null | undefined)[]) {
  return !query || values.some(value => value?.toLocaleLowerCase('en').includes(query))
}

/** Filters intersect on the same Objective; a match keeps its ancestor nodes emphasized. */
export function queryAssessmentControlMap(
  projection: AssessmentControlMapProjection,
  search: string,
  filters: AssessmentControlMapFilters,
  nowUtc: number,
): AssessmentControlMapMatches {
  const query = search.trim().toLocaleLowerCase('en')
  const familyById = new Map(projection.families.map(item => [item.assessmentFrameworkNodeId, item]))
  const controlById = new Map(projection.controls.map(item => [item.assessmentFrameworkNodeId, item]))
  const familyIds = new Set<string>()
  const controlIds = new Set<string>()
  const objectiveIds = new Set<string>()
  const frameworkMatches = textMatch(query, [
    projection.scope.frameworkName, projection.scope.frameworkLevel, projection.scope.frameworkRevision,
  ])
  const cutoff = filters.updatedWithinDays === null ? null
    : nowUtc - filters.updatedWithinDays * 86_400_000

  for (const objective of projection.objectives) {
    const control = controlById.get(objective.controlAssessmentNodeId)
    const family = familyById.get(objective.familyAssessmentNodeId)
    if (!control || !family) continue
    if (filters.familyAssessmentNodeIds.length &&
      !filters.familyAssessmentNodeIds.includes(objective.familyAssessmentNodeId)) continue
    if (filters.statuses.length && !filters.statuses.includes(objective.status)) continue
    if (filters.evidenceRequestStatuses.length &&
      !control.evidenceRequestStatuses.some(value => filters.evidenceRequestStatuses.includes(value))) continue
    if (filters.assignedAssessorUserIds.length &&
      (!objective.assignedAssessorUserId ||
        !filters.assignedAssessorUserIds.includes(objective.assignedAssessorUserId))) continue
    if (filters.assessmentMethods.length &&
      !objective.assessmentMethods.some(value => filters.assessmentMethods.includes(value))) continue
    if (!presence(objective.findingCount, filters.findings) ||
      !presence(objective.workItemCount, filters.openTasks) ||
      !presence(objective.collectedEvidenceCount, filters.evidence)) continue
    if (filters.needsEvidence !== null &&
      (objective.status === 'needs-evidence') !== filters.needsEvidence) continue
    if (cutoff !== null) {
      const updated = objective.updatedAtUtc ? Date.parse(objective.updatedAtUtc) : NaN
      if (!Number.isFinite(nowUtc) || !Number.isFinite(cutoff) || !Number.isFinite(updated) ||
        updated < cutoff || updated > nowUtc) continue
    }
    if (!frameworkMatches && !textMatch(query, [
      family.code, family.title, control.code, control.shortCode, control.title,
      objective.code, objective.shortCode, objective.title,
    ])) continue
    objectiveIds.add(objective.assessmentFrameworkNodeId)
    controlIds.add(control.assessmentFrameworkNodeId)
    familyIds.add(family.assessmentFrameworkNodeId)
  }

  // Empty branches remain navigable and searchable, without inventing Objective status.
  const objectiveFilters = filters.statuses.length || filters.assignedAssessorUserIds.length ||
    filters.assessmentMethods.length || filters.findings !== 'any' || filters.openTasks !== 'any' ||
    filters.evidence !== 'any' || filters.needsEvidence !== null || filters.updatedWithinDays !== null
  for (const control of projection.controls.filter(item => item.objectiveCount === 0)) {
    const family = familyById.get(control.familyAssessmentNodeId)
    if (!family || objectiveFilters) continue
    if (filters.familyAssessmentNodeIds.length &&
      !filters.familyAssessmentNodeIds.includes(family.assessmentFrameworkNodeId)) continue
    if (filters.evidenceRequestStatuses.length &&
      !control.evidenceRequestStatuses.some(value => filters.evidenceRequestStatuses.includes(value))) continue
    if (!frameworkMatches && !textMatch(query, [family.code, family.title, control.code, control.title])) continue
    controlIds.add(control.assessmentFrameworkNodeId)
    familyIds.add(family.assessmentFrameworkNodeId)
  }
  for (const family of projection.families.filter(item => item.controlCount === 0)) {
    if (objectiveFilters || filters.evidenceRequestStatuses.length) continue
    if (filters.familyAssessmentNodeIds.length &&
      !filters.familyAssessmentNodeIds.includes(family.assessmentFrameworkNodeId)) continue
    if (frameworkMatches || textMatch(query, [family.code, family.title]))
      familyIds.add(family.assessmentFrameworkNodeId)
  }
  return { familyIds, controlIds, objectiveIds }
}

/** Stable presentation pattern for the exact canonical status label; no workflow inference. */
export function assessmentControlMapEvidencePattern(statuses: readonly string[]) {
  if (statuses.length === 0) return { key: 'none', kind: 0, spacing: 8, label: '' }
  const label = [...new Set(statuses)].sort().join(' / ')
  let hash = 2166136261
  for (const character of label) hash = Math.imul(hash ^ character.charCodeAt(0), 16777619) >>> 0
  return {
    key: `e${hash.toString(16)}`,
    kind: 1 + hash % 5,
    spacing: 7 + (hash >>> 8) % 4,
    label,
  }
}
