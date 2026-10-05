import { apiClient } from './client'
import type { RunAdmission } from './artimationRuns'
export type CollectionChoice = { artifactId: string; name: string; collectionMethod: string; available: boolean; unavailableReason: string | null }
export type CollectionChoices = { targetOrganizationId: string; assessmentId: string; items: CollectionChoice[] }
export type CollectionRequest = { idempotencyKey: string; artifactIds: string[] }
export type CollectionResult = { targetOrganizationId: string; assessmentId: string; items: { artifactId: string; admission: RunAdmission | null; failureCode: string | null }[] }
export type CollectionConnection = { targetOrganizationId: string; artifactId: string; concurrencyToken: string; connectionId: string | null; connectionName: string | null }
const root = (target: string, assessment: string) => `/api/organizations/${encodeURIComponent(target)}/assessments/${encodeURIComponent(assessment)}/artimation-collection`
export async function readAssessmentCollection(target: string, assessment: string, signal: AbortSignal) {
 const { data } = await apiClient.get<CollectionChoices>(root(target, assessment), { signal })
 if (data.targetOrganizationId !== target || data.assessmentId !== assessment || !Array.isArray(data.items) ||
     data.items.some(x => !x.artifactId || !x.name || typeof x.available !== 'boolean') || new Set(data.items.map(x => x.artifactId)).size !== data.items.length) throw new Error('Unexpected collection scope.')
 return data
}
export async function collectAssessmentArtifacts(target: string, assessment: string, body: CollectionRequest, signal: AbortSignal) {
 const { data } = await apiClient.post<CollectionResult>(root(target, assessment), body, { signal })
 if (data.targetOrganizationId !== target || data.assessmentId !== assessment || !Array.isArray(data.items) ||
     data.items.length !== body.artifactIds.length || new Set(data.items.map(x => x.artifactId)).size !== body.artifactIds.length ||
     data.items.some(x => !body.artifactIds.includes(x.artifactId) || Boolean(x.admission) === Boolean(x.failureCode) ||
       x.admission && (!x.admission.admissionId || x.admission.job.targetOrganizationId !== target || x.admission.job.assessmentId !== assessment || !x.admission.job.id || !x.admission.job.executionId))) throw new Error('Unexpected collection receipt.')
 return data
}
const connectionRoot = (target: string, artifact: string) => `/api/organizations/${encodeURIComponent(target)}/artifacts/library/${encodeURIComponent(artifact)}/automation-ui/collection-connection`
function checkedConnection(data: CollectionConnection, target: string, artifact: string) {
 if (data.targetOrganizationId !== target || data.artifactId !== artifact || !data.concurrencyToken) throw new Error('Unexpected collection Connection scope.')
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
 const { data } = await apiClient.get<{ targetOrganizationId: string; item: CollectionChoice }>(artifactRoot(target, artifact), { signal })
 if (data.targetOrganizationId !== target || data.item?.artifactId !== artifact || !data.item.name || typeof data.item.available !== 'boolean') throw new Error('Unexpected Artifact collection scope.')
 return data.item
}
export async function collectConfiguredArtifact(target: string, artifact: string, idempotencyKey: string, signal: AbortSignal) {
 const { data } = await apiClient.post<RunAdmission>(artifactRoot(target, artifact), { idempotencyKey }, { signal })
 if (!data.admissionId || data.job?.targetOrganizationId !== target || data.job.assessmentId !== null || !data.job.id || !data.job.executionId) throw new Error('Unexpected Artifact collection receipt.')
 return data
}