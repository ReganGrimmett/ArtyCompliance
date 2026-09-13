import { describe, expect, it } from 'vitest'
import { buildAssessmentControlMapOrbitalLayout } from './assessmentControlMapOrbitalLayout'
import { testProjection } from './assessmentControlMapTestFixtures'

const focus = { level: 'controls' as const, familyId: null, controlId: null }
describe('Orbital deterministic geometry', () => {
  it('renders the pinned Framework and every Family without Control satellites', () => {
    const p = testProjection()
    const result = buildAssessmentControlMapOrbitalLayout(p, focus)
    expect(result.nodes.filter(node => node.kind === 'framework')).toHaveLength(1)
    expect(result.nodes.filter(node => node.kind === 'family')).toHaveLength(2)
    expect(result.nodes.filter(node => node.kind === 'control')).toHaveLength(0)
    expect(result.nodes[0]?.key).toBe('framework:pinned-version-1')
  })
  it('is invariant to input ordering', () => {
    const p = testProjection()
    expect(buildAssessmentControlMapOrbitalLayout({ ...p, families: [...p.families].reverse(),
      controls: [...p.controls].reverse(), objectives: [...p.objectives].reverse() }, focus))
      .toEqual(buildAssessmentControlMapOrbitalLayout(p, focus))
  })
  it('does not rearrange nodes when canonical status changes', () => {
    const p = testProjection()
    const updated = { ...p, controls: p.controls.map(item => ({ ...item, status: 'not-met' as const })) }
    expect(buildAssessmentControlMapOrbitalLayout(updated, focus))
      .toEqual(buildAssessmentControlMapOrbitalLayout(p, focus))
  })
  it('connects each Control only to its own Family', () => {
    const layout = buildAssessmentControlMapOrbitalLayout(testProjection(), { ...focus, familyId: 'family-ac' })
    expect(layout.links).toContainEqual({ from: 'family:family-ac', to: 'control:control-311' })
    expect(layout.links).not.toContainEqual({ from: 'family:family-au', to: 'control:control-311' })
  })
  it('renders only the focused Family and its Controls', () => {
    const layout = buildAssessmentControlMapOrbitalLayout(testProjection(), { ...focus, familyId: 'family-ac' })
    expect(layout.nodes.find(node => node.assessmentNodeId === 'family-ac')?.contextual).toBe(false)
    expect(layout.nodes.some(node => node.assessmentNodeId === 'family-au')).toBe(false)
    expect(layout.nodes.some(node => node.assessmentNodeId === 'control-331')).toBe(false)
    expect(layout.nodes.filter(node => node.kind === 'control')).toHaveLength(1)
  })
  it('projects only the selected Controls Objectives in Objective mode', () => {
    const result = buildAssessmentControlMapOrbitalLayout(testProjection(),
      { level: 'objectives', familyId: 'family-ac', controlId: 'control-311' })
    expect(result.nodes.filter(node => node.kind === 'objective').map(node => node.assessmentNodeId))
      .toEqual(['objective-a', 'objective-b'])
  })
  it('bounds every node and keeps all coordinates finite', () => {
    const result = buildAssessmentControlMapOrbitalLayout(testProjection(), focus)
    for (const node of result.nodes) {
      expect(Number.isFinite(node.x) && Number.isFinite(node.y)).toBe(true)
      expect(node.x - node.radius).toBeGreaterThanOrEqual(0)
      expect(node.y - node.radius).toBeGreaterThanOrEqual(0)
      expect(node.x + node.radius).toBeLessThanOrEqual(result.width)
      expect(node.y + node.radius).toBeLessThanOrEqual(result.height)
    }
  })
  it('handles an empty authorized hierarchy without non-finite dimensions', () => {
    const p = testProjection()
    const result = buildAssessmentControlMapOrbitalLayout({ ...p, families: [], controls: [], objectives: [] }, focus)
    expect(result.nodes).toHaveLength(1)
    expect(result.width).toBeGreaterThan(0)
    expect(result.height).toBeGreaterThan(0)
  })
})
