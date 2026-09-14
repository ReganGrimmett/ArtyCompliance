import type {
  AssessmentControlMapControl, AssessmentControlMapFamily, AssessmentControlMapObjective,
  AssessmentControlMapProjection, AssessmentControlMapStatus,
} from './assessmentControlMapModel'
import type { AssessmentControlMapMatches } from './assessmentControlMapQuery'
import type { AssessmentControlMapPresentationState } from './assessmentControlMapState'
import type { ArtifactEvidenceRequestRecord } from '../../../services/api/artifactEvidenceRequests'

export type SwimlaneEvidenceRecord = Pick<ArtifactEvidenceRequestRecord,
  'id' | 'assessmentId' | 'targetOrganizationId' | 'requirementNodeId' | 'status' | 'resolvedAtUtc'>

export type AssessmentControlMapLane = {
  family: AssessmentControlMapFamily
  controls: readonly AssessmentControlMapControl[]
  objectivesByControl: ReadonlyMap<string, readonly AssessmentControlMapObjective[]>
  statusCounts: readonly { status: AssessmentControlMapStatus; count: number }[]
  outstandingRequestCount: number | null
  matchingControls: number
  matchingObjectives: number
  muted: boolean
  focused: boolean
}
export type AssessmentControlMapSwimlaneModel = {
  lanes: readonly AssessmentControlMapLane[]
  outstandingRequestCount: number | null
  unlinkedRequestCount: number | null
}

const identifiers = new Intl.Collator('en', { numeric: true, sensitivity: 'base' })

/** The pinned Framework's explicit order wins. Numeric identifiers break ties, never lexicographic strings. */
export function compareSwimlaneCanonicalOrder(
  a: { sortOrder: number; code: string; assessmentFrameworkNodeId: string },
  b: { sortOrder: number; code: string; assessmentFrameworkNodeId: string },
) {
  return a.sortOrder - b.sortOrder || identifiers.compare(a.code, b.code) ||
    a.assessmentFrameworkNodeId.localeCompare(b.assessmentFrameworkNodeId, 'en')
}

/** Read-only view of the already authorized Assessment projection. No status rollup or task-state inference. */
export function buildAssessmentControlMapSwimlanes(
  projection: AssessmentControlMapProjection,
  matches: AssessmentControlMapMatches,
  focusedFamilyId: string | null,
  evidence: readonly SwimlaneEvidenceRecord[] | null,
): AssessmentControlMapSwimlaneModel {
  if (!projection.scope.organizationId || !projection.scope.assessmentId ||
    !projection.scope.frameworkVersionId || projection.scope.frameworkSelectionMode !== 'assessment-pinned') {
    throw new Error('A pinned Assessment scope is required for Swimlane.')
  }
  const families = [...projection.families].sort(compareSwimlaneCanonicalOrder)
  const familyIds = new Set(families.map(item => item.assessmentFrameworkNodeId))
  const controlsById = new Map(projection.controls.map(item => [item.assessmentFrameworkNodeId, item]))
  if (familyIds.size !== families.length || controlsById.size !== projection.controls.length ||
    (focusedFamilyId !== null && !familyIds.has(focusedFamilyId))) {
    throw new Error('Invalid Swimlane hierarchy identity.')
  }
  const controlsByFamily = new Map<string, AssessmentControlMapControl[]>()
  const objectivesByControl = new Map<string, AssessmentControlMapObjective[]>()
  const objectiveIds = new Set<string>()
  for (const control of projection.controls) {
    if (!familyIds.has(control.familyAssessmentNodeId)) throw new Error('Control is outside this Assessment Family.')
    const list = controlsByFamily.get(control.familyAssessmentNodeId) ?? []
    list.push(control)
    controlsByFamily.set(control.familyAssessmentNodeId, list)
  }
  for (const objective of projection.objectives) {
    const control = controlsById.get(objective.controlAssessmentNodeId)
    if (!control || control.familyAssessmentNodeId !== objective.familyAssessmentNodeId ||
      objectiveIds.has(objective.assessmentFrameworkNodeId)) {
      throw new Error('Objective is outside this Assessment Control.')
    }
    objectiveIds.add(objective.assessmentFrameworkNodeId)
    const list = objectivesByControl.get(control.assessmentFrameworkNodeId) ?? []
    list.push(objective)
    objectivesByControl.set(control.assessmentFrameworkNodeId, list)
  }
  for (const list of controlsByFamily.values()) list.sort(compareSwimlaneCanonicalOrder)
  for (const list of objectivesByControl.values()) list.sort(compareSwimlaneCanonicalOrder)

  // Count actual authorized request identities, not distinct labels on nodes.
  const requestsByFamily = new Map<string, number>()
  const seen = new Set<string>()
  let outstanding = 0
  let unlinked = 0
  if (evidence !== null) for (const request of evidence) {
    if (request.targetOrganizationId !== projection.scope.organizationId ||
      request.assessmentId !== projection.scope.assessmentId ||
      !request.id?.trim() || !request.status?.trim() || seen.has(request.id)) {
      throw new Error('Invalid or foreign Evidence Request in Swimlane.')
    }
    seen.add(request.id)
    const controlId = request.requirementNodeId?.trim()
    const control = controlId ? controlsById.get(controlId) : undefined
    if (controlId && !control) throw new Error('Evidence Request links outside this Assessment.')
    if (request.resolvedAtUtc) {
      if (!Number.isFinite(Date.parse(request.resolvedAtUtc))) throw new Error('Invalid request resolution timestamp.')
      continue
    }
    outstanding++
    if (!control) unlinked++
    else requestsByFamily.set(control.familyAssessmentNodeId,
      (requestsByFamily.get(control.familyAssessmentNodeId) ?? 0) + 1)
  }
  const lanes = families.map(family => {
    const id = family.assessmentFrameworkNodeId
    const controls = controlsByFamily.get(id) ?? []
    const objectives = controls.flatMap(control => objectivesByControl.get(control.assessmentFrameworkNodeId) ?? [])
    const statuses = new Map<AssessmentControlMapStatus, number>()
    for (const objective of objectives) statuses.set(objective.status, (statuses.get(objective.status) ?? 0) + 1)
    return {
      family, controls,
      objectivesByControl: new Map(controls.map(control =>
        [control.assessmentFrameworkNodeId, objectivesByControl.get(control.assessmentFrameworkNodeId) ?? []])),
      statusCounts: [...statuses.entries()].map(([status, count]) => ({ status, count })),
      outstandingRequestCount: evidence === null ? null : requestsByFamily.get(id) ?? 0,
      matchingControls: controls.filter(control => matches.controlIds.has(control.assessmentFrameworkNodeId)).length,
      matchingObjectives: objectives.filter(objective => matches.objectiveIds.has(objective.assessmentFrameworkNodeId)).length,
      focused: id === focusedFamilyId,
      muted: !matches.familyIds.has(id) || (focusedFamilyId !== null && id !== focusedFamilyId),
    }
  })
  return {
    lanes,
    outstandingRequestCount: evidence === null ? null : outstanding,
    unlinkedRequestCount: evidence === null ? null : unlinked,
  }
}

/** First entry starts at Controls but retains the user's analytical selection and filters. */
export function enterAssessmentControlMapSwimlane(
  state: AssessmentControlMapPresentationState, firstVisit: boolean,
): AssessmentControlMapPresentationState {
  return { ...state, visualization: 'swimlane', ...(firstVisit ? { level: 'controls' as const } : {}) }
}

export function swimlaneDimensions(zoomPercent: number) {
  const zoom = Number.isFinite(zoomPercent) ? Math.max(60, Math.min(160, zoomPercent)) / 100 : 1
  return { node: Math.max(28, Math.round(40 * zoom)), label: Math.max(14, Math.round(16 * zoom)),
    gap: Math.max(12, Math.round(18 * zoom)), hit: Math.max(44, Math.round(56 * zoom)) }
}
