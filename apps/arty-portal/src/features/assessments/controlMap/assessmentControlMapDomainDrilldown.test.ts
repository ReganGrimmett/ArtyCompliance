import { describe, expect, it } from 'vitest'
import { testProjection } from './assessmentControlMapTestFixtures'
import { largeControlMapProjection } from './assessmentControlMapScaleFixtures'
import {
  assessmentControlMapAspect, assessmentControlMapViewport, buildAssessmentControlMapOrbitalLayout,
} from './assessmentControlMapOrbitalLayout'
import {
  createAssessmentControlMapPresentationState, focusAssessmentControlMapFamily, resetAssessmentControlMapView,
} from './assessmentControlMapState'

const overview = { level: 'families' as const, familyId: null, controlId: null }
describe('Domain-first Orbital hierarchy', () => {
  it('keeps all canonical counts while rendering only the Framework and Domains', () => {
    const p = largeControlMapProjection()
    const layout = buildAssessmentControlMapOrbitalLayout(p, overview)
    expect(p.metrics).toMatchObject({ familyCount: 14, controlCount: 110, objectiveCount: 320 })
    expect(layout.nodes).toHaveLength(15)
    expect(layout.links).toHaveLength(14)
    expect(layout.nodes.every(node => node.kind === 'framework' || node.kind === 'family')).toBe(true)
  })
  it('does not reserve space for collapsed Controls or Objectives', () => {
    const p = largeControlMapProjection()
    expect(buildAssessmentControlMapOrbitalLayout({ ...p, controls: [], objectives: [] }, overview))
      .toEqual(buildAssessmentControlMapOrbitalLayout(p, overview))
  })
  it('does not let remembered selection expand an overview', () => {
    const layout = buildAssessmentControlMapOrbitalLayout(testProjection(),
      { ...overview, familyId: 'family-ac', controlId: 'control-311' })
    expect(layout.nodes.filter(node => node.kind === 'control')).toHaveLength(0)
    expect(layout.nodes.filter(node => node.kind === 'family')).toHaveLength(2)
  })
  it('centers the chosen Domain and exposes every one of its Controls', () => {
    const layout = buildAssessmentControlMapOrbitalLayout(largeControlMapProjection(),
      { level: 'controls', familyId: 'large-family-0', controlId: null })
    const center = layout.nodes.find(node => node.kind === 'family')!
    expect(center.x).toBe(layout.width / 2)
    expect(center.y).toBe(layout.height / 2)
    expect(layout.nodes.filter(node => node.kind === 'control')).toHaveLength(22)
    expect(layout.nodes.every(node => node.familyId === 'large-family-0')).toBe(true)
  })
  it('centers a single-Control Domain instead of aligning the view to the satellite bounds', () => {
    const layout = buildAssessmentControlMapOrbitalLayout(testProjection(),
      { level: 'controls', familyId: 'family-au', controlId: null })
    const center = layout.nodes.find(node => node.kind === 'family')!
    expect(center.x).toBe(layout.width / 2)
    expect(center.y).toBe(layout.height / 2)
    expect(layout.nodes).toHaveLength(2)
  })
  it('returns to a safe Domain overview for a missing Domain identity', () => {
    const layout = buildAssessmentControlMapOrbitalLayout(testProjection(),
      { level: 'controls', familyId: 'unknown-family', controlId: null })
    expect(layout.nodes.filter(node => node.kind === 'control')).toHaveLength(0)
    expect(layout.nodes.filter(node => node.kind === 'framework')).toHaveLength(1)
  })
  it('keeps the Controls metric at the Domain picker until a Domain is selected', () => {
    const layout = buildAssessmentControlMapOrbitalLayout(testProjection(),
      { level: 'controls', familyId: null, controlId: null })
    expect(layout.nodes.filter(node => node.kind === 'control')).toHaveLength(0)
    expect(layout.nodes.filter(node => node.kind === 'family')).toHaveLength(2)
  })
  it('rejects mismatched focused Domain and Control scope in Objective mode', () => {
    const layout = buildAssessmentControlMapOrbitalLayout(testProjection(),
      { level: 'objectives', familyId: 'family-au', controlId: 'control-311' })
    expect(layout.nodes.some(node => node.kind === 'objective')).toBe(false)
    expect(layout.nodes.some(node => node.assessmentNodeId === 'control-311')).toBe(false)
    expect(layout.nodes.some(node => node.assessmentNodeId === 'control-331')).toBe(true)
  })
  it('fits the 14-Domain overview at a laptop-sized canvas without shrinking text below the floor', () => {
    const viewport = { width: 980, height: 560 }
    const layout = buildAssessmentControlMapOrbitalLayout(largeControlMapProjection(), overview,
      assessmentControlMapAspect(viewport))
    const view = assessmentControlMapViewport(layout, viewport, 100, false)
    expect(view.width).toBeLessThanOrEqual(viewport.width)
    expect(view.height).toBeLessThanOrEqual(viewport.height)
    expect(26 * view.scale).toBeGreaterThanOrEqual(14)
  })
  it('keeps search, filters and status mode while changing Domains and returning', () => {
    const initial = createAssessmentControlMapPresentationState(null)
    const state = { ...initial, search: 'remote', displayMode: 'both' as const,
      filters: { ...initial.filters, findings: 'has' as const } }
    const focused = focusAssessmentControlMapFamily(state, 'family-ac')
    expect(focused.level).toBe('controls')
    const result = resetAssessmentControlMapView(focused)
    expect(result).toMatchObject({ level: 'families', search: 'remote', displayMode: 'both' })
    expect(result.filters).toEqual(state.filters)
  })
  it('preserves collision-free spacing between the focused Domain and its Controls', () => {
    const layout = buildAssessmentControlMapOrbitalLayout(largeControlMapProjection(),
      { level: 'controls', familyId: 'large-family-0', controlId: null })
    for (let i = 0; i < layout.nodes.length; i++) {
      for (let j = i + 1; j < layout.nodes.length; j++) {
        const a = layout.nodes[i]!
        const b = layout.nodes[j]!
        expect(Math.hypot(a.x - b.x, a.y - b.y)).toBeGreaterThanOrEqual(a.radius + b.radius)
      }
    }
  })
  it('returns to the Framework when Family focus is cleared without changing canonical data', () => {
    const p = testProjection()
    const before = JSON.stringify(p)
    const state = focusAssessmentControlMapFamily(createAssessmentControlMapPresentationState(null), 'family-ac')
    const reset = focusAssessmentControlMapFamily(state, null)
    expect(reset).toMatchObject({ level: 'families', focusedFamilyAssessmentNodeId: null,
      focusedControlAssessmentNodeId: null, hoveredControlAssessmentNodeId: null })
    buildAssessmentControlMapOrbitalLayout(p, overview)
    expect(JSON.stringify(p)).toBe(before)
  })
})
