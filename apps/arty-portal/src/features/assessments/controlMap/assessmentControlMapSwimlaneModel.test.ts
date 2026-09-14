import { describe, expect, it } from 'vitest'
import { buildAssessmentControlMapProjection } from './assessmentControlMapModel'
import { testProjection, testExecution } from './assessmentControlMapTestFixtures'
import { largeControlMapProjection } from './assessmentControlMapScaleFixtures'
import { queryAssessmentControlMap } from './assessmentControlMapQuery'
import { createAssessmentControlMapPresentationState } from './assessmentControlMapState'
import {
  buildAssessmentControlMapSwimlanes, compareSwimlaneCanonicalOrder, enterAssessmentControlMapSwimlane,
  swimlaneDimensions, type SwimlaneEvidenceRecord,
} from './assessmentControlMapSwimlaneModel'
import { focusAssessmentControlMapDomainForView, resetAssessmentControlMapForView, setAssessmentControlMapLevelForView } from './assessmentControlMapViewActions'

function state() { return createAssessmentControlMapPresentationState(null) }
function request(id: string, overrides: Partial<SwimlaneEvidenceRecord> = {}): SwimlaneEvidenceRecord {
  return { id, assessmentId: 'assessment-1', targetOrganizationId: 'org-1', requirementNodeId: 'control-311',
    status: 'Under Review', ...overrides }
}
function model(p = testProjection(), evidence: readonly SwimlaneEvidenceRecord[] | null = [], focus: string | null = null, search = '') {
  return buildAssessmentControlMapSwimlanes(p, queryAssessmentControlMap(p, search, state().filters, 0), focus, evidence)
}

describe('Swimlane canonical projection and counted Evidence Requests', () => {
  it('projects all 14 Families and all 110 Controls exactly once', () => {
    const value = model(largeControlMapProjection())
    expect(value.lanes).toHaveLength(14)
    const ids = value.lanes.flatMap(lane => lane.controls.map(control => control.assessmentFrameworkNodeId))
    expect(ids).toHaveLength(110)
    expect(new Set(ids).size).toBe(110)
  })
  it('retains canonical Family sequence when source arrays are shuffled', () => {
    const p = largeControlMapProjection()
    const before = model(p).lanes.map(lane => lane.family.code)
    const value = model({ ...p, families: [...p.families].reverse(), controls: [...p.controls].reverse() })
    expect(value.lanes.map(lane => lane.family.code)).toEqual(before)
  })
  it('retains authoritative sortOrder even when an identifier has a different numeric suffix', () => {
    const values = [{ code: '3.1.2', sortOrder: 20, assessmentFrameworkNodeId: 'a' },
      { code: '3.1.10', sortOrder: 10, assessmentFrameworkNodeId: 'b' }]
    expect(values.sort(compareSwimlaneCanonicalOrder).map(value => value.code)).toEqual(['3.1.10', '3.1.2'])
  })
  it('uses natural numeric ordering rather than lexicographic identifier ties', () => {
    const values = ['3.1.10', '3.1.9', '3.1.2'].map(code => ({ code, sortOrder: 1, assessmentFrameworkNodeId: code }))
    expect(values.sort(compareSwimlaneCanonicalOrder).map(value => value.code)).toEqual(['3.1.2', '3.1.9', '3.1.10'])
  })
  it('retains every Objective in its actual Control group', () => {
    const value = model()
    expect(value.lanes[0]!.objectivesByControl.get('control-311')!.map(objective => objective.assessmentFrameworkNodeId))
      .toEqual(['objective-a', 'objective-b'])
    expect(value.lanes[1]!.objectivesByControl.get('control-331')).toHaveLength(1)
  })
  it('copies canonical completion and status rather than calculating new rollups', () => {
    const p = testProjection()
    const value = model(p)
    for (const lane of value.lanes) expect(lane.family).toBe(p.families.find(f => f.assessmentFrameworkNodeId === lane.family.assessmentFrameworkNodeId))
    expect(value.lanes.flatMap(lane => lane.statusCounts).reduce((sum, item) => sum + item.count, 0)).toBe(p.objectives.length)
  })
  it('counts two request identities with the same status as two requests', () => {
    const value = model(testProjection(), [request('r1'), request('r2')])
    expect(value.lanes[0]!.outstandingRequestCount).toBe(2)
    expect(value.outstandingRequestCount).toBe(2)
  })
  it('excludes resolved requests using resolvedAtUtc rather than guessed status names', () => {
    const value = model(testProjection(), [request('r1', { resolvedAtUtc: '2026-09-01T12:00:00Z' }),
      request('r2', { status: 'Custom configured status', resolvedAtUtc: null })])
    expect(value.outstandingRequestCount).toBe(1)
  })
  it('distinguishes unavailable data from a complete empty request result', () => {
    expect(model(testProjection(), null).lanes[0]!.outstandingRequestCount).toBeNull()
    expect(model(testProjection(), []).lanes[0]!.outstandingRequestCount).toBe(0)
  })
  it('counts unlinked requests at Assessment level without assigning an arbitrary Family', () => {
    const value = model(testProjection(), [request('r1', { requirementNodeId: null })])
    expect(value.unlinkedRequestCount).toBe(1)
    expect(value.lanes.every(lane => lane.outstandingRequestCount === 0)).toBe(true)
  })
  it('rejects request data for another target Organization', () => {
    expect(() => model(testProjection(), [request('r1', { targetOrganizationId: 'other' })])).toThrow()
  })
  it('rejects request data for another Assessment', () => {
    expect(() => model(testProjection(), [request('r1', { assessmentId: 'other' })])).toThrow()
  })
  it('rejects request links outside the pinned Control hierarchy', () => {
    expect(() => model(testProjection(), [request('r1', { requirementNodeId: 'other' })])).toThrow()
  })
  it('rejects duplicate request identities rather than inflating summaries', () => {
    expect(() => model(testProjection(), [request('r1'), request('r1')])).toThrow()
  })
  it('rejects invalid resolution timestamps', () => {
    expect(() => model(testProjection(), [request('r1', { resolvedAtUtc: 'invalid' })])).toThrow()
  })
  it('keeps nonmatching lanes and controls in their original positions', () => {
    const value = model(testProjection(), [], null, 'audit records')
    expect(value.lanes).toHaveLength(2)
    expect(value.lanes[0]!.muted).toBe(true)
    expect(value.lanes[1]!.muted).toBe(false)
    expect(value.lanes.flatMap(lane => lane.controls)).toHaveLength(2)
  })
  it('emphasizes a focused Family without removing contextual rows', () => {
    const value = model(testProjection(), [], 'family-ac')
    expect(value.lanes).toHaveLength(2)
    expect(value.lanes[0]!.focused).toBe(true)
    expect(value.lanes[1]!.muted).toBe(true)
  })
  it('fails closed for an unknown explicit Family focus', () => {
    expect(() => model(testProjection(), [], 'foreign')).toThrow()
  })
  it('rejects duplicate or orphaned hierarchy identities', () => {
    const p = testProjection()
    expect(() => model({ ...p, controls: [...p.controls, p.controls[0]!] })).toThrow()
    expect(() => model({ ...p, objectives: [{ ...p.objectives[0]!, controlAssessmentNodeId: 'foreign' }] })).toThrow()
  })
  it('does not mutate the projection or request snapshot', () => {
    const p = testProjection()
    const records = [request('r1')]
    const before = JSON.stringify([p, records])
    model(p, records)
    expect(JSON.stringify([p, records])).toBe(before)
  })
  it('keeps an empty authorized Framework representable', () => {
    const execution = testExecution()
    execution.nodes = []
    const p = buildAssessmentControlMapProjection({ organizationId: 'org-1', assessmentId: 'assessment-1', execution })
    expect(model(p).lanes).toHaveLength(0)
  })
  it('does not infer open task counts from work-item aggregates', () => {
    const value = model()
    expect(value.lanes[0]!.family.workItemCount).toBeGreaterThan(0)
    expect(value.lanes[0]).not.toHaveProperty('openTaskCount')
  })
})
describe('Swimlane presentation actions and readable sizes', () => {
  it('starts at Controls without losing a selected Family, Control, query or mode', () => {
    const original = { ...state(), focusedFamilyAssessmentNodeId: 'family-ac', focusedControlAssessmentNodeId: 'control-311',
      search: 'audit', displayMode: 'both' as const, zoomPercent: 120 }
    const value = enterAssessmentControlMapSwimlane(original, true)
    expect(value).toEqual({ ...original, visualization: 'swimlane', level: 'controls' })
  })
  it('retains a deliberate Families or Objectives level on a later view switch', () => {
    const original = { ...state(), level: 'objectives' as const }
    expect(enterAssessmentControlMapSwimlane(original, false).level).toBe('objectives')
  })
  it('resets to the full lane view without deleting analytical filters', () => {
    const original = { ...enterAssessmentControlMapSwimlane(state(), true), focusedFamilyAssessmentNodeId: 'family-ac', search: 'x' }
    const value = resetAssessmentControlMapForView(original)
    expect(value.level).toBe('controls')
    expect(value.focusedFamilyAssessmentNodeId).toBeNull()
    expect(value.search).toBe('x')
    expect(value.filters).toBe(original.filters)
  })
  it('keeps Controls active when clearing lane focus and supports Families summary', () => {
    const original = enterAssessmentControlMapSwimlane(state(), true)
    expect(focusAssessmentControlMapDomainForView(original, null).level).toBe('controls')
    expect(setAssessmentControlMapLevelForView(original, 'families', testProjection()).level).toBe('families')
  })
  it('preserves a minimum 44px target and 14px label even at minimum zoom', () => {
    const value = swimlaneDimensions(60)
    expect(value.hit).toBeGreaterThanOrEqual(44)
    expect(value.label).toBeGreaterThanOrEqual(14)
    expect(swimlaneDimensions(NaN)).toEqual(swimlaneDimensions(100))
  })
})
