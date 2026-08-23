import { apiClient } from './client'

export type AssessmentWorkflowState = {
  id: string
  workflowState: string
  workflowSequenceNumber: number
  workflowStateChangedAtUtc: string | null
  archivedFromWorkflowState: string | null
  isFinalized: boolean
  finalizedAtUtc: string | null
  finalizedByUserId: string | null
  reopenedAtUtc: string | null
  reopenedByUserId: string | null
  versionNumber: number
  concurrencyToken: string
  availableTransitions: string[]
}

export type AssessmentWorkflowTransition = {
  id: string
  assessmentId: string
  sequenceNumber: number
  fromState: string
  toState: string
  transitionType: string
  reason: string | null
  comment: string | null
  userId: string | null
  occurredAtUtc: string
}

function workflowBase(
  organizationId: string,
  assessmentId: string,
) {
  return `/api/organizations/${organizationId}/assessments/${assessmentId}/workflow`
}

export async function getAssessmentWorkflow(
  organizationId: string,
  assessmentId: string,
) {
  const response =
    await apiClient.get<AssessmentWorkflowState>(
      workflowBase(
        organizationId,
        assessmentId,
      ),
    )

  return response.data
}

export async function getAssessmentWorkflowHistory(
  organizationId: string,
  assessmentId: string,
) {
  const response =
    await apiClient.get<AssessmentWorkflowTransition[]>(
      `${workflowBase(
        organizationId,
        assessmentId,
      )}/history`,
    )

  return response.data
}

export async function transitionAssessmentWorkflow(
  organizationId: string,
  assessmentId: string,
  request: {
    expectedConcurrencyToken: string
    targetState: string
    reason?: string | null
    comment?: string | null
  },
) {
  const response =
    await apiClient.post(
      `${workflowBase(
        organizationId,
        assessmentId,
      )}/transition`,
      request,
    )

  return response.data
}

export async function approveAssessmentWorkflow(
  organizationId: string,
  assessmentId: string,
  request: {
    expectedConcurrencyToken: string
    reason?: string | null
    comment?: string | null
  },
) {
  const response =
    await apiClient.post(
      `${workflowBase(
        organizationId,
        assessmentId,
      )}/approve`,
      request,
    )

  return response.data
}

export async function reopenAssessmentWorkflow(
  organizationId: string,
  assessmentId: string,
  request: {
    expectedConcurrencyToken: string
    reason: string
    comment?: string | null
  },
) {
  const response =
    await apiClient.post(
      `${workflowBase(
        organizationId,
        assessmentId,
      )}/reopen`,
      request,
    )

  return response.data
}
