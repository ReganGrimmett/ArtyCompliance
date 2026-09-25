import {
  complianceChangeReviewEventLabel,
} from './complianceOperationsChangeReviewPresentationModel'

/*
 * STEP240OBR34C_IMMUTABLE_HISTORY_PRESENTATION
 *
 * Change Review history is presentation-only. The authoritative
 * event identity, actor Organization, access path, designation,
 * access grant, reason, details and occurrence time remain in the
 * canonical server projection.
 */

export type ComplianceChangeReviewHistoryEventShape =
  Readonly<{
    eventType: string
    accessPath: string | null
    designation: string | null
    detailsJson: string | null
    occurredAtUtc: string
  }>

function humanize(
  value: string,
) {
  return value
    .trim()
    .replace(
      /([a-z0-9])([A-Z])/g,
      '$1 $2',
    )
    .replace(
      /[._-]+/g,
      ' ',
    )
    .replace(
      /\s+/g,
      ' ',
    )
    .split(
      ' ',
    )
    .filter(
      Boolean,
    )
    .map(
      token =>
        token.charAt(
          0,
        ).toUpperCase() +
        token.slice(
          1,
        ),
    )
    .join(
      ' ',
    )
}

function eventDetailObject(
  detailsJson:
    string
    | null,
):
  Readonly<
    Record<
      string,
      unknown
    >
  >
  | null {
  if (!detailsJson) {
    return null
  }

  try {
    const parsed:
      unknown =
      JSON.parse(
        detailsJson,
      )

    if (
      parsed ===
        null ||
      typeof parsed !==
        'object' ||
      Array.isArray(
        parsed,
      )
    ) {
      return null
    }

    return parsed as
      Readonly<
        Record<
          string,
          unknown
        >
      >
  }
  catch {
    return null
  }
}

function eventDetailString(
  detailsJson:
    string
    | null,
  key:
    string,
) {
  const details =
    eventDetailObject(
      detailsJson,
    )

  const value =
    details?.[
      key
    ]

  return typeof value ===
    'string'
    ? value
    : null
}

export function
  complianceChangeReviewStatusLabel(
    value: string,
  ) {
  switch (
    value
  ) {
    case 'Pending':
      return 'Pending'
    case 'Approved':
      return 'Approved'
    case 'Declined':
      return 'Declined'
    case 'Resolved':
      return 'Resolved'
    default:
      return humanize(
        value,
      )
  }
}

export function
  complianceChangeReviewLinkedWorkKindLabel(
    value:
      string
      | null,
  ) {
  switch (
    value
  ) {
    case 'Task':
      return 'Task'
    case 'Finding':
      return 'Finding'
    case 'POAM':
      return 'POA&M'
    case null:
      return 'Remediation'
    default:
      return humanize(
        value,
      )
  }
}

export function
  complianceChangeReviewDecisionEvent<
    TEvent extends
      ComplianceChangeReviewHistoryEventShape,
  >(
    events:
      readonly TEvent[],
  ):
    TEvent
    | null {
  return (
    [...events]
      .filter(
        event =>
          event.eventType ===
            'Approved' ||
          event.eventType ===
            'Declined',
      )
      .sort(
        (
          left,
          right,
        ) =>
          Date.parse(
            right.occurredAtUtc,
          ) -
          Date.parse(
            left.occurredAtUtc,
          ),
      )[0] ??
    null
  )
}

export function
  complianceChangeReviewDecisionLabel(
    eventType:
      string
      | null,
  ) {
  switch (
    eventType
  ) {
    case 'Approved':
      return 'Approved'
    case 'Declined':
      return 'Declined'
    case null:
      return 'No decision recorded'
    default:
      return complianceChangeReviewEventLabel(
        eventType,
      )
  }
}

export function
  complianceChangeReviewActorOrganizationLabel(
    accessPath:
      string
      | null,
  ) {
  switch (
    accessPath
  ) {
    case 'DirectMember':
      return 'Target organization'

    case 'ProviderDelegated':
      return 'Provider organization'

    case 'System':
      return 'Arty system'

    case null:
      return 'Not recorded'

    default:
      return 'Historical actor organization'
  }
}

export function
  complianceChangeReviewEventTransitionLabel(
    detailsJson:
      string
      | null,
  ) {
  const previous =
    eventDetailString(
      detailsJson,
      'previousStatus',
    )

  const next =
    eventDetailString(
      detailsJson,
      'newStatus',
    )

  if (
    !previous ||
    !next
  ) {
    return null
  }

  return `${
    complianceChangeReviewStatusLabel(
      previous,
    )
  } → ${
    complianceChangeReviewStatusLabel(
      next,
    )
  }`
}

export function
  complianceChangeReviewEventSummary(
    eventType:
      string,
    detailsJson:
      string
      | null,
  ) {
  switch (
    eventType
  ) {
    case 'Generated':
      return 'Change Review created from the recorded normalized change.'

    case 'Viewed':
      return 'Review opened by an authorized user.'

    case 'Approved':
      return 'The detected change was approved.'

    case 'Declined': {
      const kind =
        eventDetailString(
          detailsJson,
          'linkedWorkKind',
        )

      return kind
        ? `The detected change was declined with linked ${complianceChangeReviewLinkedWorkKindLabel(
            kind,
          )} remediation.`
        : 'The detected change was declined with linked remediation.'
    }

    case 'Resolved':
      return 'The review reached its resolved lifecycle state.'

    case 'LinkedWorkAssociated': {
      const kind =
        eventDetailString(
          detailsJson,
          'linkedWorkKind',
        )

      return kind
        ? `${complianceChangeReviewLinkedWorkKindLabel(
            kind,
          )} remediation was associated with this Change Review.`
        : 'Remediation was associated with this Change Review.'
    }

    case 'SupportCaseAssociated':
      return 'The external support-case association was updated.'

    default:
      return 'A governed Change Review history event was recorded.'
  }
}