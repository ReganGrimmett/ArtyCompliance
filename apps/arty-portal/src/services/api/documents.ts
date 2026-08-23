import { apiClient } from './client'

export type AssessmentDocumentWorkspace = {
  assessmentId: string
  documents: unknown[]
}

export type AssessmentDocumentCapture = {
  id: string
  assessmentId: string
  createdAtUtc: string
}

function documentsBase(
  organizationId: string,
  assessmentId: string,
) {
  return `/api/organizations/${organizationId}/assessments/${assessmentId}`
}

export async function getAssessmentDocuments(
  organizationId: string,
  assessmentId: string,
) {
  const response =
    await apiClient.get<AssessmentDocumentWorkspace>(
      `${documentsBase(
        organizationId,
        assessmentId,
      )}/documents`,
    )

  return response.data
}

export async function listAssessmentDocumentCaptures(
  organizationId: string,
  assessmentId: string,
) {
  const response =
    await apiClient.get<AssessmentDocumentCapture[]>(
      `${documentsBase(
        organizationId,
        assessmentId,
      )}/document-captures`,
    )

  return response.data
}

export async function getAssessmentDocumentCapture(
  organizationId: string,
  assessmentId: string,
  captureId: string,
) {
  const response =
    await apiClient.get(
      `${documentsBase(
        organizationId,
        assessmentId,
      )}/document-captures/${captureId}`,
    )

  return response.data
}

export async function createAssessmentDocumentCapture(
  organizationId: string,
  assessmentId: string,
  request: unknown,
) {
  const response =
    await apiClient.post(
      `${documentsBase(
        organizationId,
        assessmentId,
      )}/document-captures`,
      request,
    )

  return response.data
}
