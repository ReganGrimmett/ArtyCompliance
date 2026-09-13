import { describe, expect, it } from 'vitest'
import { largeControlMapProjection } from './assessmentControlMapScaleFixtures'
import {
  assessmentControlMapAspect, assessmentControlMapViewport, buildAssessmentControlMapOrbitalLayout,
  orbitalReadableScaleFloor,
} from './assessmentControlMapOrbitalLayout'

const focus = { level: 'controls' as const, familyId: null, controlId: null }
describe('Full-scale Orbital readability', () => {
  it('exercises all 14 Domains, 110 Controls and 320 Objectives rather than a tiny fixture', () => {
    const projection = largeControlMapProjection()
    expect(projection.metrics).toMatchObject({ familyCount: 14, controlCount: 110, objectiveCount: 320 })
    const layout = buildAssessmentControlMapOrbitalLayout(projection, focus)
    expect(layout.nodes.filter(item => item.kind === 'family')).toHaveLength(14)
    expect(layout.nodes.filter(item => item.kind === 'control')).toHaveLength(0)
    expect(projection.controls).toHaveLength(110)
  })
  it('does not collapse default readable sizing to fit a dense hierarchy into the viewport', () => {
    const viewport = { width: 980, height: 560 }
    const layout = buildAssessmentControlMapOrbitalLayout(largeControlMapProjection(), focus,
      assessmentControlMapAspect(viewport))
    const value = assessmentControlMapViewport(layout, viewport, 100, false)
    expect(value.width).toBeLessThanOrEqual(viewport.width)
    expect(value.height).toBeLessThanOrEqual(viewport.height)
    expect(value.scale).toBeGreaterThanOrEqual(orbitalReadableScaleFloor)
    expect(26 * value.scale).toBeGreaterThanOrEqual(14)
    expect(20 * value.scale).toBeGreaterThanOrEqual(11)
    expect(layout.nodes.find(item => item.kind === 'framework')!.radius * 2 * value.scale).toBeGreaterThan(145)
    expect(layout.nodes.find(item => item.kind === 'family')!.radius * 2 * value.scale).toBeGreaterThan(88)
  })
  it('makes Fit overview an explicit full-extent view rather than the default readable mode', () => {
    const layout = buildAssessmentControlMapOrbitalLayout(largeControlMapProjection(), focus)
    const value = assessmentControlMapViewport(layout, { width: 400, height: 280 }, 100, true)
    expect(value.width).toBeLessThanOrEqual(400.001)
    expect(value.height).toBeLessThanOrEqual(280.001)
    expect(value.scale).toBeLessThan(orbitalReadableScaleFloor)
  })
  it('changes only visualization dimensions when zoom changes', () => {
    const layout = buildAssessmentControlMapOrbitalLayout(largeControlMapProjection(), focus)
    const before = assessmentControlMapViewport(layout, { width: 980, height: 560 }, 100, false)
    const after = assessmentControlMapViewport(layout, { width: 980, height: 560 }, 110, false)
    expect(after.scale / before.scale).toBeCloseTo(1.1)
    expect(after.width / before.width).toBeCloseTo(1.1)
  })
  it('prevents bubble overlap in the full unfiltered synthetic hierarchy', () => {
    const layout = buildAssessmentControlMapOrbitalLayout(largeControlMapProjection(), focus)
    for (let left = 0; left < layout.nodes.length; left++) {
      for (let right = left + 1; right < layout.nodes.length; right++) {
        const a = layout.nodes[left]!
        const b = layout.nodes[right]!
        expect(Math.hypot(a.x - b.x, a.y - b.y)).toBeGreaterThanOrEqual(a.radius + b.radius - .001)
      }
    }
  })
  it('keeps every Control of the focused Family bounded without unrelated satellites', () => {
    const projection = largeControlMapProjection()
    const layout = buildAssessmentControlMapOrbitalLayout(projection,
      { ...focus, familyId: 'large-family-0' })
    expect(layout.nodes.filter(item => item.kind === 'control' && !item.contextual)).toHaveLength(22)
    expect(layout.nodes.filter(item => item.kind === 'family')).toHaveLength(1)
    expect(layout.nodes.filter(item => item.kind === 'control')).toHaveLength(22)
    for (const node of layout.nodes) {
      expect(node.x - node.radius).toBeGreaterThanOrEqual(0)
      expect(node.y - node.radius).toBeGreaterThanOrEqual(0)
      expect(node.x + node.radius).toBeLessThanOrEqual(layout.width)
      expect(node.y + node.radius).toBeLessThanOrEqual(layout.height)
    }
  })
})
