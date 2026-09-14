import type { AssessmentControlMapControl, AssessmentControlMapProjection } from './assessmentControlMapModel'
import {
  focusAssessmentControlMapFamily, resetAssessmentControlMapView,
  switchAssessmentControlMapVisualization, type AssessmentControlMapVisualization,
  type AssessmentControlMapLevel, type AssessmentControlMapPresentationState, type AssessmentControlMapFilters,
} from './assessmentControlMapState'

/** Interaction rules shared by the shell; visualization changes never mutate these selections. */
export function resetAssessmentControlMapForView(state: AssessmentControlMapPresentationState): AssessmentControlMapPresentationState {
  const reset = resetAssessmentControlMapView(state)
  if (state.visualization === 'swimlane') return { ...reset, level: 'controls' }
  return state.visualization === 'half-bubble' ? { ...reset, level: 'controls' as const } : reset
}

export function focusAssessmentControlMapDomainForView(state: AssessmentControlMapPresentationState, id: string | null): AssessmentControlMapPresentationState {
  const focused = focusAssessmentControlMapFamily(state, id)
  if (state.visualization === 'swimlane') return { ...focused, level: 'controls', zoomPercent: state.zoomPercent }
  return { ...focused, zoomPercent: 100,
    filters: state.visualization === 'half-bubble' && state.filters.familyAssessmentNodeIds.length > 0 &&
      (!id || !state.filters.familyAssessmentNodeIds.includes(id))
      ? { ...state.filters, familyAssessmentNodeIds: [] } : state.filters,
    level: state.visualization === 'half-bubble' ? 'controls' as const : focused.level }
}

export function selectAssessmentControlMapControlForView(
  state: AssessmentControlMapPresentationState, control: AssessmentControlMapControl,
): AssessmentControlMapPresentationState {
  return { ...state, level: state.level === 'objectives' ? 'objectives' as const : 'controls' as const,
    focusedFamilyAssessmentNodeId: state.visualization === 'half-bubble' && state.level !== 'objectives'
      ? state.focusedFamilyAssessmentNodeId : control.familyAssessmentNodeId,
    focusedControlAssessmentNodeId: control.assessmentFrameworkNodeId,
    hoveredControlAssessmentNodeId: control.assessmentFrameworkNodeId }
}

export function setAssessmentControlMapLevelForView(
  state: AssessmentControlMapPresentationState,
  level: AssessmentControlMapLevel,
  projection: AssessmentControlMapProjection | null,
): AssessmentControlMapPresentationState {
  if (state.visualization === 'swimlane') {
    if (level === 'families') return resetAssessmentControlMapView(state)
    return { ...state, level, ...(level === 'controls' ? {
      focusedFamilyAssessmentNodeId: null, hoveredControlAssessmentNodeId: null,
    } : {}) }
  }
  if (level === 'families') return resetAssessmentControlMapView(state)
  if (level === 'controls') return { ...state, level, zoomPercent: 100,
    ...(state.visualization === 'half-bubble' ? { focusedFamilyAssessmentNodeId: null,
      focusedControlAssessmentNodeId: null, hoveredControlAssessmentNodeId: null,
      filters: { ...state.filters, familyAssessmentNodeIds: [] } } : {}) }
  const controlId = state.focusedControlAssessmentNodeId ?? state.hoveredControlAssessmentNodeId ??
    projection?.currentLocation?.controlAssessmentNodeId ?? null
  const control = projection?.controls.find(item => item.assessmentFrameworkNodeId === controlId)
  return { ...state, level, zoomPercent: 100,
    focusedFamilyAssessmentNodeId: control?.familyAssessmentNodeId ?? state.focusedFamilyAssessmentNodeId,
    focusedControlAssessmentNodeId: control?.assessmentFrameworkNodeId ?? null }
}

/** A new Half Bubble session starts at all Controls, not the incoming Orbital hierarchy level. */
export function enterAssessmentControlMapVisualization(
  state: AssessmentControlMapPresentationState,
  visualization: AssessmentControlMapVisualization,
  firstHalfBubbleVisit: boolean,
): AssessmentControlMapPresentationState {
  const next = switchAssessmentControlMapVisualization(state, visualization)
  return visualization === 'half-bubble' && firstHalfBubbleVisit
    ? { ...next, level: 'controls', focusedFamilyAssessmentNodeId: null,
      hoveredControlAssessmentNodeId: null, zoomPercent: 100 }
    : next
}

/** Domain filtering is also a geometric focus, while other filters retain stable positions. */
export function filterAssessmentControlMapForView(
  state: AssessmentControlMapPresentationState,
  filters: AssessmentControlMapFilters,
  projection: AssessmentControlMapProjection,
): AssessmentControlMapPresentationState {
  const oldIds = [...new Set(state.filters.familyAssessmentNodeIds)].sort()
  const ids = [...new Set(filters.familyAssessmentNodeIds)].sort()
  if (state.visualization !== 'half-bubble' || JSON.stringify(oldIds) === JSON.stringify(ids)) return { ...state, filters }
  const selected = projection.controls.find(item => item.assessmentFrameworkNodeId === state.focusedControlAssessmentNodeId &&
    (ids.length === 0 || ids.includes(item.familyAssessmentNodeId)))
  return { ...state, filters, level: state.level === 'families' ? 'families' : 'controls', zoomPercent: 100,
    focusedFamilyAssessmentNodeId: ids.length === 1 ? ids[0]! : null,
    focusedControlAssessmentNodeId: selected?.assessmentFrameworkNodeId ?? null,
    hoveredControlAssessmentNodeId: selected?.assessmentFrameworkNodeId ?? null }
}
