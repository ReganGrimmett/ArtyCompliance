import { describe, expect, it, vi } from 'vitest'
import {
  assessmentControlMapSelection, assessmentControlMapRequirementsUrl,
  createAssessmentControlMapNavigationBridge, canLeaveAssessmentObjectiveForControlMap,
} from './assessmentControlMapNavigation'
import { testProjection } from './assessmentControlMapTestFixtures'

describe('Control Map canonical navigation boundary', () => {
  it('derives all three canonical Requirements identities for an Objective', () => {
    expect(assessmentControlMapSelection(testProjection(), 'objective-b'))
      .toEqual({ domainId: 'family-ac', controlId: 'control-311', objectiveId: 'objective-b' })
  })
  it('rejects a target outside the authorized projection', () => {
    expect(() => assessmentControlMapSelection(testProjection(), 'foreign-node')).toThrow('outside')
  })
  it('preserves unrelated query parameters, path and fragment', () => {
    const url = assessmentControlMapRequirementsUrl('https://arty.test/assessments/assessment-1?filter=mine&reqObjective=old#anchor',
      assessmentControlMapSelection(testProjection(), 'control-311'))
    expect(url.pathname).toBe('/assessments/assessment-1')
    expect(url.searchParams.get('filter')).toBe('mine')
    expect(url.searchParams.get('section')).toBe('requirements')
    expect(url.searchParams.has('reqObjective')).toBe(false)
    expect(url.hash).toBe('#anchor')
  })
  it('awaits the Objective leave guard before selecting through Requirements', async () => {
    const bridge = createAssessmentControlMapNavigationBridge()
    bridge.activate()
    const events: string[] = []
    bridge.registerRequirements({ read: () => assessmentControlMapSelection(testProjection(), 'objective-a'),
      select: () => events.push('select') })
    bridge.registerLeaveGuard('objective-a', async () => { events.push('flush'); await Promise.resolve(); return true })
    await bridge.navigate(testProjection, 'objective-b', true, () => events.push('wrong-port'))
    expect(events).toEqual(['flush', 'select'])
  })
  it('fails closed when the current Objective has no registered save guard', async () => {
    const bridge = createAssessmentControlMapNavigationBridge()
    bridge.activate()
    const select = vi.fn()
    bridge.registerRequirements({ read: () => assessmentControlMapSelection(testProjection(), 'objective-a'), select })
    await expect(bridge.navigate(testProjection, 'objective-b', true, vi.fn())).rejects.toThrow('Navigation paused')
    expect(select).not.toHaveBeenCalled()
  })
  it('does not leave an Objective when its save guard rejects navigation', async () => {
    const bridge = createAssessmentControlMapNavigationBridge()
    bridge.activate()
    const select = vi.fn()
    bridge.registerRequirements({ read: () => assessmentControlMapSelection(testProjection(), 'objective-a'), select })
    bridge.registerLeaveGuard('objective-a', async () => false)
    await expect(bridge.navigate(testProjection, 'objective-b', true, vi.fn())).rejects.toThrow('Navigation paused')
    expect(select).not.toHaveBeenCalled()
  })
  it('cancels an in-flight jump when the map closes', async () => {
    const bridge = createAssessmentControlMapNavigationBridge()
    bridge.activate()
    const select = vi.fn()
    bridge.registerRequirements({ read: () => assessmentControlMapSelection(testProjection(), 'objective-a'), select })
    bridge.registerLeaveGuard('objective-a', async () => { bridge.cancel(); return true })
    await expect(bridge.navigate(testProjection, 'objective-b', true, vi.fn())).rejects.toThrow('cancelled')
    expect(select).not.toHaveBeenCalled()
  })
  it('revalidates pinned Framework scope after asynchronous save completion', async () => {
    const bridge = createAssessmentControlMapNavigationBridge()
    bridge.activate()
    let p = testProjection()
    const select = vi.fn()
    bridge.registerRequirements({ read: () => assessmentControlMapSelection(p, 'objective-a'), select })
    bridge.registerLeaveGuard('objective-a', async () => {
      p = { ...p, scope: { ...p.scope, frameworkVersionId: 'changed-version' } }; return true
    })
    await expect(bridge.navigate(() => p, 'objective-b', true, vi.fn())).rejects.toThrow('Framework version changed')
    expect(select).not.toHaveBeenCalled()
  })
  it('uses the canonical section callback when Requirements is not mounted', async () => {
    const bridge = createAssessmentControlMapNavigationBridge()
    bridge.activate()
    const open = vi.fn()
    await bridge.navigate(testProjection, 'control-311', false, open)
    expect(open).toHaveBeenCalledWith({ domainId: 'family-ac', controlId: 'control-311', objectiveId: null })
  })
  it('allows only a settled clean Objective to leave', () => {
    const clean = { loaded: true, pendingMutations: 0, mutationFailed: false, conflictFailed: false,
      narrativeDirty: false, recoveryConflict: false, providerNotesSettled: true }
    expect(canLeaveAssessmentObjectiveForControlMap(clean)).toBe(true)
    for (const change of [
      { loaded: false }, { pendingMutations: 1 }, { mutationFailed: true }, { conflictFailed: true },
      { narrativeDirty: true }, { recoveryConflict: true }, { providerNotesSettled: false },
    ]) expect(canLeaveAssessmentObjectiveForControlMap({ ...clean, ...change })).toBe(false)
  })
  it('rejects concurrent navigation without issuing a second selection', async () => {
    const bridge = createAssessmentControlMapNavigationBridge()
    bridge.activate()
    let release: ((value: boolean) => void) | undefined
    bridge.registerRequirements({ read: () => assessmentControlMapSelection(testProjection(), 'objective-a'), select: vi.fn() })
    bridge.registerLeaveGuard('objective-a', () => new Promise<boolean>(resolve => { release = resolve }))
    const first = bridge.navigate(testProjection, 'objective-b', true, vi.fn())
    await expect(bridge.navigate(testProjection, 'objective-b', true, vi.fn())).rejects.toThrow('not available')
    release?.(true)
    await first
  })
  it('invalidates pending navigation when the workspace scope unmounts', async () => {
    const bridge = createAssessmentControlMapNavigationBridge()
    const deactivate = bridge.activate()
    const select = vi.fn()
    bridge.registerRequirements({ read: () => assessmentControlMapSelection(testProjection(), 'objective-a'), select })
    bridge.registerLeaveGuard('objective-a', async () => { deactivate(); return true })
    await expect(bridge.navigate(testProjection, 'objective-b', true, vi.fn())).rejects.toThrow('cancelled')
    expect(select).not.toHaveBeenCalled()
  })
  it('revalidates that the target still exists after saving', async () => {
    const bridge = createAssessmentControlMapNavigationBridge()
    bridge.activate()
    let p = testProjection()
    const select = vi.fn()
    bridge.registerRequirements({ read: () => assessmentControlMapSelection(testProjection(), 'objective-a'), select })
    bridge.registerLeaveGuard('objective-a', async () => {
      p = { ...p, objectives: p.objectives.filter(item => item.assessmentFrameworkNodeId !== 'objective-b') }
      return true
    })
    await expect(bridge.navigate(() => p, 'objective-b', true, vi.fn())).rejects.toThrow('outside')
    expect(select).not.toHaveBeenCalled()
  })

})
