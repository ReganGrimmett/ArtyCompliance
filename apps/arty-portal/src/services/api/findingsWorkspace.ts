import {
  apiClient,
} from './client'

export type FindingWorkspaceSummary = {
  organizationId: string
  totalFindings: number
  openFindings: number
  criticalFindings: number
  highRiskFindings: number
  archivedFindings: number
  generatedAtUtc: string
}

export type FindingInventorySort =
  | 'reference'
  | 'title'
  | 'assessment'
  | 'severity'
  | 'status'
  | 'created'
  | 'updated'

export type InventorySortDirection =
  | 'asc'
  | 'desc'

export type FindingInventoryQuery = {
  search?: string
  status?: string
  severity?: string
  includeArchived?: boolean
  sortBy?: FindingInventorySort
  sortDirection?: InventorySortDirection
  page?: number
  pageSize?: number
}

export type FindingInventoryItem = {
  id: string
  assessmentId: string | null
  assessmentName: string | null
  assessmentFrameworkNodeId: string | null
  referenceCode: string
  findingTypeKey: string
  title: string
  severityKey: string | null
  lifecycleState: string
  sourceType: string | null
  createdAtUtc: string
  updatedAtUtc: string | null
  resolvedAtUtc: string | null
  closedAtUtc: string | null
  isArchived: boolean
}

export type FindingInventoryResponse = {
  organizationId: string
  items: FindingInventoryItem[]
  totalCount: number
  page: number
  pageSize: number
}

export type FindingDetail = {
  id: string
  assessmentId: string | null
  assessmentFrameworkNodeId: string | null
  referenceCode: string
  findingTypeKey: string
  title: string
  statement: string
  impact: string | null
  recommendation: string | null
  severityKey: string | null
  lifecycleState: string
  determinationSnapshot: string | null
  sourceType: string
  sourceReference: string | null
  createdAtUtc: string
  updatedAtUtc: string | null
  resolvedAtUtc: string | null
  closedAtUtc: string | null
  isArchived: boolean
  concurrencyToken: string
}

export type FindingLink = {
  id: string
  findingId: string
  linkType: string
  targetId: string
  targetVersionId: string | null
  targetStableKey: string | null
  relationshipType: string
  notes: string | null
  sortOrder: number
  createdAtUtc: string
}

export type FindingHistoryItem = {
  id: string
  findingId: string
  action: string
  fromState: string | null
  toState: string | null
  snapshotJson: string
  detailJson: string | null
  actorUserId: string | null
  actorOrganizationId: string | null
  targetOrganizationId: string
  accessPath: string
  designation: string | null
  accessGrantId: string | null
  createdAtUtc: string
}

function appendQueryValue(
  params: URLSearchParams,
  key: string,
  value:
    | string
    | number
    | boolean
    | undefined,
) {
  if (
    value === undefined ||
    value === ''
  ) {
    return
  }

  params.set(
    key,
    String(value),
  )
}

export function buildFindingInventoryQuery(
  query: FindingInventoryQuery,
) {
  const params =
    new URLSearchParams()

  appendQueryValue(
    params,
    'search',
    query.search?.trim(),
  )

  appendQueryValue(
    params,
    'status',
    query.status?.trim(),
  )

  appendQueryValue(
    params,
    'severity',
    query.severity?.trim(),
  )

  if (query.includeArchived) {
    appendQueryValue(
      params,
      'includeArchived',
      true,
    )
  }

  appendQueryValue(
    params,
    'sortBy',
    query.sortBy,
  )

  appendQueryValue(
    params,
    'sortDirection',
    query.sortDirection,
  )

  appendQueryValue(
    params,
    'page',
    query.page,
  )

  appendQueryValue(
    params,
    'pageSize',
    query.pageSize,
  )

  return params.toString()
}

/*
 * Legacy summary API remains callable for compatibility, but
 * Compliance Operations uses the target-aware projection below.
 */
export async function getFindingsWorkspace(
  organizationId: string,
  signal?: AbortSignal,
) {
  const response =
    await apiClient.get<FindingWorkspaceSummary>(
      `/api/organizations/${organizationId}/findings/workspace`,
      {
        signal,
      },
    )

  return response.data
}

export async function getFindingWorkspaceSummary(
  organizationId: string,
  signal?: AbortSignal,
) {
  const response =
    await apiClient.get<FindingWorkspaceSummary>(
      `/api/organizations/${organizationId}/findings/summary`,
      {
        signal,
      },
    )

  return response.data
}

export async function getFindingInventory(
  organizationId: string,
  query: FindingInventoryQuery,
  signal?: AbortSignal,
) {
  const queryString =
    buildFindingInventoryQuery(
      query,
    )

  const suffix =
    queryString
      ? `?${queryString}`
      : ''

  const response =
    await apiClient.get<FindingInventoryResponse>(
      `/api/organizations/${organizationId}/findings/inventory${suffix}`,
      {
        signal,
      },
    )

  return response.data
}

export async function getFindingDetail(
  organizationId: string,
  findingId: string,
  signal?: AbortSignal,
) {
  const response =
    await apiClient.get<FindingDetail>(
      `/api/organizations/${organizationId}/findings/${findingId}`,
      {
        signal,
      },
    )

  return response.data
}

export async function getFindingLinks(
  organizationId: string,
  findingId: string,
  signal?: AbortSignal,
) {
  const response =
    await apiClient.get<FindingLink[]>(
      `/api/organizations/${organizationId}/findings/${findingId}/links`,
      {
        signal,
      },
    )

  return response.data
}

export async function getFindingHistory(
  organizationId: string,
  findingId: string,
  signal?: AbortSignal,
) {
  const response =
    await apiClient.get<FindingHistoryItem[]>(
      `/api/organizations/${organizationId}/findings/${findingId}/history`,
      {
        signal,
      },
    )

  return response.data
}
