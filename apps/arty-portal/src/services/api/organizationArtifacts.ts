import {
  apiClient,
} from './client'

export type OrganizationArtifactLibraryItem = {
  artifactId: string
  ownerOrganizationId: string
  ownershipKind: string
  accessClassification: string
  name: string
  description: string | null
  artifactType: string
  status: string
  collectionMethod: string
  sourceType: string
  sourceSystem: string | null
  artifactDefinitionId: string | null
  artifactDefinitionVersionId: string | null
  currentVersionId: string | null
  currentFinalizedVersionId: string | null
  versionCount: number
  assessmentUseCount: number
  createdAtUtc: string
  updatedAtUtc: string | null
  concurrencyToken: string
}

export type OrganizationArtifactLibraryResult = {
  items: OrganizationArtifactLibraryItem[]
  totalCount: number
  page: number
  pageSize: number
}

export type OrganizationArtifactAssessmentUse = {
  associationId: string
  assessmentId: string
  artifactVersionId: string | null
  isActive: boolean
  assessmentFrameworkNodeIds: string[]
  linkedAtUtc: string
}

export type OrganizationArtifactDetail = {
  artifact: OrganizationArtifactLibraryItem
  assessmentUses:
    OrganizationArtifactAssessmentUse[]
}

export type OrganizationArtifactLibraryQuery = {
  search?: string
  includeArchived?: boolean
  page?: number
  pageSize?: number
}

export type LinkOrganizationArtifactToAssessmentRequest = {
  artifactVersionId?: string | null
  assessmentFrameworkNodeIds:
    readonly string[]
  linkReason?: string | null
}

export type OrganizationArtifactAssessmentLinkResult = {
  associationId: string
  assessmentId: string
  artifactId: string
  artifactVersionId: string | null
  [key: string]: unknown
}

export function organizationArtifactLibraryBase(
  organizationId: string,
) {
  return (
    `/api/organizations/${organizationId}` +
    '/artifacts/library'
  )
}

export function organizationArtifactLibraryItemRoute(
  organizationId: string,
  artifactId: string,
) {
  return (
    `${organizationArtifactLibraryBase(
      organizationId,
    )}/${artifactId}`
  )
}

export function buildOrganizationArtifactLibraryQuery(
  query: OrganizationArtifactLibraryQuery,
) {
  const params =
    new URLSearchParams()

  const search =
    query.search?.trim()

  if (search) {
    params.set(
      'search',
      search,
    )
  }

  if (
    query.includeArchived !== undefined
  ) {
    params.set(
      'includeArchived',
      String(query.includeArchived),
    )
  }

  if (
    query.page !== undefined
  ) {
    params.set(
      'page',
      String(query.page),
    )
  }

  if (
    query.pageSize !== undefined
  ) {
    params.set(
      'pageSize',
      String(query.pageSize),
    )
  }

  return params
}

export async function listOrganizationArtifacts(
  organizationId: string,
  query: OrganizationArtifactLibraryQuery = {},
) {
  const response =
    await apiClient.get<
      OrganizationArtifactLibraryResult
    >(
      organizationArtifactLibraryBase(
        organizationId,
      ),
      {
        params:
          buildOrganizationArtifactLibraryQuery(
            query,
          ),
      },
    )

  return response.data
}

export async function getOrganizationArtifact(
  organizationId: string,
  artifactId: string,
) {
  const response =
    await apiClient.get<
      OrganizationArtifactDetail
    >(
      organizationArtifactLibraryItemRoute(
        organizationId,
        artifactId,
      ),
    )

  return response.data
}

export async function linkOrganizationArtifactToAssessment(
  organizationId: string,
  artifactId: string,
  assessmentId: string,
  request:
    LinkOrganizationArtifactToAssessmentRequest,
) {
  const response =
    await apiClient.post<
      OrganizationArtifactAssessmentLinkResult
    >(
      `${organizationArtifactLibraryItemRoute(
        organizationId,
        artifactId,
      )}/assessments/${assessmentId}/link`,
      request,
    )

  return response.data
}