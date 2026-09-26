import {
  apiClient,
} from './client'

export type PoamInventorySort =
  | 'key'
  | 'title'
  | 'assessment'
  | 'status'
  | 'purpose'
  | 'due'
  | 'created'
  | 'updated'

export type PoamSortDirection =
  | 'asc'
  | 'desc'

export type PoamInventoryQuery = {
  search?: string
  status?: string
  purpose?: string
  includeArchived?: boolean
  overdueOnly?: boolean
  sortBy?: PoamInventorySort
  sortDirection?: PoamSortDirection
  page?: number
  pageSize?: number
}

export type PoamWorkspaceSummary = {
  organizationId: string
  totalPlans: number
  activePlans: number
  readyForCloseoutPlans: number
  closedPlans: number
  overdueItems: number
  archivedPlans: number
  generatedAtUtc: string
}

export type PoamInventoryItem = {
  id: string
  assessmentId: string
  assessmentName: string
  planKey: string
  purposeKey: string
  title: string
  status: string
  complianceLevelKey: string | null
  assessmentTrackKey: string | null
  conditionalStatusDateUtc: string | null
  closeoutDueAtUtc: string | null
  itemCount: number
  openItemCount: number
  overdueItemCount: number
  createdAtUtc: string
  updatedAtUtc: string | null
  closedAtUtc: string | null
  isArchived: boolean
  concurrencyToken: string
}

export type PoamInventoryResponse = {
  organizationId: string
  items: PoamInventoryItem[]
  totalCount: number
  page: number
  pageSize: number
}

export type PoamPlanDetail = {
  id: string
  assessmentId: string
  planKey: string
  purposeKey: string
  title: string
  status: string
  complianceLevelKey: string | null
  assessmentTrackKey: string | null
  policyProfile: string | null
  conditionalStatusDateUtc: string | null
  closeoutDueAtUtc: string | null
  closedAtUtc: string | null
  isArchived: boolean
  createdAtUtc: string
  updatedAtUtc: string | null
  concurrencyToken: string
}

export type PoamItem = {
  id: string
  planId: string
  findingId: string | null
  assessmentFrameworkNodeId: string | null
  requirementStableKey: string | null
  title: string
  deficiency: string
  remediationPlan: string
  status: string
  eligibilityState: string
  eligibilityReasonCode: string | null
  responsibleUserId: string | null
  responsibleParty: string | null
  targetCompletionDateUtc: string | null
  actualCompletionDateUtc: string | null
  sortOrder: number
  isArchived: boolean
  createdAtUtc: string
  updatedAtUtc: string | null
  concurrencyToken: string
}

export type PoamHistoryItem = {
  id: string
  planId: string
  entityType: string
  entityId: string
  action: string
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

function append(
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

export function buildPoamInventoryQuery(
  query: PoamInventoryQuery,
) {
  const params =
    new URLSearchParams()

  append(
    params,
    'search',
    query.search?.trim(),
  )

  append(
    params,
    'status',
    query.status?.trim(),
  )

  append(
    params,
    'purpose',
    query.purpose?.trim(),
  )

  if (query.includeArchived) {
    append(
      params,
      'includeArchived',
      true,
    )
  }

  if (query.overdueOnly) {
    append(
      params,
      'overdueOnly',
      true,
    )
  }

  append(
    params,
    'sortBy',
    query.sortBy,
  )

  append(
    params,
    'sortDirection',
    query.sortDirection,
  )

  append(
    params,
    'page',
    query.page,
  )

  append(
    params,
    'pageSize',
    query.pageSize,
  )

  return params.toString()
}

export async function getPoamWorkspaceSummary(
  organizationId: string,
  signal?: AbortSignal,
) {
  const response =
    await apiClient.get<PoamWorkspaceSummary>(
      `/api/organizations/${organizationId}/poam/summary`,
      {
        signal,
      },
    )

  return response.data
}

export async function getPoamInventory(
  organizationId: string,
  query: PoamInventoryQuery,
  signal?: AbortSignal,
) {
  const serialized =
    buildPoamInventoryQuery(
      query,
    )

  const suffix =
    serialized
      ? `?${serialized}`
      : ''

  const response =
    await apiClient.get<PoamInventoryResponse>(
      `/api/organizations/${organizationId}/poam/inventory${suffix}`,
      {
        signal,
      },
    )

  return response.data
}

export async function getPoamPlan(
  organizationId: string,
  planId: string,
  signal?: AbortSignal,
) {
  const response =
    await apiClient.get<PoamPlanDetail>(
      `/api/organizations/${organizationId}/poam/${planId}`,
      {
        signal,
      },
    )

  return response.data
}

export async function getPoamItems(
  organizationId: string,
  planId: string,
  includeArchived = false,
  signal?: AbortSignal,
) {
  const response =
    await apiClient.get<PoamItem[]>(
      `/api/organizations/${organizationId}/poam/${planId}/items`,
      {
        params: {
          includeArchived,
        },
        signal,
      },
    )

  return response.data
}

export async function getPoamHistory(
  organizationId: string,
  planId: string,
  signal?: AbortSignal,
) {
  const response =
    await apiClient.get<PoamHistoryItem[]>(
      `/api/organizations/${organizationId}/poam/${planId}/history`,
      {
        signal,
      },
    )

  return response.data
}
