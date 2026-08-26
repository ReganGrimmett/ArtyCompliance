import {
  apiClient,
} from './client'

export type ResourceRoleDefinition = {
  id: string
  roleKey: string
  name: string
  description: string | null
  isSystemDefined: boolean
  isArchived: boolean
  concurrencyToken: string
}

export type AssessmentResourceAssignment = {
  id: string
  assessmentId: string
  resourceRoleDefinitionId: string
  assignedUserId: string
  effectiveFromUtc: string
  effectiveToUtc: string | null
  isActive: boolean
  isPrimary: boolean
  assignmentReason: string | null
  assignedByUserId: string
  assignedAtUtc: string
  endedByUserId: string | null
  endedAtUtc: string | null
  concurrencyToken: string
}

export type AssignAssessmentResourceRequest = {
  resourceRoleDefinitionId: string
  assignedUserId: string
  effectiveFromUtc: string
  effectiveToUtc: string | null
  assignmentReason: string | null
  allowScheduleConflictOverride: boolean
  scheduleConflictOverrideReason: string | null
  isPrimary: boolean
}

export function resourceRolesPath(
  organizationId: string,
) {
  return `/api/organizations/${organizationId}/work/resource-roles`
}

export function assessmentResourcesPath(
  organizationId: string,
  assessmentId: string,
) {
  return `/api/organizations/${organizationId}/work/assessments/${assessmentId}/resources`
}

export function assessmentResourcePrimaryPath(
  organizationId: string,
  assignmentId: string,
) {
  return `/api/organizations/${organizationId}/work/assessment-resource-assignments/${assignmentId}/primary`
}

export function assessmentResourceEndPath(
  organizationId: string,
  assignmentId: string,
) {
  return `/api/organizations/${organizationId}/work/assessment-resource-assignments/${assignmentId}/end`
}

export async function listResourceRoles(
  organizationId: string,
  includeArchived = false,
) {
  const response =
    await apiClient.get<
      ResourceRoleDefinition[]
    >(
      resourceRolesPath(
        organizationId,
      ),
      {
        params: {
          includeArchived,
        },
      },
    )

  return response.data
}

export async function listAssessmentResources(
  organizationId: string,
  assessmentId: string,
  includeEnded = false,
) {
  const response =
    await apiClient.get<
      AssessmentResourceAssignment[]
    >(
      assessmentResourcesPath(
        organizationId,
        assessmentId,
      ),
      {
        params: {
          includeEnded,
        },
      },
    )

  return response.data
}

export async function assignAssessmentResource(
  organizationId: string,
  assessmentId: string,
  request: AssignAssessmentResourceRequest,
) {
  const response =
    await apiClient.post<
      AssessmentResourceAssignment
    >(
      assessmentResourcesPath(
        organizationId,
        assessmentId,
      ),
      request,
    )

  return response.data
}

export async function setAssessmentResourcePrimary(
  organizationId: string,
  assignmentId: string,
  request: {
    expectedConcurrencyToken: string
    isPrimary: boolean
  },
) {
  const response =
    await apiClient.put<
      AssessmentResourceAssignment
    >(
      assessmentResourcePrimaryPath(
        organizationId,
        assignmentId,
      ),
      request,
    )

  return response.data
}

export async function endAssessmentResource(
  organizationId: string,
  assignmentId: string,
  request: {
    expectedConcurrencyToken: string
    reason: string | null
  },
) {
  await apiClient.post(
    assessmentResourceEndPath(
      organizationId,
      assignmentId,
    ),
    request,
  )
}
