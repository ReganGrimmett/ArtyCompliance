export type AssessmentLandingViewMode =
  | 'list'
  | 'card'

export type AssessmentLandingCardSize =
  | 'small'
  | 'medium'
  | 'large'

export type AssessmentLandingPreferences = {
  viewMode: AssessmentLandingViewMode
  cardSize: AssessmentLandingCardSize
}

export type AssessmentLandingStorage = {
  getItem: (
    key: string,
  ) => string | null

  setItem: (
    key: string,
    value: string,
  ) => void
}

export const defaultAssessmentLandingPreferences:
  AssessmentLandingPreferences = {
    viewMode: 'list',
    cardSize: 'medium',
  }

function storageKey(
  organizationId: string,
) {
  return `arty:assessment-landing:${organizationId}:presentation`
}

function browserStorage():
  AssessmentLandingStorage | null {
  if (
    typeof window === 'undefined' ||
    !window.localStorage
  ) {
    return null
  }

  return window.localStorage
}

export function readAssessmentLandingPreferences(
  organizationId: string,
  storage:
    AssessmentLandingStorage | null =
      browserStorage(),
): AssessmentLandingPreferences {
  if (
    !organizationId ||
    !storage
  ) {
    return {
      ...defaultAssessmentLandingPreferences,
    }
  }

  try {
    const raw =
      storage.getItem(
        storageKey(
          organizationId,
        ),
      )

    if (!raw) {
      return {
        ...defaultAssessmentLandingPreferences,
      }
    }

    const parsed =
      JSON.parse(raw) as {
        viewMode?: unknown
        cardSize?: unknown
      }

    const viewMode:
      AssessmentLandingViewMode =
        parsed.viewMode === 'card'
          ? 'card'
          : 'list'

    const cardSize:
      AssessmentLandingCardSize =
        parsed.cardSize === 'small' ||
        parsed.cardSize === 'large'
          ? parsed.cardSize
          : 'medium'

    return {
      viewMode,
      cardSize,
    }
  } catch {
    return {
      ...defaultAssessmentLandingPreferences,
    }
  }
}

export function writeAssessmentLandingPreferences(
  organizationId: string,
  preferences: AssessmentLandingPreferences,
  storage:
    AssessmentLandingStorage | null =
      browserStorage(),
) {
  if (
    !organizationId ||
    !storage
  ) {
    return
  }

  try {
    storage.setItem(
      storageKey(
        organizationId,
      ),
      JSON.stringify(
        preferences,
      ),
    )
  } catch {
    // Presentation persistence must never
    // block access to the Assessment workspace.
  }
}