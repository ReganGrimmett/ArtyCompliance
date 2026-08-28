import {
  apiClient,
} from './client'

export type AssessmentConfigurationDirectoryKind =
  | 'c3paos'
  | 'assessors'
  | 'resources'

export type AssessmentC3PaoOption = {
  organizationId: string
  name: string
}

export type AssessmentDirectoryUser = {
  userId: string
  displayName: string
  email: string | null
  source: string
  isActive: boolean
}

export type AssessmentAssessor = {
  assignmentId: string
  userId: string
  displayName: string
  email: string | null
  isLead: boolean
  assignedAtUtc: string
  concurrencyToken: string
}

export type AssessmentConfigurationResource = {
  assignmentId: string
  resourceRoleDefinitionId: string
  roleKey: string
  roleName: string
  userId: string
  displayName: string
  email: string | null
  isPrimary: boolean
  effectiveFromUtc: string
  effectiveToUtc: string | null
  assignmentReason: string | null
  assignedAtUtc: string
  concurrencyToken: string
}

export type AssessmentConfiguration = {
  assessmentId: string
  organizationId: string
  organizationName: string
  assessmentName: string
  description: string | null
  framework: string
  level: string
  revision: string
  assessmentType: string
  status: string
  assessmentDate: string | null
  tenantReviewDueDate: string | null
  readinessReviewDueDate: string | null
  artifactDueDate: string | null
  c3PaoOrganizationId: string | null
  c3PaoOrganizationName: string | null
  assessors: AssessmentAssessor[]
  resources: AssessmentConfigurationResource[]
  versionNumber: number
  concurrencyToken: string
}

export type UpdateAssessmentConfigurationRequest = {
  expectedConcurrencyToken: string
  assessmentDate: string | null
  tenantReviewDueDate: string | null
  readinessReviewDueDate: string | null
  artifactDueDate: string | null
  c3PaoOrganizationId: string | null
}

export type AssessmentAssessorSelection = {
  userId: string
  isLead: boolean
}

export type ReplaceAssessmentAssessorsRequest = {
  expectedConcurrencyToken: string
  assessors: AssessmentAssessorSelection[]
}

export function assessmentConfigurationPath(
  organizationId: string,
  assessmentId: string,
) {
  return `/api/organizations/${organizationId}/assessments/${assessmentId}/configuration`
}

export function assessmentConfigurationDirectoryPath(
  organizationId: string,
  assessmentId: string,
  kind: AssessmentConfigurationDirectoryKind,
) {
  return `${assessmentConfigurationPath(
    organizationId,
    assessmentId,
  )}/directory/${kind}`
}

export function assessmentConfigurationAssessorsPath(
  organizationId: string,
  assessmentId: string,
) {
  return `${assessmentConfigurationPath(
    organizationId,
    assessmentId,
  )}/assessors`
}

function directoryRequestConfiguration(
  search?: string,
) {
  const normalized =
    search?.trim() ?? ''

  if (!normalized) {
    return undefined
  }

  return {
    params: {
      search: normalized,
    },
  }
}

export async function getAssessmentConfiguration(
  organizationId: string,
  assessmentId: string,
) {
  const response =
    await apiClient.get<
      AssessmentConfiguration
    >(
      assessmentConfigurationPath(
        organizationId,
        assessmentId,
      ),
    )

  return response.data
}

export async function updateAssessmentConfiguration(
  organizationId: string,
  assessmentId: string,
  request: UpdateAssessmentConfigurationRequest,
) {
  const response =
    await apiClient.put<
      AssessmentConfiguration
    >(
      assessmentConfigurationPath(
        organizationId,
        assessmentId,
      ),
      request,
    )

  return response.data
}

export async function listAssessmentC3PaoOptions(
  organizationId: string,
  assessmentId: string,
  search?: string,
) {
  const response =
    await apiClient.get<
      AssessmentC3PaoOption[]
    >(
      assessmentConfigurationDirectoryPath(
        organizationId,
        assessmentId,
        'c3paos',
      ),
      directoryRequestConfiguration(
        search,
      ),
    )

  return response.data
}

export async function listAssessmentAssessorOptions(
  organizationId: string,
  assessmentId: string,
  search?: string,
) {
  const response =
    await apiClient.get<
      AssessmentDirectoryUser[]
    >(
      assessmentConfigurationDirectoryPath(
        organizationId,
        assessmentId,
        'assessors',
      ),
      directoryRequestConfiguration(
        search,
      ),
    )

  return response.data
}

export async function listAssessmentResourceOptions(
  organizationId: string,
  assessmentId: string,
  search?: string,
) {
  const response =
    await apiClient.get<
      AssessmentDirectoryUser[]
    >(
      assessmentConfigurationDirectoryPath(
        organizationId,
        assessmentId,
        'resources',
      ),
      directoryRequestConfiguration(
        search,
      ),
    )

  return response.data
}

export async function replaceAssessmentAssessors(
  organizationId: string,
  assessmentId: string,
  request: ReplaceAssessmentAssessorsRequest,
) {
  const response =
    await apiClient.put<
      AssessmentConfiguration
    >(
      assessmentConfigurationAssessorsPath(
        organizationId,
        assessmentId,
      ),
      request,
    )

  return response.data
}