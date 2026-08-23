import { apiClient } from './client'

function sspBase(
  organizationId: string,
  assessmentId: string,
) {
  return `/api/organizations/${organizationId}/assessments/${assessmentId}/ssp`
}

export async function getAssessmentSsp(
  organizationId: string,
  assessmentId: string,
) {
  const response =
    await apiClient.get(
      sspBase(
        organizationId,
        assessmentId,
      ),
    )

  return response.data
}

export async function getAssessmentSspEditingState(
  organizationId: string,
  assessmentId: string,
) {
  const response =
    await apiClient.get(
      `${sspBase(
        organizationId,
        assessmentId,
      )}/editing`,
    )

  return response.data
}

export async function initializeAssessmentSsp(
  organizationId: string,
  assessmentId: string,
  request: unknown,
) {
  const response =
    await apiClient.post(
      `${sspBase(
        organizationId,
        assessmentId,
      )}/initialize`,
      request,
    )

  return response.data
}

export async function generateAssessmentSsp(
  organizationId: string,
  assessmentId: string,
  request: unknown,
) {
  const response =
    await apiClient.post(
      `${sspBase(
        organizationId,
        assessmentId,
      )}/generate`,
      request,
    )

  return response.data
}

export async function autosaveAssessmentSsp(
  organizationId: string,
  assessmentId: string,
  request: unknown,
) {
  const response =
    await apiClient.post(
      `${sspBase(
        organizationId,
        assessmentId,
      )}/editing/autosave`,
      request,
    )

  return response.data
}

export async function submitAssessmentSsp(
  organizationId: string,
  assessmentId: string,
  request: unknown,
) {
  const response =
    await apiClient.post(
      `${sspBase(
        organizationId,
        assessmentId,
      )}/submit`,
      request,
    )

  return response.data
}

export async function approveAssessmentSsp(
  organizationId: string,
  assessmentId: string,
  request: unknown,
) {
  const response =
    await apiClient.post(
      `${sspBase(
        organizationId,
        assessmentId,
      )}/approve`,
      request,
    )

  return response.data
}
