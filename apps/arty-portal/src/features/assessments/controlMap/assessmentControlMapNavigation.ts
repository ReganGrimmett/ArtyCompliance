import type { AssessmentControlMapProjection } from './assessmentControlMapModel'
import type {
  AssessmentRequirementSelection,
} from '../requirements/models/assessmentRequirementsExperienceModel'

export type AssessmentControlMapRequirementsPort = {
  read: () => AssessmentRequirementSelection
  select: (selection: AssessmentRequirementSelection) => void
}
export function assessmentControlMapSelection(
  projection: AssessmentControlMapProjection,
  nodeId: string | null,
): AssessmentRequirementSelection {
  if (nodeId === null) return { domainId: null, controlId: null, objectiveId: null }
  const objective = projection.objectives.find(item => item.assessmentFrameworkNodeId === nodeId)
  if (objective) return {
    domainId: objective.familyAssessmentNodeId,
    controlId: objective.controlAssessmentNodeId,
    objectiveId: nodeId,
  }
  const control = projection.controls.find(item => item.assessmentFrameworkNodeId === nodeId)
  if (control) return { domainId: control.familyAssessmentNodeId, controlId: nodeId, objectiveId: null }
  const family = projection.families.find(item => item.assessmentFrameworkNodeId === nodeId)
  if (family) return { domainId: nodeId, controlId: null, objectiveId: null }
  throw new Error('The selected item is outside the current Assessment projection.')
}
export function assessmentControlMapSelectionNode(selection: AssessmentRequirementSelection) {
  return selection.objectiveId ?? selection.controlId ?? selection.domainId
}
export function assessmentControlMapSelectionFromSearch(
  projection: AssessmentControlMapProjection,
  search: string,
): AssessmentRequirementSelection {
  const parameters = new URLSearchParams(search)
  const id = parameters.get('reqObjective') ?? parameters.get('reqControl') ?? parameters.get('reqDomain')
  try { return assessmentControlMapSelection(projection, id) }
  catch { return assessmentControlMapSelection(projection, null) }
}
export function assessmentControlMapRequirementsUrl(
  currentUrl: string,
  selection: AssessmentRequirementSelection,
) {
  const url = new URL(currentUrl)
  url.searchParams.set('section', 'requirements')
  for (const [parameter, value] of [
    ['reqDomain', selection.domainId],
    ['reqControl', selection.controlId],
    ['reqObjective', selection.objectiveId],
  ] as const) {
    if (value) url.searchParams.set(parameter, value)
    else url.searchParams.delete(parameter)
  }
  return url
}
function identity(projection: AssessmentControlMapProjection) {
  const scope = projection.scope
  return JSON.stringify([scope.organizationId, scope.assessmentId, scope.frameworkId, scope.frameworkVersionId])
}
function sameSelection(a: AssessmentRequirementSelection, b: AssessmentRequirementSelection) {
  return a.domainId === b.domainId && a.controlId === b.controlId && a.objectiveId === b.objectiveId
}

export function createAssessmentControlMapNavigationBridge() {
  let requirements: AssessmentControlMapRequirementsPort | null = null
  const guards = new Map<string, () => Promise<boolean>>()
  let active = false
  let busy = false
  let generation = 0
  return {
    activate() {
      active = true
      generation++
      return () => { active = false; generation++ }
    },
    cancel() { generation++ },
    readSelection() { return requirements?.read() ?? null },
    registerRequirements(port: AssessmentControlMapRequirementsPort) {
      requirements = port
      return () => { if (requirements === port) requirements = null }
    },
    registerLeaveGuard(nodeId: string, guard: () => Promise<boolean>) {
      guards.set(nodeId, guard)
      return () => { if (guards.get(nodeId) === guard) guards.delete(nodeId) }
    },
    async navigate(
      getProjection: () => AssessmentControlMapProjection,
      targetId: string | null,
      requirementsMounted: boolean,
      openRequirements: (selection: AssessmentRequirementSelection) => void,
    ) {
      if (!active || busy) throw new Error('Control Map navigation is not available yet.')
      const projection = getProjection()
      const scope = identity(projection)
      assessmentControlMapSelection(projection, targetId)
      const before = requirements?.read() ?? null
      if (requirementsMounted && !before) throw new Error('Requirements navigation is not ready.')
      const ticket = ++generation
      busy = true
      try {
        if (before?.objectiveId) {
          const guard = guards.get(before.objectiveId)
          if (!guard || !(await guard()))
            throw new Error('Navigation paused. Close the map and resolve pending Objective saves or conflicts, then retry.')
        }
        if (!active || generation !== ticket)
          throw new Error('Control Map navigation was cancelled.')
        const current = getProjection()
        if (identity(current) !== scope)
          throw new Error('The Assessment access context or Framework version changed.')
        if (before && (!requirements || !sameSelection(before, requirements.read())))
          throw new Error('The current Requirement changed while navigation was pending.')
        const selection = assessmentControlMapSelection(current, targetId)
        if (requirements) requirements.select(selection)
        else openRequirements(selection)
        return selection
      } finally { busy = false }
    },
  }
}
export type AssessmentControlMapNavigationBridge =
  ReturnType<typeof createAssessmentControlMapNavigationBridge>

export function canLeaveAssessmentObjectiveForControlMap(state: {
  loaded: boolean
  pendingMutations: number
  mutationFailed: boolean
  conflictFailed: boolean
  narrativeDirty: boolean
  recoveryConflict: boolean
  providerNotesSettled: boolean
}) {
  return state.loaded && state.pendingMutations === 0 && !state.mutationFailed &&
    !state.conflictFailed && !state.narrativeDirty && !state.recoveryConflict && state.providerNotesSettled
}
