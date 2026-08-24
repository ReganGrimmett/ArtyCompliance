import {
  apiClient,
} from "./client"


export type AssessmentFindingSummary = {
  id: string
  title?: string | null
  status?: string | null
  severity?: string | null
  requirementId?: string | null
  createdAtUtc?: string | null
}


function findingsBase(
  organizationId: string,
  assessmentId: string,
) {
  return `/api/organizations/${organizationId}/assessments/${assessmentId}/findings`
}


export async function listAssessmentFindings(
  organizationId: string,
  assessmentId: string,
) {
  const response =
    await apiClient.get<AssessmentFindingSummary[]>(
      findingsBase(
        organizationId,
        assessmentId,
      ),
    )

  return response.data
}


export async function getAssessmentFinding(
  organizationId: string,
  assessmentId: string,
  findingId: string,
) {
  const response =
    await apiClient.get(
      `${findingsBase(
        organizationId,
        assessmentId,
      )}/${findingId}`,
    )

  return response.data
}


export async function getAssessmentFindingHistory(
  organizationId: string,
  assessmentId: string,
  findingId: string,
) {
  const response =
    await apiClient.get(
      `${findingsBase(
        organizationId,
        assessmentId,
      )}/${findingId}/history`,
    )

  return response.data
}