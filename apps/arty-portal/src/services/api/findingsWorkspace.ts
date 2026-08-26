import {
  apiClient,
} from "./client"


export type FindingWorkspaceReadModel = {
  organizationId:string
  totalFindings:number
  openFindings:number
  criticalFindings:number
  highRiskFindings:number
  overdueRemediations:number
  acceptedRiskItems:number
  generatedAtUtc:string
}


export type FindingInventorySort =
  "reference" |
  "title" |
  "assessment" |
  "severity" |
  "status" |
  "created" |
  "updated"


export type InventorySortDirection =
  "asc" |
  "desc"


export type FindingInventoryQuery = {
  search?:string
  status?:string
  severity?:string
  includeArchived?:boolean
  sortBy?:FindingInventorySort
  sortDirection?:InventorySortDirection
  page?:number
  pageSize?:number
}


export type FindingInventoryItem = {
  id:string
  assessmentId:string
  assessmentName:string
  assessmentFrameworkNodeId:string|null
  referenceCode:string
  findingTypeKey:string
  title:string
  severityKey:string|null
  lifecycleState:string
  sourceType:string|null
  createdAtUtc:string
  updatedAtUtc:string|null
  resolvedAtUtc:string|null
  closedAtUtc:string|null
  isArchived:boolean
}


export type FindingInventoryResponse = {
  organizationId:string
  items:FindingInventoryItem[]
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


export function buildFindingInventoryQuery(
  query:FindingInventoryQuery,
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
    "severity",
    query.severity?.trim(),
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


export async function getFindingsWorkspace(
  organizationId:string,
){
  const response=
    await apiClient.get<FindingWorkspaceReadModel>(
      `/api/organizations/${organizationId}/findings/workspace`,
    )

  return response.data
}


export async function getFindingInventory(
  organizationId:string,
  query:FindingInventoryQuery,
){
  const queryString=
    buildFindingInventoryQuery(
      query,
    )

  const suffix=
    queryString
      ? `?${queryString}`
      : ""

  const response=
    await apiClient.get<FindingInventoryResponse>(
      `/api/organizations/${organizationId}/findings/inventory${suffix}`,
    )

  return response.data
}