import type {
  AssessmentControlMapCurrentLocation,
  AssessmentControlMapStatus,
} from './assessmentControlMapModel'

export type AssessmentControlMapVisualization =
  | 'orbital'
  | 'half-bubble'
  | 'swimlane'

export type AssessmentControlMapLevel =
  | 'families'
  | 'controls'
  | 'objectives'

export type AssessmentControlMapDisplayMode =
  | 'trending'
  | 'evidence'
  | 'both'

export type AssessmentControlMapPresenceFilter =
  | 'any'
  | 'has'
  | 'none'

export type AssessmentControlMapFilters = {
  familyAssessmentNodeIds: string[]
  statuses:
    AssessmentControlMapStatus[]
  evidenceRequestStatuses: string[]
  assignedAssessorUserIds: string[]
  assessmentMethods: string[]
  findings:
    AssessmentControlMapPresenceFilter
  openTasks:
    AssessmentControlMapPresenceFilter
  evidence:
    AssessmentControlMapPresenceFilter
  needsEvidence: boolean | null
  updatedWithinDays: number | null
}

export type AssessmentControlMapPresentationState = {
  visualization:
    AssessmentControlMapVisualization
  level:
    AssessmentControlMapLevel
  displayMode:
    AssessmentControlMapDisplayMode
  focusedFamilyAssessmentNodeId:
    | string
    | null
  focusedControlAssessmentNodeId:
    | string
    | null
  hoveredControlAssessmentNodeId:
    | string
    | null
  search: string
  filters:
    AssessmentControlMapFilters
  zoomPercent: number
}

export const emptyAssessmentControlMapFilters:
  AssessmentControlMapFilters = {
    familyAssessmentNodeIds: [],
    statuses: [],
    evidenceRequestStatuses: [],
    assignedAssessorUserIds: [],
    assessmentMethods: [],
    findings: 'any',
    openTasks: 'any',
    evidence: 'any',
    needsEvidence: null,
    updatedWithinDays: null,
  }

export function createAssessmentControlMapPresentationState(
  currentLocation:
    AssessmentControlMapCurrentLocation |
    null,
): AssessmentControlMapPresentationState {
  return {
    visualization:
      'orbital',

    level:
      'families',

    displayMode:
      'trending',

    focusedFamilyAssessmentNodeId:
      null,

    focusedControlAssessmentNodeId:
      currentLocation
        ?.controlAssessmentNodeId ??
      null,

    hoveredControlAssessmentNodeId:
      currentLocation
        ?.controlAssessmentNodeId ??
      null,

    search:
      '',

    filters: {
      ...emptyAssessmentControlMapFilters,
      familyAssessmentNodeIds: [],
      statuses: [],
      evidenceRequestStatuses: [],
      assignedAssessorUserIds: [],
      assessmentMethods: [],
    },

    zoomPercent:
      100,
  }
}

export function switchAssessmentControlMapVisualization(
  state:
    AssessmentControlMapPresentationState,
  visualization:
    AssessmentControlMapVisualization,
): AssessmentControlMapPresentationState {
  return {
    ...state,
    visualization,
  }
}

export function switchAssessmentControlMapLevel(
  state:
    AssessmentControlMapPresentationState,
  level:
    AssessmentControlMapLevel,
): AssessmentControlMapPresentationState {
  return {
    ...state,
    level,
  }
}

export function focusAssessmentControlMapFamily(
  state:
    AssessmentControlMapPresentationState,
  familyAssessmentNodeId:
    | string
    | null,
): AssessmentControlMapPresentationState {
  return {
    ...state,
    level: familyAssessmentNodeId ? 'controls' : 'families',
    focusedFamilyAssessmentNodeId:
      familyAssessmentNodeId,
    focusedControlAssessmentNodeId:
      null,
    hoveredControlAssessmentNodeId:
      null,
  }
}

export function focusAssessmentControlMapControl(
  state:
    AssessmentControlMapPresentationState,
  controlAssessmentNodeId:
    | string
    | null,
): AssessmentControlMapPresentationState {
  return {
    ...state,
    focusedControlAssessmentNodeId:
      controlAssessmentNodeId,
    hoveredControlAssessmentNodeId:
      controlAssessmentNodeId,
  }
}

export function resetAssessmentControlMapView(
  state:
    AssessmentControlMapPresentationState,
): AssessmentControlMapPresentationState {
  return {
    ...state,

    /*
     * Reset View restores the structural map without destroying the
     * user's active search, filters, or Trending/Evidence mode.
     */
    level:
      'families',

    focusedFamilyAssessmentNodeId:
      null,

    focusedControlAssessmentNodeId:
      null,

    hoveredControlAssessmentNodeId:
      null,

    zoomPercent:
      100,
  }
}

export function normalizeAssessmentControlMapZoom(
  value: number,
) {
  if (
    !Number.isFinite(
      value,
    )
  ) {
    return 100
  }

  return Math.min(
    160,
    Math.max(
      60,
      Math.round(
        value,
      ),
    ),
  )
}
