import { apiClient } from './client'

export type Artifact = {
  id: string
  assessmentId: string
  name: string
  description: string | null
  status: string
  currentVersionId: string | null
  currentFinalizedVersionId: string | null
  concurrencyToken: string
  isDeleted: boolean
  createdAtUtc: string
  updatedAtUtc: string | null
}

export type ArtifactVersion = {
  id: string
  artifactId: string
  versionNumber: number
  fileName: string
  storageObjectKey: string
  contentType: string
  fileSizeBytes: number
  sha256Hash: string
  notes: string | null
  createdBy: string | null
  createdAtUtc: string
}

export type ArtifactLifecycleVersion = {
  id: string
  versionNumber: number
  lifecycleState: string
  fileName: string
  contentType: string
  fileSizeBytes: number
  sha256Hash: string
  evidenceObservedAtUtc: string | null
  freshUntilUtc: string | null
  expiresAtUtc: string | null
  finalizedAtUtc: string | null
  finalizedByUserId: string | null
  replacesVersionId: string | null
  replacementReason: string | null
  freshnessState: string
}

export type ArtifactLifecycle = {
  id: string
  assessmentId: string
  name: string
  status: string
  isDeleted: boolean
  deletedAtUtc: string | null
  archivedFromStatus: string | null
  archiveReason: string | null
  restoredAtUtc: string | null
  currentVersionId: string | null
  currentFinalizedVersionId: string | null
  concurrencyToken: string
  currentVersion: ArtifactLifecycleVersion | null
  currentFinalizedVersion: ArtifactLifecycleVersion | null
}

export type ArtifactHistoryEvent = {
  id: string
  eventType?: string
  action?: string
  reason?: string | null
  occurredAtUtc: string
  [key: string]: unknown
}

function artifactBase(
  organizationId: string,
  assessmentId: string,
) {
  return `/api/organizations/${organizationId}/assessments/${assessmentId}/artifacts`
}

export async function listArtifacts(
  organizationId: string,
  assessmentId: string,
) {
  const response =
    await apiClient.get<Artifact[]>(
      artifactBase(
        organizationId,
        assessmentId,
      ),
    )

  return response.data
}

export async function createArtifact(
  organizationId: string,
  assessmentId: string,
  request: {
    name: string
    description: string | null
    status: string | null
  },
) {
  const response =
    await apiClient.post<Artifact>(
      artifactBase(
        organizationId,
        assessmentId,
      ),
      request,
    )

  return response.data
}

export async function listArtifactVersions(
  organizationId: string,
  assessmentId: string,
  artifactId: string,
) {
  const response =
    await apiClient.get<ArtifactVersion[]>(
      `${artifactBase(
        organizationId,
        assessmentId,
      )}/${artifactId}/versions`,
    )

  return response.data
}

export async function getArtifactLifecycle(
  organizationId: string,
  assessmentId: string,
  artifactId: string,
) {
  const response =
    await apiClient.get<ArtifactLifecycle>(
      `${artifactBase(
        organizationId,
        assessmentId,
      )}/${artifactId}/lifecycle`,
    )

  return response.data
}

export async function getArtifactHistory(
  organizationId: string,
  assessmentId: string,
  artifactId: string,
) {
  const response =
    await apiClient.get<ArtifactHistoryEvent[]>(
      `${artifactBase(
        organizationId,
        assessmentId,
      )}/${artifactId}/history`,
    )

  return response.data
}

async function transitionArtifact(
  organizationId: string,
  assessmentId: string,
  artifactId: string,
  action: string,
  expectedConcurrencyToken: string,
  reason: string | null,
) {
  const response =
    await apiClient.post(
      `${artifactBase(
        organizationId,
        assessmentId,
      )}/${artifactId}/${action}`,
      {
        expectedConcurrencyToken,
        reason,
      },
    )

  return response.data
}

export function reviewArtifact(
  organizationId: string,
  assessmentId: string,
  artifactId: string,
  expectedConcurrencyToken: string,
  reason: string | null,
) {
  return transitionArtifact(
    organizationId,
    assessmentId,
    artifactId,
    'review',
    expectedConcurrencyToken,
    reason,
  )
}

export function requestArtifactChanges(
  organizationId: string,
  assessmentId: string,
  artifactId: string,
  expectedConcurrencyToken: string,
  reason: string | null,
) {
  return transitionArtifact(
    organizationId,
    assessmentId,
    artifactId,
    'request-changes',
    expectedConcurrencyToken,
    reason,
  )
}

export function rejectArtifact(
  organizationId: string,
  assessmentId: string,
  artifactId: string,
  expectedConcurrencyToken: string,
  reason: string | null,
) {
  return transitionArtifact(
    organizationId,
    assessmentId,
    artifactId,
    'reject',
    expectedConcurrencyToken,
    reason,
  )
}

export function approveArtifact(
  organizationId: string,
  assessmentId: string,
  artifactId: string,
  expectedConcurrencyToken: string,
  reason: string | null,
) {
  return transitionArtifact(
    organizationId,
    assessmentId,
    artifactId,
    'approve',
    expectedConcurrencyToken,
    reason,
  )
}

export async function archiveArtifact(
  organizationId: string,
  assessmentId: string,
  artifactId: string,
  expectedConcurrencyToken: string,
  reason: string | null,
) {
  const response =
    await apiClient.post(
      `${artifactBase(
        organizationId,
        assessmentId,
      )}/${artifactId}/archive`,
      {
        expectedConcurrencyToken,
        reason,
      },
    )

  return response.data
}

export async function restoreArtifact(
  organizationId: string,
  assessmentId: string,
  artifactId: string,
  expectedConcurrencyToken: string,
) {
  const response =
    await apiClient.post(
      `${artifactBase(
        organizationId,
        assessmentId,
      )}/${artifactId}/restore`,
      {
        expectedConcurrencyToken,
      },
    )

  return response.data
}