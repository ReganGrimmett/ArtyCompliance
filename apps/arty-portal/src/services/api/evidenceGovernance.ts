import {
  apiClient,
} from './client'

import {
  assessmentEvidenceBase,
  artifactVersionEvidenceBase,
  type EvidenceRetention,
} from './evidence'

export type EvidenceDownloadAuthorization = {
  downloadUri: string
  expiresAtUtc: string
  requiredHeaders:
    Record<string, string>
  fileName: string
  contentType: string
  fileSizeBytes: number
  sha256Hash: string
}

export type EvidenceReuseCandidate = {
  targetAssessmentArtifactRequirementId:
    string
  targetDefinitionKey: string
  targetName: string
  artifactDefinitionVersionId: string
  sourceAssessmentId: string
  sourceAssessmentName: string
  sourceArtifactId: string
  sourceArtifactName: string
  sourceArtifactVersionId: string
  sourceVersionNumber: number
  sourceFileName: string
  sourceContentType: string
  sourceFileSizeBytes: number
  sourceSha256Hash: string
}

export type EvidenceReuseResult = {
  reuseLineageId: string
  sourceAssessmentId: string
  sourceArtifactId: string
  sourceArtifactVersionId: string
  targetAssessmentId: string
  targetAssessmentArtifactRequirementId:
    string
  targetArtifactId: string
  targetArtifactVersionId: string
  sha256Hash: string
  wasCreated: boolean
}

export async function
  authorizeEvidenceDownload(
    organizationId: string,
    assessmentId: string,
    artifactId: string,
    versionId: string,
    signal?: AbortSignal,
  ) {
  const response =
    await apiClient.post<
      EvidenceDownloadAuthorization
    >(
      `${artifactVersionEvidenceBase(
        organizationId,
        assessmentId,
        artifactId,
        versionId,
      )}/download-authorization`,
      undefined,
      { signal },
    )

  return response.data
}

export async function
  updateEvidenceRetention(
    organizationId: string,
    assessmentId: string,
    artifactId: string,
    versionId: string,
    retainUntilUtc: string | null,
    legalHold: boolean,
    legalHoldReason: string | null,
    expectedConcurrencyToken:
      string | null,
  ) {
  const response =
    await apiClient.put<
      EvidenceRetention
    >(
      `${artifactVersionEvidenceBase(
        organizationId,
        assessmentId,
        artifactId,
        versionId,
      )}/retention`,
      {
        retainUntilUtc,
        legalHold,
        legalHoldReason,
        expectedConcurrencyToken,
      },
    )

  return response.data
}

export async function
  listEvidenceReuseCandidates(
    organizationId: string,
    assessmentId: string,
  ) {
  const response =
    await apiClient.get<
      EvidenceReuseCandidate[]
    >(
      `${assessmentEvidenceBase(
        organizationId,
        assessmentId,
      )}/reuse-candidates`,
    )

  return response.data
}

export async function reuseEvidence(
  organizationId: string,
  assessmentId: string,
  candidate: EvidenceReuseCandidate,
) {
  const response =
    await apiClient.post<
      EvidenceReuseResult
    >(
      `${assessmentEvidenceBase(
        organizationId,
        assessmentId,
      )}/reuse`,
      {
        sourceAssessmentId:
          candidate.sourceAssessmentId,

        sourceArtifactId:
          candidate.sourceArtifactId,

        sourceArtifactVersionId:
          candidate.sourceArtifactVersionId,

        targetAssessmentArtifactRequirementId:
          candidate
            .targetAssessmentArtifactRequirementId,
      },
    )

  return response.data
}

export type EvidencePurgeResult = {
  assessmentId: string
  artifactId: string
  artifactVersionId: string
  storageState: string
  physicalObjectDeleteRequired: boolean
  storageProviderReportedDeleted: boolean
  wasAlreadyPurged: boolean
}

export async function purgeEvidence(
  organizationId: string,
  assessmentId: string,
  artifactId: string,
  versionId: string,
) {
  const response =
    await apiClient.post<
      EvidencePurgeResult
    >(
      `${artifactVersionEvidenceBase(
        organizationId,
        assessmentId,
        artifactId,
        versionId,
      )}/purge`,
    )

  return response.data
}
