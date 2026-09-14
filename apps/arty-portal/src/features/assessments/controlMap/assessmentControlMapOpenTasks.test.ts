import { describe, expect, it } from 'vitest'
import type { AssessmentExecutionWorkspace } from '../../../services/api/assessmentExecution'
import {
  canReadAssessmentControlMapOpenTasks, isKnownAssessmentOpenWorkItemCount,
  matchesAssessmentControlMapOpenTasks, readAssessmentControlMapOpenTasks,
} from './assessmentControlMapOpenTasks'
import { buildAssessmentControlMapProjection } from './assessmentControlMapModel'
import { queryAssessmentControlMap } from './assessmentControlMapQuery'
import { createAssessmentControlMapPresentationState } from './assessmentControlMapState'
import { testExecution } from './assessmentControlMapTestFixtures'

const permission = 'fixture.canonical.task.read'
const now = Date.parse('2026-09-14T00:00:00Z')
function execution(): AssessmentExecutionWorkspace {
  const value = testExecution()
  return {
    ...value, canViewOpenWorkItems: true, openWorkItemViewPermission: permission,
    nodes: value.nodes.map(node => ({ ...node,
      openWorkItemCount: node.assessmentFrameworkNodeId === 'objective-b' ? 1 : 0 })),
  }
}
function project(value = execution(), permitted = true) {
  return buildAssessmentControlMapProjection({
    organizationId: 'org-1', assessmentId: 'assessment-1', execution: value,
    openTasksPermitted: permitted,
  })
}
function filters(openTasks: 'any' | 'has' | 'none') {
  return { ...createAssessmentControlMapPresentationState(null).filters, openTasks }
}
function setCount(value: AssessmentExecutionWorkspace, id: string, count: number | null | undefined) {
  const node = value.nodes.find(item => item.assessmentFrameworkNodeId === id)
  if (!node) throw new Error('Unknown fixture node')
  node.openWorkItemCount = count
}

describe('Canonical open-task projection and shared query', () => {
  it('requires both the server capability and the live advertised permission', () => {
    const value = execution()
    expect(canReadAssessmentControlMapOpenTasks(value, [permission])).toBe(true)
    expect(canReadAssessmentControlMapOpenTasks(value, ['assessment.view'])).toBe(false)
    value.canViewOpenWorkItems = false
    expect(canReadAssessmentControlMapOpenTasks(value, [permission])).toBe(false)
  })
  it('rejects missing or empty permission metadata rather than guessing a role', () => {
    const value = execution()
    delete value.openWorkItemViewPermission
    expect(canReadAssessmentControlMapOpenTasks(value, [permission])).toBe(false)
    value.openWorkItemViewPermission = ''
    expect(canReadAssessmentControlMapOpenTasks(value, [''])).toBe(false)
  })
  it('fails closed when the current permission collection is absent', () => {
    expect(canReadAssessmentControlMapOpenTasks(execution(), undefined)).toBe(false)
    expect(canReadAssessmentControlMapOpenTasks(execution(), null)).toBe(false)
  })
  it('makes old execution payloads unavailable instead of deriving open state from totals', () => {
    const value = testExecution()
    expect(readAssessmentControlMapOpenTasks(value, true).available).toBe(false)
    expect(project(value).objectives.every(node => node.openWorkItemCount === null)).toBe(true)
  })
  it('defaults the model caller to no open-task access', () => {
    const value = buildAssessmentControlMapProjection({
      organizationId: 'org-1', assessmentId: 'assessment-1', execution: execution(),
    })
    expect(value.openTasksAvailable).toBe(false)
    expect(value.objectives.every(node => node.openWorkItemCount === null)).toBe(true)
  })
  it('publishes known zero and positive counts separately', () => {
    const snapshot = readAssessmentControlMapOpenTasks(execution(), true)
    expect(snapshot.available).toBe(true)
    expect(snapshot.counts.get('objective-a')).toBe(0)
    expect(snapshot.counts.get('objective-b')).toBe(1)
  })
  it('redacts every optional count when access is denied', () => {
    const value = project(execution(), false)
    expect(value.openTasksAvailable).toBe(false)
    expect([...value.objectives, ...value.controls, ...value.families]
      .every(node => node.openWorkItemCount === null)).toBe(true)
  })
  it('invalidates the complete optional snapshot if one node count is absent', () => {
    const value = execution()
    setCount(value, 'objective-a', undefined)
    const result = project(value)
    expect(result.openTasksAvailable).toBe(false)
    expect(result.objectives.every(node => node.openWorkItemCount === null)).toBe(true)
  })
  it('invalidates the complete optional snapshot if one node count is null', () => {
    const value = execution()
    setCount(value, 'control-311', null)
    expect(project(value).openTasksAvailable).toBe(false)
  })
  it('rejects negative, fractional, nonfinite and unsafe numeric counts', () => {
    for (const value of [-1, 0.5, NaN, Infinity, Number.MAX_SAFE_INTEGER + 1]) {
      expect(isKnownAssessmentOpenWorkItemCount(value)).toBe(false)
      const fixture = execution()
      setCount(fixture, 'objective-b', value)
      expect(project(fixture).openTasksAvailable).toBe(false)
    }
  })
  it('rejects numeric strings and does not normalize them into authorized data', () => {
    for (const value of ['0', '1', '', null, undefined, true]) {
      expect(isKnownAssessmentOpenWorkItemCount(value)).toBe(false)
      expect(matchesAssessmentControlMapOpenTasks(value, 'none')).toBe(false)
      expect(matchesAssessmentControlMapOpenTasks(value, 'has')).toBe(false)
    }
  })
  it('does not let duplicate node identities form a complete optional snapshot', () => {
    const value = execution()
    value.nodes.push({ ...value.nodes[0] })
    expect(readAssessmentControlMapOpenTasks(value, true).available).toBe(false)
  })
  it('does not mutate the canonical execution input', () => {
    const value = execution()
    const before = JSON.stringify(value)
    project(value)
    expect(JSON.stringify(value)).toBe(before)
  })
  it('preserves the existing generic work-item count independently', () => {
    const value = execution()
    const node = value.nodes.find(item => item.assessmentFrameworkNodeId === 'objective-b')!
    node.workItemCount = 9
    const result = project(value).objectives.find(item => item.assessmentFrameworkNodeId === 'objective-b')!
    expect(result.workItemCount).toBe(9)
    expect(result.openWorkItemCount).toBe(1)
  })
  it('does not sum direct counts into a parent or invent inherited task links', () => {
    const value = execution()
    setCount(value, 'objective-a', 1)
    const result = project(value)
    expect(result.controls.find(node => node.assessmentFrameworkNodeId === 'control-311')?.openWorkItemCount).toBe(0)
    expect(result.families.find(node => node.assessmentFrameworkNodeId === 'family-ac')?.openWorkItemCount).toBe(0)
  })
  it('matches Has open tasks using the authoritative open count only', () => {
    const result = queryAssessmentControlMap(project(), '', filters('has'), now)
    expect([...result.objectiveIds]).toEqual(['objective-b'])
    expect([...result.controlIds]).toEqual(['control-311'])
    expect([...result.familyIds]).toEqual(['family-ac'])
  })
  it('does not match completed-only work represented by a positive total and zero open count', () => {
    const value = execution()
    setCount(value, 'objective-b', 0)
    expect(value.nodes.find(node => node.assessmentFrameworkNodeId === 'objective-b')?.workItemCount).toBe(1)
    expect(queryAssessmentControlMap(project(value), '', filters('has'), now).objectiveIds.size).toBe(0)
  })
  it('matches No open tasks only on known-zero Objectives', () => {
    const result = queryAssessmentControlMap(project(), '', filters('none'), now)
    expect([...result.objectiveIds].sort()).toEqual(['objective-a', 'objective-c'])
  })
  it('keeps unrelated filters usable when task data is unavailable and task filter is Any', () => {
    const result = queryAssessmentControlMap(project(testExecution()), 'audit', filters('any'), now)
    expect([...result.objectiveIds]).toEqual(['objective-c'])
  })
  it('returns no task-filter matches for an unavailable or partial snapshot', () => {
    for (const filter of ['has', 'none'] as const) {
      const result = queryAssessmentControlMap(project(testExecution()), '', filters(filter), now)
      expect(result.objectiveIds.size).toBe(0)
      expect(result.controlIds.size).toBe(0)
      expect(result.familyIds.size).toBe(0)
    }
  })
  it('intersects open tasks and assignment on the same Objective, not different siblings', () => {
    const value = { ...filters('has'), assignedAssessorUserIds: ['assessor-1'] }
    expect(queryAssessmentControlMap(project(), '', value, now).objectiveIds.size).toBe(0)
  })
  it('intersects open tasks and method on the same Objective', () => {
    const value = { ...filters('has'), assessmentMethods: ['Interview'] }
    expect([...queryAssessmentControlMap(project(), '', value, now).objectiveIds]).toEqual(['objective-b'])
    value.assessmentMethods = ['Examine']
    expect(queryAssessmentControlMap(project(), '', value, now).objectiveIds.size).toBe(0)
  })
  it('preserves search and Family restrictions with the open-task predicate', () => {
    expect(queryAssessmentControlMap(project(), 'audit', filters('has'), now).controlIds.size).toBe(0)
    const value = { ...filters('has'), familyAssessmentNodeIds: ['family-au'] }
    expect(queryAssessmentControlMap(project(), '', value, now).familyIds.size).toBe(0)
  })
  it('matches direct Control task links without marking unlinked Objectives', () => {
    const value = execution()
    setCount(value, 'objective-b', 0)
    setCount(value, 'control-311', 2)
    const result = queryAssessmentControlMap(project(value), '', filters('has'), now)
    expect([...result.controlIds]).toEqual(['control-311'])
    expect(result.objectiveIds.size).toBe(0)
  })
  it('does not use a direct Control link to satisfy an unrelated Objective predicate', () => {
    const value = execution()
    setCount(value, 'objective-b', 0)
    setCount(value, 'control-311', 1)
    const result = queryAssessmentControlMap(project(value), '', {
      ...filters('has'), assignedAssessorUserIds: ['assessor-1'],
    }, now)
    expect(result.controlIds.size).toBe(0)
    expect(result.objectiveIds.size).toBe(0)
  })
  it('supports direct task links on Controls with no Objectives', () => {
    const value = execution()
    value.nodes = value.nodes.filter(node => node.parentAssessmentNodeId !== 'control-311')
    setCount(value, 'control-311', 1)
    const result = queryAssessmentControlMap(project(value), '', filters('has'), now)
    expect([...result.controlIds]).toEqual(['control-311'])
    expect(result.objectiveIds.size).toBe(0)
  })
  it('supports direct Family task links without inventing Control links', () => {
    const value = execution()
    setCount(value, 'objective-b', 0)
    setCount(value, 'family-au', 1)
    const result = queryAssessmentControlMap(project(value), '', filters('has'), now)
    expect([...result.familyIds]).toEqual(['family-au'])
    expect(result.controlIds.size).toBe(0)
  })
  it('treats an authorized empty Framework snapshot as complete, not unavailable', () => {
    const value = execution()
    value.nodes = []
    const result = project(value)
    expect(result.openTasksAvailable).toBe(true)
    expect(queryAssessmentControlMap(result, '', filters('none'), now).familyIds.size).toBe(0)
  })
  it('updates open-task matches from the next execution snapshot without retaining stale counts', () => {
    const first = execution()
    const second = execution()
    setCount(second, 'objective-b', 0)
    expect(queryAssessmentControlMap(project(first), '', filters('has'), now).objectiveIds.size).toBe(1)
    expect(queryAssessmentControlMap(project(second), '', filters('has'), now).objectiveIds.size).toBe(0)
    expect(first.nodes.find(node => node.assessmentFrameworkNodeId === 'objective-b')?.openWorkItemCount).toBe(1)
  })
  it('never broadens the existing pinned Assessment scope', () => {
    const value = execution()
    value.assessmentId = 'foreign-assessment'
    expect(() => project(value)).toThrow()
  })
})
