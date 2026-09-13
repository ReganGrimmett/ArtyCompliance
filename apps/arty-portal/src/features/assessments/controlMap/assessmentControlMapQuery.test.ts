import { describe, expect, it } from 'vitest'
import {
  assessmentControlMapActiveFilterCount, assessmentControlMapEvidencePattern,
  assessmentControlMapStatusTone, queryAssessmentControlMap,
} from './assessmentControlMapQuery'
import { createAssessmentControlMapPresentationState } from './assessmentControlMapState'
import { testProjection } from './assessmentControlMapTestFixtures'

const now = Date.parse('2026-09-13T12:00:00Z')
const empty = () => createAssessmentControlMapPresentationState(null).filters
describe('Control Map search and filters', () => {
  it('returns all authorized Objectives without filters', () => {
    expect(queryAssessmentControlMap(testProjection(), '', empty(), now).objectiveIds.size).toBe(3)
  })
  it('finds Objective text and emphasizes both ancestors', () => {
    const result = queryAssessmentControlMap(testProjection(), 'permitted transactions', empty(), now)
    expect([...result.objectiveIds]).toEqual(['objective-b'])
    expect([...result.controlIds]).toEqual(['control-311'])
    expect([...result.familyIds]).toEqual(['family-ac'])
  })
  it('matches the pinned Framework name across the full hierarchy', () => {
    expect(queryAssessmentControlMap(testProjection(), 'Test Framework', empty(), now).objectiveIds.size).toBe(3)
  })
  it('matches short bracketed Objective identifiers', () => {
    expect([...queryAssessmentControlMap(testProjection(), '[b]', empty(), now).objectiveIds]).toEqual(['objective-b'])
  })
  it('intersects method and assessor filters on the same Objective', () => {
    expect(queryAssessmentControlMap(testProjection(), '', { ...empty(),
      assessmentMethods: ['Interview'], assignedAssessorUserIds: ['assessor-1'] }, now).objectiveIds.size).toBe(0)
  })
  it('uses canonical request statuses rather than uploaded evidence counts', () => {
    expect(queryAssessmentControlMap(testProjection(), '', { ...empty(),
      evidenceRequestStatuses: ['Under Review'] }, now).objectiveIds.size).toBe(2)
    expect(queryAssessmentControlMap(testProjection(), '', { ...empty(),
      evidenceRequestStatuses: ['Invented'] }, now).objectiveIds.size).toBe(0)
  })
  it('uses canonical status for Needs Evidence', () => {
    expect([...queryAssessmentControlMap(testProjection(), '', { ...empty(), needsEvidence: true }, now).objectiveIds])
      .toEqual(['objective-b'])
  })
  it('applies finding and collected evidence presence', () => {
    expect([...queryAssessmentControlMap(testProjection(), '', { ...empty(), findings: 'has', evidence: 'has' }, now).objectiveIds])
      .toEqual(['objective-a'])
  })
  it('excludes missing and future dates from a bounded updated filter', () => {
    const p = testProjection()
    const index = p.objectives.findIndex(item => item.assessmentFrameworkNodeId === 'objective-b')
    p.objectives[index] = { ...p.objectives[index]!, updatedAtUtc: '2026-09-14T12:00:00Z' }
    expect([...queryAssessmentControlMap(p, '', { ...empty(), updatedWithinDays: 7 }, now).objectiveIds])
      .toEqual(['objective-a'])
  })
  it('counts active filters without counting map search', () => {
    expect(assessmentControlMapActiveFilterCount({ ...empty(), statuses: ['trending-met'],
      familyAssessmentNodeIds: ['family-ac'], needsEvidence: false })).toBe(3)
  })
  it('uses canonical status color families including neutral Not Applicable', () => {
    expect(['trending-met', 'needs-evidence', 'trending-not-met', 'in-progress', 'not-applicable'].map(
      value => assessmentControlMapStatusTone(value as Parameters<typeof assessmentControlMapStatusTone>[0]),
    )).toEqual(['success', 'warning', 'error', 'info', 'neutral'])
  })
  it('keeps Evidence patterns stable without inventing request terminology', () => {
    expect(assessmentControlMapEvidencePattern(['Under Review', 'Open']))
      .toEqual(assessmentControlMapEvidencePattern(['Open', 'Under Review', 'Open']))
    expect(assessmentControlMapEvidencePattern([]).key).toBe('none')
    expect(assessmentControlMapEvidencePattern(['Custom canonical state']).label).toBe('Custom canonical state')
  })
})
