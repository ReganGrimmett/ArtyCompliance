import { describe, expect, it, vi } from 'vitest'
import { testProjection } from './assessmentControlMapTestFixtures'
import { loadAssessmentControlMapStatements } from './assessmentControlMapPreviewContent'

function response(id: string) {
  const projection = testProjection()
  const objective = projection.objectives.find(item => item.assessmentFrameworkNodeId === id)!
  return {
    assessmentId: projection.scope.assessmentId, assessmentFrameworkNodeId: id,
    objectiveCode: objective.code,
    controlCode: projection.controls.find(item => item.assessmentFrameworkNodeId === objective.controlAssessmentNodeId)!.code,
    capabilities: { canView: true },
    objectiveStatement: `Full canonical statement for ${id}.\nSecond paragraph.`,
    controlStatement: 'Full pinned Control requirement statement.',
    summaryNotes: { secret: 'NEVER_COPY_NOTES' },
  }
}
describe('Canonical Control Map requirement text', () => {
  it('loads full statements rather than display titles and discards narratives', async () => {
    const read = vi.fn(async (_org: string, _assessment: string, id: string) => response(id))
    const value = await loadAssessmentControlMapStatements(testProjection(), 'control-311', read)
    expect(value.controlStatement).toBe('Full pinned Control requirement statement.')
    expect(value.objectiveStatements.get('objective-a')).toContain('\nSecond paragraph.')
    expect(value.objectiveStatements.size).toBe(2)
    expect(JSON.stringify(value)).not.toContain('NEVER_COPY_NOTES')
    expect(read).toHaveBeenCalledWith('org-1', 'assessment-1', 'objective-a')
  })
  it('rejects a Control outside the pinned projection before making requests', async () => {
    const read = vi.fn()
    await expect(loadAssessmentControlMapStatements(testProjection(), 'foreign', read)).rejects.toThrow('outside')
    expect(read).not.toHaveBeenCalled()
  })
  it('rejects a response from another Assessment', async () => {
    await expect(loadAssessmentControlMapStatements(testProjection(), 'control-311',
      async (_org, _assessment, id) => ({ ...response(id), assessmentId: 'foreign' }))).rejects.toThrow('authorized')
  })
  it('rejects a response for another Objective', async () => {
    await expect(loadAssessmentControlMapStatements(testProjection(), 'control-311',
      async (_org, _assessment, id) => ({ ...response(id), assessmentFrameworkNodeId: 'foreign' }))).rejects.toThrow('authorized')
  })
  it('rejects a response linked to another Control', async () => {
    await expect(loadAssessmentControlMapStatements(testProjection(), 'control-311',
      async (_org, _assessment, id) => ({ ...response(id), controlCode: 'OTHER' }))).rejects.toThrow('authorized')
  })
  it('requires the canonical canView capability', async () => {
    await expect(loadAssessmentControlMapStatements(testProjection(), 'control-311',
      async (_org, _assessment, id) => ({ ...response(id), capabilities: { canView: false } }))).rejects.toThrow('authorized')
  })
  it('keeps genuinely missing statements null instead of inventing text from titles', async () => {
    const value = await loadAssessmentControlMapStatements(testProjection(), 'control-311',
      async (_org, _assessment, id) => ({ ...response(id), controlStatement: null, objectiveStatement: null }))
    expect(value.controlStatement).toBeNull()
    expect(value.objectiveStatements.get('objective-a')).toBeNull()
  })
  it('rejects inconsistent Control statements from the same snapshot', async () => {
    await expect(loadAssessmentControlMapStatements(testProjection(), 'control-311',
      async (_org, _assessment, id) => ({ ...response(id), controlStatement: id }))).rejects.toThrow('disagree')
  })
  it('rejects executable-shaped non-string statement data', async () => {
    await expect(loadAssessmentControlMapStatements(testProjection(), 'control-311',
      async (_org, _assessment, id) => ({ ...response(id), objectiveStatement: { html: '<script>' } }))).rejects.toThrow('invalid')
  })
  it('discards late responses when preview selection changes', async () => {
    let cancelled = false
    await expect(loadAssessmentControlMapStatements(testProjection(), 'control-311',
      async (_org, _assessment, id) => { cancelled = true; return response(id) },
      () => cancelled)).rejects.toThrow('changed')
  })
  it('does not return partially successful content when any Objective read fails', async () => {
    await expect(loadAssessmentControlMapStatements(testProjection(), 'control-311',
      async (_org, _assessment, id) => {
        if (id === 'objective-b') throw new Error('denied')
        return response(id)
      })).rejects.toThrow('denied')
  })
  it('bounds concurrent canonical reads and retains every Objective', async () => {
    const projection = testProjection()
    const objective = projection.objectives[0]!
    const control = projection.controls[0]!
    projection.objectives = Array.from({ length: 13 }, (_, index) => ({
      ...objective, assessmentFrameworkNodeId: `objective-${index}`, code: `CONTROL[${index}]`,
      controlAssessmentNodeId: control.assessmentFrameworkNodeId,
    }))
    control.objectiveIds = projection.objectives.map(item => item.assessmentFrameworkNodeId)
    control.objectiveCount = 13
    let inFlight = 0
    let peak = 0
    const result = await loadAssessmentControlMapStatements(projection, control.assessmentFrameworkNodeId,
      async (_org, _assessment, id) => {
        inFlight++
        peak = Math.max(peak, inFlight)
        await new Promise(resolve => setTimeout(resolve, 1))
        inFlight--
        return { ...response('objective-a'), assessmentFrameworkNodeId: id,
          objectiveCode: projection.objectives.find(item => item.assessmentFrameworkNodeId === id)!.code }
      })
    expect(peak).toBeLessThanOrEqual(4)
    expect(result.objectiveStatements.size).toBe(13)
  })
})
