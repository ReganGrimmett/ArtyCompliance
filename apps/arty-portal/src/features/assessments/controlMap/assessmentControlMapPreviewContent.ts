import type { AssessmentControlMapProjection } from './assessmentControlMapModel'

export type AssessmentControlMapStatementContent = {
  controlId: string
  controlStatement: string | null
  objectiveStatements: ReadonlyMap<string, string | null>
}
export type AssessmentControlMapStatementReader = (
  organizationId: string, assessmentId: string, objectiveId: string,
) => Promise<unknown>

function record(value: unknown): Record<string, unknown> {
  if (!value || typeof value !== 'object' || Array.isArray(value))
    throw new Error('Canonical Objective content was not returned.')
  return value as Record<string, unknown>
}
function statement(value: unknown) {
  if (value === null) return null
  if (typeof value !== 'string') throw new Error('Canonical statement content is invalid.')
  return value.trim() ? value : null
}

/**
 * Read the same Assessment-scoped Objective endpoint as the normal workspace.
 * Keep only statements; never copy assessor notes, C3PAO narratives or editable content.
 * A changed preview cancels publication and prevents scheduling additional reads.
 */
export async function loadAssessmentControlMapStatements(
  projection: AssessmentControlMapProjection,
  controlId: string,
  read: AssessmentControlMapStatementReader,
  cancelled: () => boolean = () => false,
): Promise<AssessmentControlMapStatementContent> {
  const control = projection.controls.find(item => item.assessmentFrameworkNodeId === controlId)
  if (!control) throw new Error('Control is outside the current Assessment.')
  const expectedControlCode = control.code
  const objectives = projection.objectives.filter(item => item.controlAssessmentNodeId === controlId)
  if (objectives.length !== control.objectiveIds.length ||
      objectives.some(item => !control.objectiveIds.includes(item.assessmentFrameworkNodeId)))
    throw new Error('The canonical Objective list is incomplete.')
  const values = new Map<string, string | null>()
  const controlStatements = new Set<string>()
  let next = 0
  let failed = false
  const checkCurrent = () => {
    if (cancelled() || failed) throw new Error('Control preview changed.')
  }
  async function worker() {
    while (next < objectives.length) {
      checkCurrent()
      const objective = objectives[next++]!
      try {
        const value = record(await read(projection.scope.organizationId, projection.scope.assessmentId,
          objective.assessmentFrameworkNodeId))
        checkCurrent()
        const capabilities = record(value.capabilities)
        if (value.assessmentId !== projection.scope.assessmentId ||
            value.assessmentFrameworkNodeId !== objective.assessmentFrameworkNodeId ||
            value.objectiveCode !== objective.code || value.controlCode !== expectedControlCode ||
            capabilities.canView !== true)
          throw new Error('Canonical Objective content does not match the authorized Assessment selection.')
        const controlText = statement(value.controlStatement)
        const objectiveText = statement(value.objectiveStatement)
        if (controlText !== null) controlStatements.add(controlText)
        values.set(objective.assessmentFrameworkNodeId, objectiveText)
      } catch (error) {
        failed = true
        throw error
      }
    }
  }
  checkCurrent()
  await Promise.all(Array.from({ length: Math.min(4, objectives.length) }, () => worker()))
  checkCurrent()
  if (controlStatements.size > 1) throw new Error('Canonical Control statements disagree.')
  return {
    controlId, controlStatement: controlStatements.values().next().value ?? null,
    objectiveStatements: new Map(objectives.map(item => [
      item.assessmentFrameworkNodeId, values.get(item.assessmentFrameworkNodeId) ?? null,
    ])),
  }
}
