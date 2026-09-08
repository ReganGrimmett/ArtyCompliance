import type {
  GovernedRichTextReferenceTarget,
} from './GovernedRichTextReferenceExtension'

export const governedRichTextReferenceOpenEventName =
  'arty:rich-text-reference-open'

export type GovernedRichTextReferenceOpenEventDetail = {
  organizationId: string

  target:
    GovernedRichTextReferenceTarget

  currentAssessmentId:
    string |
    null
}

export function buildGovernedRichTextReferenceTargetRoute(
  target:
    GovernedRichTextReferenceTarget,
  currentAssessmentId:
    string |
    null =
      null,
): string | null {
  const objectId =
    encodeURIComponent(
      target.targetObjectId,
    )

  switch (
    target.targetObjectType
  ) {
    case 'Artifact':
      return `/artifacts/${objectId}`

    case 'ArtifactVersion':
    case 'Evidence': {
      const base =
        `/artifacts/${objectId}?tab=versions`

      return target.targetVersionId
        ? (
            `${base}&versionId=${encodeURIComponent(
              target.targetVersionId,
            )}`
          )
        : base
    }

    case 'Assessment':
      return `/assessments/${objectId}`

    case 'Objective': {
      const assessmentId =
        target.assessmentId ??
        currentAssessmentId

      return assessmentId
        ? `/assessments/${encodeURIComponent(
            assessmentId,
          )}`
        : null
    }

    case 'Finding':
      return `/findings/${objectId}`

    case 'Poam':
      return '/poam'

    case 'FrameworkRequirement':
      return '/frameworks/workspace'

    case 'Document':
    case 'DocumentSection':
    case 'Task':
      return null

    default:
      return null
  }
}

export function openGovernedRichTextReferenceTarget(
  navigate:
    (
      route:
        string,
    ) => void,
  organizationId:
    string,
  target:
    GovernedRichTextReferenceTarget,
  currentAssessmentId:
    string |
    null =
      null,
) {
  const normalizedOrganizationId =
    organizationId.trim()

  if (!normalizedOrganizationId) {
    return
  }

  if (
    typeof window !==
      'undefined' &&
    typeof CustomEvent !==
      'undefined'
  ) {
    const event =
      new CustomEvent<
        GovernedRichTextReferenceOpenEventDetail
      >(
        governedRichTextReferenceOpenEventName,
        {
          cancelable:
            true,
          detail: {
            organizationId:
              normalizedOrganizationId,
            target,
            currentAssessmentId,
          },
        },
      )

    const shouldUseFallback =
      window.dispatchEvent(
        event,
      )

    if (!shouldUseFallback) {
      return
    }
  }

  const route =
    buildGovernedRichTextReferenceTargetRoute(
      target,
      currentAssessmentId,
    )

  if (route) {
    navigate(
      route,
    )
  }
}
