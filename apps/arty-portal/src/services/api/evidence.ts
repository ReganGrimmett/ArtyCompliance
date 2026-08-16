import {
  apiClient,
} from './client'

export type EvidenceQaPolicy = {
  assessmentId: string
  assessmentOverride: boolean | null
  organizationDefault: boolean | null
  requireQaApproval: boolean
}

export type EvidenceRetention = {
  assessmentId: string
  artifactId: string
  artifactVersionId: string
  retainUntilUtc: string | null
  legalHold: boolean
  legalHoldReason: string | null
  legalHoldByUserId: string | null
  legalHoldAtUtc: string | null
  hasExplicitPolicy: boolean
  concurrencyToken: string | null
  updatedAtUtc: string | null
}

export type EvidenceDecision = {
  allowed: boolean
  code: string
  message?: string | null
  reason?: string | null
}

export type ArtifactQuarantineState = {
  artifactId: string
  artifactVersionId: string
  storageState: string
  malwareScanId: string | null
  attemptNumber: number | null
  scanStatus: string | null
  engineName: string | null
  engineVersion: string | null
  signatureVersion: string | null
  detectionName: string | null
  errorCode: string | null
  errorMessage: string | null
  scanStartedAtUtc: string | null
  scanCompletedAtUtc: string | null
}

export type EvidenceReuseLineage = {
  id?: string
  sourceAssessmentId?: string
  sourceArtifactId?: string
  sourceArtifactVersionId?: string
  targetAssessmentId?: string
  targetAssessmentArtifactRequirementId?: string
  targetArtifactId?: string
  targetArtifactVersionId?: string
  sourceFileNameSnapshot?: string
  sourceSha256Snapshot?: string
  createdAtUtc?: string
  [key: string]: unknown
}

export function assessmentEvidenceBase(
  organizationId: string,
  assessmentId: string,
) {
  return `/api/organizations/${organizationId}/assessments/${assessmentId}/evidence`
}

export function artifactLifecycleBase(
  organizationId: string,
  assessmentId: string,
  artifactId: string,
) {
  return `/api/organizations/${organizationId}/assessments/${assessmentId}/artifacts/${artifactId}`
}

export function artifactVersionEvidenceBase(
  organizationId: string,
  assessmentId: string,
  artifactId: string,
  versionId: string,
) {
  return `${artifactLifecycleBase(
    organizationId,
    assessmentId,
    artifactId,
  )}/versions/${versionId}/evidence`
}

export function artifactQuarantineBase(
  organizationId: string,
  assessmentId: string,
  artifactId: string,
  versionId: string,
) {
  return `${artifactLifecycleBase(
    organizationId,
    assessmentId,
    artifactId,
  )}/versions/${versionId}/quarantine`
}

export async function getAssessmentEvidenceQaPolicy(
  organizationId: string,
  assessmentId: string,
) {
  const response =
    await apiClient.get<
      EvidenceQaPolicy
    >(
      `${assessmentEvidenceBase(
        organizationId,
        assessmentId,
      )}/qa-policy`,
    )

  return response.data
}

export async function listEvidenceReuses(
  organizationId: string,
  assessmentId: string,
) {
  const response =
    await apiClient.get<
      EvidenceReuseLineage[]
    >(
      `${assessmentEvidenceBase(
        organizationId,
        assessmentId,
      )}/reuses`,
    )

  return response.data
}

export async function getEvidenceRetention(
  organizationId: string,
  assessmentId: string,
  artifactId: string,
  versionId: string,
) {
  const response =
    await apiClient.get<
      EvidenceRetention
    >(
      `${artifactVersionEvidenceBase(
        organizationId,
        assessmentId,
        artifactId,
        versionId,
      )}/retention`,
    )

  return response.data
}

export async function getEvidenceDownloadEligibility(
  organizationId: string,
  assessmentId: string,
  artifactId: string,
  versionId: string,
) {
  const response =
    await apiClient.get<
      EvidenceDecision
    >(
      `${artifactVersionEvidenceBase(
        organizationId,
        assessmentId,
        artifactId,
        versionId,
      )}/download-eligibility`,
    )

  return response.data
}

export async function getEvidenceExternalVisibility(
  organizationId: string,
  assessmentId: string,
  artifactId: string,
  versionId: string,
) {
  const response =
    await apiClient.get<
      EvidenceDecision
    >(
      `${artifactVersionEvidenceBase(
        organizationId,
        assessmentId,
        artifactId,
        versionId,
      )}/external-visibility`,
    )

  return response.data
}

export async function getEvidencePurgeEligibility(
  organizationId: string,
  assessmentId: string,
  artifactId: string,
  versionId: string,
) {
  const response =
    await apiClient.get<
      EvidenceDecision
    >(
      `${artifactVersionEvidenceBase(
        organizationId,
        assessmentId,
        artifactId,
        versionId,
      )}/purge-eligibility`,
    )

  return response.data
}

export async function getArtifactQuarantineState(
  organizationId: string,
  assessmentId: string,
  artifactId: string,
  versionId: string,
) {
  const response =
    await apiClient.get<
      ArtifactQuarantineState
    >(
      artifactQuarantineBase(
        organizationId,
        assessmentId,
        artifactId,
        versionId,
      ),
    )

  return response.data
}

export async function transitionEvidenceLifecycle(
  organizationId: string,
  assessmentId: string,
  artifactId: string,
  action:
    | 'review'
    | 'request-changes'
    | 'reject'
    | 'approve',
  expectedConcurrencyToken: string,
  reason: string | null,
) {
  const response =
    await apiClient.post(
      `${artifactLifecycleBase(
        organizationId,
        assessmentId,
        artifactId,
      )}/${action}`,
      {
        expectedConcurrencyToken,
        reason,
      },
    )

  return response.data
}

export async function finalizeEvidenceVersion(
  organizationId: string,
  assessmentId: string,
  artifactId: string,
  versionId: string,
  expectedConcurrencyToken: string,
) {
  const response =
    await apiClient.post(
      `${artifactLifecycleBase(
        organizationId,
        assessmentId,
        artifactId,
      )}/versions/${versionId}/finalize`,
      {
        expectedConcurrencyToken,
      },
    )

  return response.data
}
