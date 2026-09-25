import type {
  ComplianceOperationsChangeReviewFindingCreationInput,
  ComplianceOperationsChangeReviewPoamCreationInput,
  ComplianceOperationsChangeReviewTaskCreationInput,
  ComplianceOperationsRemediationCandidateKind,
} from '../../../../services/api/complianceOperationsChangeReviews'

type ExistingRemediationSelection =
  Readonly<{
    mode: 'existing'
    kind:
      ComplianceOperationsRemediationCandidateKind
    id: string
  }>

type CreateTaskRemediationSelection =
  Readonly<{
    mode: 'create'
    kind: 'Task'
    task:
      ComplianceOperationsChangeReviewTaskCreationInput
    finding: null
    poam: null
  }>

type CreateFindingRemediationSelection =
  Readonly<{
    mode: 'create'
    kind: 'Finding'
    task: null
    finding:
      ComplianceOperationsChangeReviewFindingCreationInput
    poam: null
  }>

type CreatePoamRemediationSelection =
  Readonly<{
    mode: 'create'
    kind: 'POAM'
    task: null
    finding: null
    poam:
      ComplianceOperationsChangeReviewPoamCreationInput
  }>

export type ComplianceOperationsRemediationSelection =
  | ExistingRemediationSelection
  | CreateTaskRemediationSelection
  | CreateFindingRemediationSelection
  | CreatePoamRemediationSelection

export function
  isComplianceOperationsRemediationSelectionComplete(
    value:
      ComplianceOperationsRemediationSelection
      | null,
  ) {
  if (!value) {
    return false
  }

  if (
    value.mode ===
      'existing'
  ) {
    return Boolean(
      value.id,
    )
  }

  switch (value.kind) {
    case 'Task': {
      if (
        !value.task
          .title
          .trim()
      ) {
        return false
      }

      if (
        value.task.startAtUtc &&
        value.task.dueAtUtc &&
        Date.parse(
          value.task.dueAtUtc,
        ) <
          Date.parse(
            value.task.startAtUtc,
          )
      ) {
        return false
      }

      return true
    }

    case 'Finding':
      return Boolean(
        value.finding
          .assessmentId &&
        value.finding
          .title
          .trim() &&
        value.finding
          .statement
          .trim(),
      )

    case 'POAM':
      return Boolean(
        value.poam
          .assessmentId &&
        value.poam
          .title
          .trim() &&
        value.poam
          .deficiency
          .trim() &&
        value.poam
          .remediationPlan
          .trim(),
      )
  }
}