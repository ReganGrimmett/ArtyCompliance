import {
  apiClient,
} from './client'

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

/*
 * Plan identity is target-wide. Keep assessmentId in the public
 * signature for existing callers, but never manufacture the
 * nonexistent assessment-scoped detail route.
 */
export async function getAssessmentPoamPlan(
  organizationId: string,
  _assessmentId: string,
  planId: string,
) {
  const response =
    await apiClient.get(
      `/api/organizations/${organizationId}/poam/${planId}`,
    )

  return response.data
}
