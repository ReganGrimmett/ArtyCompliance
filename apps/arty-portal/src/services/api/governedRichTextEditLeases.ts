import {
  isAxiosError,
} from 'axios'

import {
  apiClient,
} from './client'

export type GovernedRichTextEditLeaseResourceType =
  | 'ArtifactNarrative'
  | 'AssessmentObjectiveNarrative'

export type GovernedRichTextEditLeaseReleaseReason =
  | 'ClientRelease'
  | 'Navigation'
  | 'Expired'
  | 'ConflictRecovery'

export type GovernedRichTextEditLease = {
  leaseId: string
  resourceType:
    GovernedRichTextEditLeaseResourceType
  resourceId: string
  assessmentId: string | null
  leaseToken: string | null
  holderUserId: string
  actorOrganizationId: string | null
  accessPath: string
  designation: string | null
  acquiredAtUtc: string
  lastHeartbeatAtUtc: string
  expiresAtUtc: string
  releasedAtUtc: string | null
  releaseReason: string | null
  isActive: boolean
  isOwnedByCurrentClient: boolean
}

export type AcquireGovernedRichTextEditLeaseRequest = {
  clientInstanceId: string
  assessmentId?: string | null
}

export type GovernedRichTextEditLeaseHeartbeatRequest = {
  leaseToken: string
  clientInstanceId: string
  assessmentId?: string | null
}

export type ReleaseGovernedRichTextEditLeaseRequest = {
  leaseToken: string
  clientInstanceId: string
  assessmentId?: string | null
  reason?:
    GovernedRichTextEditLeaseReleaseReason |
    null
}

export type GovernedRichTextEditLeaseError = {
  status: number | null
  code: string | null
  message: string
  lease:
    GovernedRichTextEditLease | null
}

function editLeaseBase(
  organizationId: string,
  resourceType:
    GovernedRichTextEditLeaseResourceType,
  resourceId: string,
) {
  return (
    `/api/organizations/${encodeURIComponent(
      organizationId,
    )}/rich-text/edit-leases/${encodeURIComponent(
      resourceType,
    )}/${encodeURIComponent(
      resourceId,
    )}`
  )
}

export async function getGovernedRichTextEditLease(
  organizationId: string,
  resourceType:
    GovernedRichTextEditLeaseResourceType,
  resourceId: string,
  clientInstanceId: string,
  assessmentId?: string | null,
  signal?: AbortSignal,
) {
  const response =
    await apiClient.get<
      GovernedRichTextEditLease | null
    >(
      editLeaseBase(
        organizationId,
        resourceType,
        resourceId,
      ),
      {
        params: {
          clientInstanceId,
          ...(assessmentId
            ? {
                assessmentId,
              }
            : {}),
        },
        signal,
      },
    )

  return response.data
}

export async function acquireGovernedRichTextEditLease(
  organizationId: string,
  resourceType:
    GovernedRichTextEditLeaseResourceType,
  resourceId: string,
  request:
    AcquireGovernedRichTextEditLeaseRequest,
  signal?: AbortSignal,
) {
  const response =
    await apiClient.post<
      GovernedRichTextEditLease
    >(
      `${editLeaseBase(
        organizationId,
        resourceType,
        resourceId,
      )}/acquire`,
      request,
      {
        signal,
      },
    )

  return response.data
}

export async function heartbeatGovernedRichTextEditLease(
  organizationId: string,
  resourceType:
    GovernedRichTextEditLeaseResourceType,
  resourceId: string,
  request:
    GovernedRichTextEditLeaseHeartbeatRequest,
  signal?: AbortSignal,
) {
  const response =
    await apiClient.post<
      GovernedRichTextEditLease
    >(
      `${editLeaseBase(
        organizationId,
        resourceType,
        resourceId,
      )}/heartbeat`,
      request,
      {
        signal,
      },
    )

  return response.data
}

export async function releaseGovernedRichTextEditLease(
  organizationId: string,
  resourceType:
    GovernedRichTextEditLeaseResourceType,
  resourceId: string,
  request:
    ReleaseGovernedRichTextEditLeaseRequest,
  signal?: AbortSignal,
) {
  const response =
    await apiClient.post<
      GovernedRichTextEditLease
    >(
      `${editLeaseBase(
        organizationId,
        resourceType,
        resourceId,
      )}/release`,
      request,
      {
        signal,
      },
    )

  return response.data
}

function isLease(
  value: unknown,
): value is
  GovernedRichTextEditLease {
  if (
    !value ||
    typeof value !==
      'object'
  ) {
    return false
  }

  const candidate =
    value as
      Record<string, unknown>

  return (
    typeof candidate.leaseId ===
      'string' &&
    typeof candidate.resourceType ===
      'string' &&
    typeof candidate.resourceId ===
      'string' &&
    typeof candidate.holderUserId ===
      'string' &&
    typeof candidate.expiresAtUtc ===
      'string' &&
    typeof candidate.isActive ===
      'boolean' &&
    typeof candidate.isOwnedByCurrentClient ===
      'boolean'
  )
}

export function governedRichTextEditLeaseError(
  error: unknown,
): GovernedRichTextEditLeaseError {
  if (
    !isAxiosError(
      error,
    )
  ) {
    return {
      status:
        null,
      code:
        null,
      message:
        error instanceof Error &&
        error.message
          ? error.message
          : 'Governed rich-text editing lease request failed.',
      lease:
        null,
    }
  }

  const data =
    error.response
      ?.data

  let code:
    string | null =
      null

  let message =
    error.message ||
    'Governed rich-text editing lease request failed.'

  let lease:
    GovernedRichTextEditLease | null =
      null

  if (
    data &&
    typeof data ===
      'object'
  ) {
    const candidate =
      data as
        Record<string, unknown>

    if (
      typeof candidate.code ===
        'string'
    ) {
      code =
        candidate.code
    }

    if (
      typeof candidate.error ===
        'string' &&
      candidate.error.trim()
    ) {
      message =
        candidate.error
    }

    if (
      isLease(
        candidate.lease,
      )
    ) {
      lease =
        candidate.lease
    }
  }

  return {
    status:
      error.response
        ?.status ??
      null,
    code,
    message,
    lease,
  }
}
