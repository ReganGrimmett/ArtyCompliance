export const assessmentProjectionChangedEventName =
  'arty:assessment-projection-changed'

export type AssessmentProjectionChangedDetail = {
  organizationId: string
  assessmentId: string
}

export function publishAssessmentProjectionChanged(
  detail:
    AssessmentProjectionChangedDetail,
) {
  window.dispatchEvent(
    new CustomEvent<
      AssessmentProjectionChangedDetail
    >(
      assessmentProjectionChangedEventName,
      {
        detail,
      },
    ),
  )
}

export function subscribeAssessmentProjectionChanged(
  listener:
    (
      detail:
        AssessmentProjectionChangedDetail,
    ) => void,
) {
  const handler =
    (
      event:
        Event,
    ) => {
      const customEvent =
        event as CustomEvent<
          AssessmentProjectionChangedDetail
        >

      if (
        !customEvent.detail
          ?.organizationId ||
        !customEvent.detail
          ?.assessmentId
      ) {
        return
      }

      listener(
        customEvent.detail,
      )
    }

  window.addEventListener(
    assessmentProjectionChangedEventName,
    handler,
  )

  return () => {
    window.removeEventListener(
      assessmentProjectionChangedEventName,
      handler,
    )
  }
}