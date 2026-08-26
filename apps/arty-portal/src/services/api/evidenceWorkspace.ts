import {
  apiClient,
} from "./client"


export type EvidenceWorkspaceReadModel = {
  organizationId:string
  totalEvidenceItems:number
  approvedEvidenceItems:number
  pendingReviewItems:number
  missingEvidenceItems:number
  evidenceHealthPercent:number
  generatedAtUtc:string
}


export type EvidenceInventorySort =
  "name" |
  "assessment" |
  "status" |
  "created" |
  "updated" |
  "expires"


export type InventorySortDirection =
  "asc" |
  "desc"


export type EvidenceFreshness =
  "fresh" |
  "stale" |
  "expired" |
  "unknown"


export type EvidenceInventoryQuery = {
  search?:string
  status?:string
  freshness?:EvidenceFreshness
  includeArchived?:boolean
  sortBy?:EvidenceInventorySort
  sortDirection?:InventorySortDirection
  page?:number
  pageSize?:number
}


export type EvidenceInventoryItem = {
  id:string
  assessmentId:string
  assessmentName:string
  name:string
  status:string
  isDeleted:boolean
  currentVersionId:string|null
  currentFinalizedVersionId:string|null
  versionNumber:number|null
  fileName:string|null
  contentType:string|null
  fileSizeBytes:number|null
  sha256Hash:string|null
  lifecycleState:string|null
  storageState:string|null
  freshnessState:string
  evidenceObservedAtUtc:string|null
  freshUntilUtc:string|null
  expiresAtUtc:string|null
  currentVersionCreatedAtUtc:string|null
  createdAtUtc:string
  updatedAtUtc:string|null
}


export type EvidenceInventoryResponse = {
  organizationId:string
  items:EvidenceInventoryItem[]
  totalCount:number
  page:number
  pageSize:number
}


function appendQueryValue(
  params:URLSearchParams,
  key:string,
  value:string|number|boolean|undefined,
){
  if(
    value === undefined ||
    value === ""
  ){
    return
  }

  params.set(
    key,
    String(value),
  )
}


export function buildEvidenceInventoryQuery(
  query:EvidenceInventoryQuery,
){
  const params=
    new URLSearchParams()

  appendQueryValue(
    params,
    "search",
    query.search?.trim(),
  )

  appendQueryValue(
    params,
    "status",
    query.status?.trim(),
  )

  appendQueryValue(
    params,
    "freshness",
    query.freshness,
  )

  if(query.includeArchived){
    appendQueryValue(
      params,
      "includeArchived",
      true,
    )
  }

  appendQueryValue(
    params,
    "sortBy",
    query.sortBy,
  )

  appendQueryValue(
    params,
    "sortDirection",
    query.sortDirection,
  )

  appendQueryValue(
    params,
    "page",
    query.page,
  )

  appendQueryValue(
    params,
    "pageSize",
    query.pageSize,
  )

  return params.toString()
}


export async function getEvidenceWorkspace(
  organizationId:string,
){
  const response=
    await apiClient.get<EvidenceWorkspaceReadModel>(
      `/api/organizations/${organizationId}/evidence/workspace`,
    )

  return response.data
}


export async function getEvidenceInventory(
  organizationId:string,
  query:EvidenceInventoryQuery,
){
  const queryString=
    buildEvidenceInventoryQuery(
      query,
    )

  const suffix=
    queryString
      ? `?${queryString}`
      : ""

  const response=
    await apiClient.get<EvidenceInventoryResponse>(
      `/api/organizations/${organizationId}/evidence/inventory${suffix}`,
    )

  return response.data
}