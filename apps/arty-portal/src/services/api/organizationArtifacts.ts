import {
  apiClient,
} from './client'

export type OrganizationArtifactLibrarySortField =
  | 'name'
  | 'artifactType'
  | 'framework'
  | 'objectiveMappingCount'
  | 'assessmentUseCount'
  | 'collectionMethod'
  | 'lastUpdated'
  | 'status'

export type OrganizationArtifactLibrarySortDirection =
  'asc' |
  'desc'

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
  frameworkId: string | null
  frameworkName: string | null
  frameworkVersionId: string | null
  objectiveMappingCount: number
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
  status?: string
  artifactType?: string
  framework?: string
  collectionMethod?: string
  assessmentUsage?: 'used' | 'unused'
  updatedWithinDays?: number
  sourceType?: string
  sortField?: OrganizationArtifactLibrarySortField
  sortDirection?: OrganizationArtifactLibrarySortDirection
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

function setTextQueryParameter(
  params: URLSearchParams,
  key: string,
  value: string | undefined,
) {
  const normalized =
    value?.trim()

  if (normalized) {
    params.set(
      key,
      normalized,
    )
  }
}

export function buildOrganizationArtifactLibraryQuery(
  query: OrganizationArtifactLibraryQuery,
) {
  const params =
    new URLSearchParams()

  setTextQueryParameter(
    params,
    'search',
    query.search,
  )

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

  setTextQueryParameter(
    params,
    'status',
    query.status,
  )

  setTextQueryParameter(
    params,
    'artifactType',
    query.artifactType,
  )

  setTextQueryParameter(
    params,
    'framework',
    query.framework,
  )

  setTextQueryParameter(
    params,
    'collectionMethod',
    query.collectionMethod,
  )

  setTextQueryParameter(
    params,
    'assessmentUsage',
    query.assessmentUsage,
  )

  if (
    query.updatedWithinDays !== undefined
  ) {
    params.set(
      'updatedWithinDays',
      String(query.updatedWithinDays),
    )
  }

  setTextQueryParameter(
    params,
    'sourceType',
    query.sourceType,
  )

  setTextQueryParameter(
    params,
    'sortField',
    query.sortField,
  )

  setTextQueryParameter(
    params,
    'sortDirection',
    query.sortDirection,
  )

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