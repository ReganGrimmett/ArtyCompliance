import {
  apiClient,
} from "./client"


export type AssessmentPoamSummary = {
  id: string
  status?: string | null
  title?: string | null
}


function poamBase(
  organizationId: string,
  assessmentId: string,
) {
  return `/api/organizations/${organizationId}/assessments/${assessmentId}/poam`
}


export async function listAssessmentPoamPlans(
  organizationId: string,
  assessmentId: string,
) {
  const response =
    await apiClient.get<AssessmentPoamSummary[]>(
      poamBase(
        organizationId,
        assessmentId,
      ),
    )

  return response.data
}


export async function getAssessmentPoamPlan(
  organizationId: string,
  assessmentId: string,
  planId: string,
) {
  const response =
    await apiClient.get(
      `${poamBase(
        organizationId,
        assessmentId,
      )}/${planId}`,
    )

  return response.data
}