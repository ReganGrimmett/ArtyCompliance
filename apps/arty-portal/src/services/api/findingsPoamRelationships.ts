import {
  apiClient,
} from './client'

export type FindingsPoamChangeReviewRelationship = {
  id: string
  friendlyNumber: string
  title: string
  status: string
  categoryKey: string
}

export type FindingsPoamTaskRelationship = {
  id: string
  workItemKey: string
  title: string
  status: string
  priority: string
  dueAtUtc: string | null
  isArchived: boolean
  linkId: string
}

export type FindingPoamRelationship = {
  planId: string
  planKey: string
  planTitle: string
  planStatus: string
  planIsArchived: boolean
  itemId: string
  itemTitle: string
  itemStatus: string
  itemIsArchived: boolean
}

export type PoamFindingRelationship = {
  findingId: string
  referenceCode: string
  title: string
  lifecycleState: string
  severityKey: string | null
  isArchived: boolean
  poamItemId: string
  poamItemTitle: string
  poamItemStatus: string
}

export type FindingDeviceRelationship = {
  deviceId: string
  displayName: string
  hostName: string | null
  operatingSystem: string | null
  relationshipType: string
  notes: string | null
}

export type FindingRelationshipsResponse = {
  organizationId: string
  findingId: string
  assessmentId: string | null
  changeReviews: FindingsPoamChangeReviewRelationship[]
  tasks: FindingsPoamTaskRelationship[]
  poams: FindingPoamRelationship[]
  devices: FindingDeviceRelationship[]
}

export type PoamRelationshipsResponse = {
  organizationId: string
  planId: string
  assessmentId: string
  changeReviews: FindingsPoamChangeReviewRelationship[]
  tasks: FindingsPoamTaskRelationship[]
  findings: PoamFindingRelationship[]
}

export type PoamItemRouteResponse = {
  itemId: string
  planId: string
  planKey: string
  planTitle: string
  planStatus: string
}

export async function getFindingRelationships(
  organizationId: string,
  findingId: string,
  signal?: AbortSignal,
) {
  const response =
    await apiClient.get<FindingRelationshipsResponse>(
      `/api/organizations/${organizationId}/findings/${findingId}/relationships`,
      {
        signal,
      },
    )

  return response.data
}

export async function getPoamRelationships(
  organizationId: string,
  planId: string,
  signal?: AbortSignal,
) {
  const response =
    await apiClient.get<PoamRelationshipsResponse>(
      `/api/organizations/${organizationId}/poam/${planId}/relationships`,
      {
        signal,
      },
    )

  return response.data
}

export async function getPoamItemRoute(
  organizationId: string,
  itemId: string,
  signal?: AbortSignal,
) {
  const response =
    await apiClient.get<PoamItemRouteResponse>(
      `/api/organizations/${organizationId}/poam/items/${itemId}/route`,
      {
        signal,
      },
    )

  return response.data
}
