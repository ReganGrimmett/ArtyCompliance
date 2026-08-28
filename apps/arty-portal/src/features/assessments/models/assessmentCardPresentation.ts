import type {
  AssessmentLandingCardSize,
} from './assessmentLandingPreferences'

export type AssessmentCardPresentation = {
  fullWidth: boolean
  minWidth: number
  gap: number
  showExtendedDetails: boolean
}

export function getAssessmentCardPresentation(
  cardSize: AssessmentLandingCardSize,
): AssessmentCardPresentation {
  switch (cardSize) {
    case 'small':
      return {
        fullWidth: false,
        minWidth: 300,
        gap: 1.5,
        showExtendedDetails: false,
      }

    case 'large':
      return {
        fullWidth: true,
        minWidth: 0,
        gap: 1.5,
        showExtendedDetails: true,
      }

    case 'medium':
    default:
      return {
        fullWidth: false,
        minWidth: 360,
        gap: 1.75,
        showExtendedDetails: true,
      }
  }
}