import type {
  AssessmentObjectiveFinalDetermination,
  AssessmentObjectiveStatus,
  AssessmentObjectiveTrendingDetermination,
} from '../../../../services/api/assessmentObjective'

export type AssessmentObjectiveWorkspaceTab =
  | 'content'
  | 'c3pao'
  | 'artifacts'
  | 'documentation'
  | 'discussion'
  | 'notes'
  | 'findings'
  | 'tasks'
  | 'history'

export const assessmentObjectiveWorkspaceTabs:
  ReadonlyArray<{
    value: AssessmentObjectiveWorkspaceTab
    label: string
  }> = [
    {
      value: 'content',
      label: 'Objective Content',
    },
    {
      value: 'c3pao',
      label: 'C3PAO Status',
    },
    {
      value: 'artifacts',
      label: 'Artifacts',
    },
    {
      value: 'documentation',
      label: 'Documentation',
    },
    {
      value: 'discussion',
      label: 'Discussion',
    },
    {
      value: 'notes',
      label: 'Notes',
    },
    {
      value: 'findings',
      label: 'Findings / POA&M',
    },
    {
      value: 'tasks',
      label: 'Tasks',
    },
    {
      value: 'history',
      label: 'History',
    },
  ]

export const objectiveStatusOptions:
  ReadonlyArray<{
    value: AssessmentObjectiveStatus
    label: string
  }> = [
    {
      value: 'NotSet',
      label: 'Not Set',
    },
    {
      value: 'Complete',
      label: 'Complete',
    },
    {
      value: 'NeedsDocumentation',
      label: 'Needs Documentation',
    },
    {
      value: 'NeedsTechnicalUpdate',
      label: 'Needs Technical Update',
    },
    {
      value: 'NeedsArtifact',
      label: 'Needs Artifact',
    },
    {
      value: 'NeedMoreInformation',
      label: 'Need More Information',
    },
  ]
export const objectiveTrendingOptions:
  ReadonlyArray<{
    value: AssessmentObjectiveTrendingDetermination
    label: string
  }> = [
    {
      value: 'NotSet',
      label: 'Not Set',
    },
    {
      value: 'Met',
      label: 'Met',
    },
    {
      value: 'NotMet',
      label: 'Not Met',
    },
    {
      value: 'NotApplicable',
      label: 'Not Applicable',
    },
  ]
export const objectiveFinalOptions:
  ReadonlyArray<{
    value:
      AssessmentObjectiveFinalDetermination
    label: string
  }> = [
    {
      value: 'NotSet',
      label: 'Not Set',
    },
    {
      value: 'Met',
      label: 'Met',
    },
    {
      value: 'NotMet',
      label: 'Not Met',
    },
    {
      value: 'NotApplicable',
      label: 'Not Applicable',
    },
  ]

const statusOrder =
  objectiveStatusOptions.map(
    option =>
      option.value,
  )

export function normalizeObjectiveStatusSelection(
  values:
    readonly AssessmentObjectiveStatus[],
  changedValue?:
    AssessmentObjectiveStatus,
): AssessmentObjectiveStatus[] {
  const distinct =
    Array.from(
      new Set(
        values,
      ),
    ).filter(
      value =>
        statusOrder.includes(
          value,
        ),
    )

  if (
    distinct.length ===
    0
  ) {
    return [
      'NotSet',
    ]
  }

  if (
    changedValue ===
      'NotSet' &&
    distinct.includes(
      'NotSet',
    )
  ) {
    return [
      'NotSet',
    ]
  }

  if (
    changedValue ===
      'Complete' &&
    distinct.includes(
      'Complete',
    )
  ) {
    return [
      'Complete',
    ]
  }

  const outstanding =
    distinct.filter(
      value =>
        value !==
          'NotSet' &&
        value !==
          'Complete',
    )

  if (
    outstanding.length >
    0
  ) {
    const outstandingSet =
      new Set<AssessmentObjectiveStatus>(
        outstanding,
      )

    return statusOrder.filter(
      value =>
        outstandingSet.has(
          value,
        ),
    )
  }

  if (
    distinct.includes(
      'Complete',
    )
  ) {
    return [
      'Complete',
    ]
  }

  return [
    'NotSet',
  ]
}


export function toggleObjectiveStatus(
  current:
    readonly AssessmentObjectiveStatus[],
  value:
    AssessmentObjectiveStatus,
  selected:
    boolean,
) {
  const next =
    selected
      ? [
          ...current,
          value,
        ]
      : current.filter(
          item =>
            item !==
            value,
        )

  return normalizeObjectiveStatusSelection(
    next,
    selected
      ? value
      : undefined,
  )
}

export function objectiveStatusLabel(
  value:
    AssessmentObjectiveStatus,
) {
  return (
    objectiveStatusOptions.find(
      option =>
        option.value ===
        value,
    )?.label ??
    value
  )
}

export function objectiveStatusSummary(
  values:
    readonly AssessmentObjectiveStatus[],
) {
  return normalizeObjectiveStatusSelection(
    values,
  )
    .map(
      objectiveStatusLabel,
    )
    .join(
      ' + ',
    )
}

export function objectiveTrendingLabel(
  value:
    AssessmentObjectiveTrendingDetermination
      | null,
) {
  if (!value) {
    return 'Not Set'
  }

  return (
    objectiveTrendingOptions.find(
      option =>
        option.value ===
        value,
    )?.label ??
    'Not Set'
  )
}

export function objectiveFinalLabel(
  value:
    AssessmentObjectiveFinalDetermination,
) {
  return (
    objectiveFinalOptions.find(
      option =>
        option.value ===
        value,
    )?.label ??
    'Not Set'
  )
}