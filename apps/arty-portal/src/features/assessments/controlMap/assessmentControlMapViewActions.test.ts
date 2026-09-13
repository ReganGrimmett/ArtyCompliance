import { describe, expect, it } from 'vitest'
import {
  createAssessmentControlMapPresentationState, switchAssessmentControlMapVisualization,
} from './assessmentControlMapState'
import {
  enterAssessmentControlMapVisualization, focusAssessmentControlMapDomainForView, resetAssessmentControlMapForView,
  selectAssessmentControlMapControlForView, setAssessmentControlMapLevelForView,
} from './assessmentControlMapViewActions'
import { testProjection } from './assessmentControlMapTestFixtures'

describe('Shared Control Map visualization actions', () => {
  const p = testProjection()
  function state() {
    const value = createAssessmentControlMapPresentationState(null)
    return { ...value, visualization: 'half-bubble' as const, level: 'controls' as const,
      search: 'audit', displayMode: 'both' as const,
      filters: { ...value.filters, assessmentMethods: ['Examine'] } }
  }
  it('keeps Orbital as the Domain-first default', () => {
    const value = createAssessmentControlMapPresentationState(null)
    expect(value.visualization).toBe('orbital')
    expect(resetAssessmentControlMapForView(value).level).toBe('families')
  })
  it('resets Half Bubble to all Controls without clearing analytical state', () => {
    const value = { ...state(), focusedFamilyAssessmentNodeId: 'family-ac', zoomPercent: 140 }
    const reset = resetAssessmentControlMapForView(value)
    expect(reset.level).toBe('controls')
    expect(reset.focusedFamilyAssessmentNodeId).toBeNull()
    expect(reset.zoomPercent).toBe(100)
    expect(reset.search).toBe(value.search)
    expect(reset.filters).toBe(value.filters)
    expect(reset.displayMode).toBe(value.displayMode)
  })
  it('keeps all Controls selected as the level when clearing Half Bubble Domain focus', () => {
    const focused = focusAssessmentControlMapDomainForView(state(), 'family-ac')
    expect(focused.level).toBe('controls')
    expect(focusAssessmentControlMapDomainForView(focused, null).level).toBe('controls')
    expect(focused.search).toBe(state().search)
  })
  it('pins a Control without recentering or focusing its Domain in the complete semicircle', () => {
    const selected = selectAssessmentControlMapControlForView(state(), p.controls[0]!)
    expect(selected.focusedFamilyAssessmentNodeId).toBeNull()
    expect(selected.focusedControlAssessmentNodeId).toBe(p.controls[0]!.assessmentFrameworkNodeId)
    expect(selected.search).toBe(state().search)
  })
  it('allows Controls to restore the complete semicircle and Families to show only Domains', () => {
    const focused = focusAssessmentControlMapDomainForView(state(), 'family-ac')
    expect(setAssessmentControlMapLevelForView(focused, 'controls', p).focusedFamilyAssessmentNodeId).toBeNull()
    expect(setAssessmentControlMapLevelForView(focused, 'families', p).level).toBe('families')
    const orbital = { ...focused, visualization: 'orbital' as const }
    expect(setAssessmentControlMapLevelForView(orbital, 'controls', p).focusedFamilyAssessmentNodeId).toBe('family-ac')
  })
  it('preserves focus, pinned preview, level, search, filters, mode and zoom on a round trip', () => {
    const value = { ...state(), focusedFamilyAssessmentNodeId: 'family-ac',
      focusedControlAssessmentNodeId: 'control-311', hoveredControlAssessmentNodeId: 'control-311', zoomPercent: 120 }
    const orbital = switchAssessmentControlMapVisualization(value, 'orbital')
    expect(switchAssessmentControlMapVisualization(orbital, 'half-bubble')).toEqual(value)
  })
})

describe('Half Bubble first entry', () => {
  it('opens all Controls instead of inheriting the Orbital Families level', () => {
    const state = createAssessmentControlMapPresentationState(null)
    const next = enterAssessmentControlMapVisualization(state, 'half-bubble', true)
    expect(next.visualization).toBe('half-bubble')
    expect(next.level).toBe('controls')
    expect(next.focusedFamilyAssessmentNodeId).toBeNull()
  })
  it('retains analytical filters and pinned Control while clearing initial Domain focus', () => {
    const base = createAssessmentControlMapPresentationState(null)
    const state = { ...base, level: 'objectives' as const, focusedFamilyAssessmentNodeId: 'family-ac',
      focusedControlAssessmentNodeId: 'control-311', hoveredControlAssessmentNodeId: 'control-331',
      search: 'authorized', displayMode: 'both' as const, zoomPercent: 160 }
    const next = enterAssessmentControlMapVisualization(state, 'half-bubble', true)
    expect(next.focusedControlAssessmentNodeId).toBe('control-311')
    expect(next.filters).toBe(state.filters)
    expect(next.search).toBe('authorized')
    expect(next.displayMode).toBe('both')
    expect(next.hoveredControlAssessmentNodeId).toBeNull()
    expect(next.zoomPercent).toBe(100)
    expect(state.level).toBe('objectives')
  })
  it('retains deliberate within-session drilldown on subsequent style changes', () => {
    const state = { ...createAssessmentControlMapPresentationState(null), level: 'controls' as const,
      focusedFamilyAssessmentNodeId: 'family-ac', focusedControlAssessmentNodeId: 'control-311', zoomPercent: 120 }
    const next = enterAssessmentControlMapVisualization(state, 'half-bubble', false)
    expect(next.focusedFamilyAssessmentNodeId).toBe('family-ac')
    expect(next.focusedControlAssessmentNodeId).toBe('control-311')
    expect(next.zoomPercent).toBe(120)
  })
  it('does not force Orbital into an all-Control view', () => {
    const state = createAssessmentControlMapPresentationState(null)
    expect(enterAssessmentControlMapVisualization(state, 'orbital', true).level).toBe('families')
  })
})
