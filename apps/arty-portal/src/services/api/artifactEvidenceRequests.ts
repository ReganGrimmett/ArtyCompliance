import {
  apiClient,
} from './client'

export type ArtifactEvidenceRequestRecord = {
  id: string
  requestNumber: string
  assessmentId: string
  targetOrganizationId: string
  title: string
  evidenceNeeded: string
  status: string
  priority: string
  requirementNodeId?: string | null
  assignedToUserId?: string | null
  dueAtUtc?: string | null
  resolvedAtUtc?: string | null
  updatedAtUtc?: string | null
  concurrencyToken: string
  [key: string]: unknown
}

export type ArtifactEvidenceRequestListResult = {
  items: ArtifactEvidenceRequestRecord[]
  totalCount: number
  page: number
  pageSize: number
}

export type ArtifactEvidenceRequestQuery = {
  search?: string
  statuses?: readonly string[]
  priorities?: readonly string[]
  assignedToUserId?: string | null
  dueFromUtc?: string | null
  dueToUtc?: string | null
  page?: number
  pageSize?: number
}

export type CreateArtifactEvidenceRequestRequest = {
  artifactDefinitionOwnerOrganizationId?: string | null
  artifactDefinitionId?: string | null
  artifactDefinitionVersionId?: string | null
  requirementNodeId?: string | null
  objectiveNodeIds: readonly string[]
  title: string
  evidenceNeeded: string
  description?: string | null
  expectedFormat?: string | null
  collectionMethod?: string | null
  assignedToUserId?: string | null
  priority?: string | null
  dueAtUtc?: string | null
  notes?: string | null
}

export type AssignArtifactEvidenceRequestRequest = {
  assignedToUserId: string
  expectedConcurrencyToken: string
}

export type ArtifactEvidenceRequestTransitionRequest = {
  expectedConcurrencyToken: string
  reason?: string | null
}

export type LinkArtifactEvidenceRequestRequest = {
  artifactVersionId?: string | null
  expectedConcurrencyToken: string
}

export function artifactEvidenceRequestBase(
  organizationId: string,
  assessmentId: string,
) {
  return (
    `/api/organizations/${organizationId}` +
    `/assessments/${assessmentId}` +
    '/artifacts/evidence-requests'
  )
}

export function artifactEvidenceRequestRoute(
  organizationId: string,
  assessmentId: string,
  evidenceRequestId: string,
) {
  return (
    `${artifactEvidenceRequestBase(
      organizationId,
      assessmentId,
    )}/${evidenceRequestId}`
  )
}

export function buildArtifactEvidenceRequestQuery(
  query: ArtifactEvidenceRequestQuery,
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
    query.statuses &&
    query.statuses.length > 0
  ) {
    params.set(
      'statuses',
      query.statuses.join(','),
    )
  }

  if (
    query.priorities &&
    query.priorities.length > 0
  ) {
    params.set(
      'priorities',
      query.priorities.join(','),
    )
  }

  if (query.assignedToUserId) {
    params.set(
      'assignedToUserId',
      query.assignedToUserId,
    )
  }

  if (query.dueFromUtc) {
    params.set(
      'dueFromUtc',
      query.dueFromUtc,
    )
  }

  if (query.dueToUtc) {
    params.set(
      'dueToUtc',
      query.dueToUtc,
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

export async function listArtifactEvidenceRequests(
  organizationId: string,
  assessmentId: string,
  query: ArtifactEvidenceRequestQuery = {},
) {
  const response =
    await apiClient.get<
      ArtifactEvidenceRequestListResult
    >(
      artifactEvidenceRequestBase(
        organizationId,
        assessmentId,
      ),
      {
        params:
          buildArtifactEvidenceRequestQuery(
            query,
          ),
      },
    )

  return response.data
}

export async function getArtifactEvidenceRequest(
  organizationId: string,
  assessmentId: string,
  evidenceRequestId: string,
) {
  const response =
    await apiClient.get<
      ArtifactEvidenceRequestRecord
    >(
      artifactEvidenceRequestRoute(
        organizationId,
        assessmentId,
        evidenceRequestId,
      ),
    )

  return response.data
}

export async function createArtifactEvidenceRequest(
  organizationId: string,
  assessmentId: string,
  request: CreateArtifactEvidenceRequestRequest,
) {
  const response =
    await apiClient.post<
      ArtifactEvidenceRequestRecord
    >(
      artifactEvidenceRequestBase(
        organizationId,
        assessmentId,
      ),
      request,
    )

  return response.data
}

export async function assignArtifactEvidenceRequest(
  organizationId: string,
  assessmentId: string,
  evidenceRequestId: string,
  request: AssignArtifactEvidenceRequestRequest,
) {
  const response =
    await apiClient.put<
      ArtifactEvidenceRequestRecord
    >(
      `${artifactEvidenceRequestRoute(
        organizationId,
        assessmentId,
        evidenceRequestId,
      )}/assignment`,
      request,
    )

  return response.data
}

async function transitionArtifactEvidenceRequest(
  organizationId: string,
  assessmentId: string,
  evidenceRequestId: string,
  action: string,
  request:
    ArtifactEvidenceRequestTransitionRequest,
) {
  const response =
    await apiClient.post<
      ArtifactEvidenceRequestRecord
    >(
      `${artifactEvidenceRequestRoute(
        organizationId,
        assessmentId,
        evidenceRequestId,
      )}/${action}`,
      request,
    )

  return response.data
}

export function startArtifactEvidenceRequest(
  organizationId: string,
  assessmentId: string,
  evidenceRequestId: string,
  request:
    ArtifactEvidenceRequestTransitionRequest,
) {
  return transitionArtifactEvidenceRequest(
    organizationId,
    assessmentId,
    evidenceRequestId,
    'start',
    request,
  )
}

export function submitArtifactEvidenceRequest(
  organizationId: string,
  assessmentId: string,
  evidenceRequestId: string,
  request:
    ArtifactEvidenceRequestTransitionRequest,
) {
  return transitionArtifactEvidenceRequest(
    organizationId,
    assessmentId,
    evidenceRequestId,
    'submit',
    request,
  )
}

export function reviewArtifactEvidenceRequest(
  organizationId: string,
  assessmentId: string,
  evidenceRequestId: string,
  request:
    ArtifactEvidenceRequestTransitionRequest,
) {
  return transitionArtifactEvidenceRequest(
    organizationId,
    assessmentId,
    evidenceRequestId,
    'review',
    request,
  )
}

export function requestArtifactEvidenceUpdate(
  organizationId: string,
  assessmentId: string,
  evidenceRequestId: string,
  request:
    ArtifactEvidenceRequestTransitionRequest,
) {
  return transitionArtifactEvidenceRequest(
    organizationId,
    assessmentId,
    evidenceRequestId,
    'request-update',
    request,
  )
}

export function acceptArtifactEvidenceRequest(
  organizationId: string,
  assessmentId: string,
  evidenceRequestId: string,
  request:
    ArtifactEvidenceRequestTransitionRequest,
) {
  return transitionArtifactEvidenceRequest(
    organizationId,
    assessmentId,
    evidenceRequestId,
    'accept',
    request,
  )
}

export function cancelArtifactEvidenceRequest(
  organizationId: string,
  assessmentId: string,
  evidenceRequestId: string,
  request:
    ArtifactEvidenceRequestTransitionRequest,
) {
  return transitionArtifactEvidenceRequest(
    organizationId,
    assessmentId,
    evidenceRequestId,
    'cancel',
    request,
  )
}

export function markArtifactEvidenceRequestNotApplicable(
  organizationId: string,
  assessmentId: string,
  evidenceRequestId: string,
  request:
    ArtifactEvidenceRequestTransitionRequest,
) {
  return transitionArtifactEvidenceRequest(
    organizationId,
    assessmentId,
    evidenceRequestId,
    'not-applicable',
    request,
  )
}

export async function linkArtifactToEvidenceRequest(
  organizationId: string,
  assessmentId: string,
  evidenceRequestId: string,
  artifactId: string,
  request: LinkArtifactEvidenceRequestRequest,
) {
  const response =
    await apiClient.post<
      ArtifactEvidenceRequestRecord
    >(
      `${artifactEvidenceRequestRoute(
        organizationId,
        assessmentId,
        evidenceRequestId,
      )}/artifacts/${artifactId}`,
      request,
    )

  return response.data
}