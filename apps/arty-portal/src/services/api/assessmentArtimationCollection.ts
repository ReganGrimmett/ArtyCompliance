import { apiClient } from './client'
import type { RunAdmission } from './artimationRuns'
export type AssessmentCollectionEvidence = { artifactVersionId: string; versionNumber: number; storageState: string; fileName: string; contentType: string; collectedAtUtc: string; downloadAvailable: boolean; downloadUnavailableReason: string | null }
export type CollectionChoice = { artifactId: string; name: string; collectionMethod: string; available: boolean; unavailableReason: string | null; latestEvidence: AssessmentCollectionEvidence | null }
export type CollectionChoices = { targetOrganizationId: string; assessmentId: string; items: CollectionChoice[] }
export type AssessmentEvidenceStatusChoice = { artifactId: string; latestEvidence: AssessmentCollectionEvidence | null }
export type AssessmentEvidenceStatuses = { targetOrganizationId: string; assessmentId: string; items: AssessmentEvidenceStatusChoice[] }
export type ArtifactCollectionAssessmentChoice = { assessmentId: string; name: string; status: string; available: boolean; unavailableReason: string | null }
export type ArtifactCollectionReadiness = { targetOrganizationId: string; item: CollectionChoice; assessments: ArtifactCollectionAssessmentChoice[] }
export type CollectionRequest = { idempotencyKey: string; artifactIds: string[] }
export type CollectionResult = { targetOrganizationId: string; assessmentId: string; items: { artifactId: string; admission: RunAdmission | null; failureCode: string | null }[]; collectionSessionId: string | null; authenticationReuseEnabled: boolean; sessionExpiresAtUtc: string | null }
export type CollectionConnection = { targetOrganizationId: string; artifactId: string; concurrencyToken: string; connectionId: string | null; connectionName: string | null }
const root = (target: string, assessment: string) => `/api/organizations/${encodeURIComponent(target)}/assessments/${encodeURIComponent(assessment)}/artimation-collection`
const validEvidence = (value: AssessmentCollectionEvidence | null) => value === null || Boolean(value.artifactVersionId && Number.isInteger(value.versionNumber) && value.versionNumber > 0 && value.storageState && value.fileName && value.contentType && value.collectedAtUtc && typeof value.downloadAvailable === 'boolean' && (value.downloadUnavailableReason === null || typeof value.downloadUnavailableReason === 'string'))
export async function readAssessmentCollection(target: string, assessment: string, signal: AbortSignal) {
 const { data } = await apiClient.get<CollectionChoices>(root(target, assessment), { signal })
 if (data.targetOrganizationId !== target || data.assessmentId !== assessment || !Array.isArray(data.items) ||
     data.items.some(x => !x.artifactId || !x.name || typeof x.available !== 'boolean' || !validEvidence(x.latestEvidence)) || new Set(data.items.map(x => x.artifactId)).size !== data.items.length) throw new Error('Unexpected collection scope.')
 return data
}
export async function readAssessmentEvidenceStatuses(target: string, assessment: string, signal: AbortSignal) {
 const { data } = await apiClient.get<AssessmentEvidenceStatuses>(`${root(target, assessment)}/evidence-status`, { signal })
 if (data.targetOrganizationId !== target || data.assessmentId !== assessment || !Array.isArray(data.items) ||
     data.items.some(x => !x.artifactId || !validEvidence(x.latestEvidence)) || new Set(data.items.map(x => x.artifactId)).size !== data.items.length) throw new Error('Unexpected Assessment evidence status scope.')
 return data
}export async function collectAssessmentArtifacts(target: string, assessment: string, body: CollectionRequest, signal: AbortSignal) {
 const { data } = await apiClient.post<CollectionResult>(root(target, assessment), body, { signal })
 if (data.targetOrganizationId !== target || data.assessmentId !== assessment || !Array.isArray(data.items) ||
     data.items.length !== body.artifactIds.length || new Set(data.items.map(x => x.artifactId)).size !== body.artifactIds.length ||
     data.items.some(x => !body.artifactIds.includes(x.artifactId) || Boolean(x.admission) === Boolean(x.failureCode) ||
       x.admission && (!x.admission.admissionId || x.admission.job.targetOrganizationId !== target || x.admission.job.assessmentId !== assessment || !x.admission.job.id || !x.admission.job.executionId)) ||
     typeof data.authenticationReuseEnabled !== 'boolean' ||
     data.authenticationReuseEnabled && (!data.collectionSessionId || !data.sessionExpiresAtUtc)) throw new Error('Unexpected collection receipt.')
 return data
}
const connectionRoot = (target: string, artifact: string) => `/api/organizations/${encodeURIComponent(target)}/artifacts/library/${encodeURIComponent(artifact)}/automation-ui/collection-connection`
function checkedConnection(data: CollectionConnection, target: string, artifact: string) {
 if (data.targetOrganizationId !== target || data.artifactId !== artifact || !data.concurrencyToken) throw new Error('Unexpected Authentication Source scope.')
 return data
}
export async function readCollectionConnection(target: string, artifact: string, signal: AbortSignal) {
 const { data } = await apiClient.get<CollectionConnection>(connectionRoot(target, artifact), { signal }); return checkedConnection(data, target, artifact)
}
export async function saveCollectionConnection(target: string, artifact: string, expectedConcurrencyToken: string, connectionId: string, signal: AbortSignal) {
 const { data } = await apiClient.put<CollectionConnection>(connectionRoot(target, artifact), { expectedConcurrencyToken, connectionId }, { signal }); return checkedConnection(data, target, artifact)
}
const artifactRoot = (target: string, artifact: string) => `/api/organizations/${encodeURIComponent(target)}/artifacts/library/${encodeURIComponent(artifact)}/automation-ui/collect`
export async function readArtifactCollection(target: string, artifact: string, signal: AbortSignal) {
 const { data } = await apiClient.get<ArtifactCollectionReadiness>(artifactRoot(target, artifact), { signal })
 if (data.targetOrganizationId !== target || data.item?.artifactId !== artifact || !data.item.name || typeof data.item.available !== 'boolean' ||
     !validEvidence(data.item.latestEvidence) || !Array.isArray(data.assessments) || new Set(data.assessments.map(x => x.assessmentId)).size !== data.assessments.length ||
     data.assessments.some(x => !x.assessmentId || !x.name || !x.status || typeof x.available !== 'boolean')) throw new Error('Unexpected Artifact collection scope.')
 return data
}
export async function collectConfiguredArtifact(target: string, artifact: string, idempotencyKey: string, assessmentId: string | null, signal: AbortSignal) {
 const { data } = await apiClient.post<RunAdmission>(artifactRoot(target, artifact), { idempotencyKey, assessmentId }, { signal })
 if (!data.admissionId || data.job?.targetOrganizationId !== target || data.job.assessmentId !== assessmentId || !data.job.id || !data.job.executionId) throw new Error('Unexpected Artifact collection receipt.')
 return data
}