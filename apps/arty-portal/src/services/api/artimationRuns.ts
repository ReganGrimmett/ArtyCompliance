import { apiClient } from './client'
import type { ArtimationAutomation, ArtimationPage } from './artimationWorkspace'
export type ArtimationRun = { id: string; executionBindingId: string; executionId: string; correlationId: string; targetOrganizationId: string; assessmentId: string | null; originArtifactId?: string | null; idempotencyKey: string; runnerType: string; cloudEnvironment: string; state: string; maxAttempts: number; attemptCount: number; retryBaseDelaySeconds: number; timeoutSeconds: number; nextAttemptAtUtc: string | null; cancellationRequested: boolean; createdAtUtc: string; queuedAtUtc: string; startedAtUtc: string | null; completedAtUtc: string | null; concurrencyToken: string }
export type RunAdmission = { admissionId: string; job: ArtimationRun; wasReplay: boolean }
export type ManualRunBody = { artifactDefinitionId: string; artifactDefinitionVersionId: string; connectionId: string; connectionVersionId: string; assessmentId: string | null; idempotencyKey: string; initialVariablesJson: string }
export type RunContinuationBody = { expectedConcurrencyToken: string; idempotencyKey: string }
export type RunEvidence = { targetOrganizationId: string; jobId: string; assessmentId: string | null; originArtifactId?: string | null; materializationId: string; state: string; outputCount: number; completedOutputCount: number; completedAtUtc: string | null; outputs: { outputId: string; outputKey: string; kind: string; isPrimary?: boolean; artifactId: string; artifactVersionId: string | null; completedAtUtc: string | null }[] }
const root = (target: string) => `/api/organizations/${encodeURIComponent(target)}/artimation`
function run(value: ArtimationRun, target: string, id?: string) {
  if (!value || value.targetOrganizationId !== target || !value.id || !value.executionId || !value.concurrencyToken || id && value.id !== id) throw new Error('Unexpected run identity.'); return value
}
export async function readRuns(target: string, signal: AbortSignal, skip = 0, state = '', runnerType = '') {
  const { data } = await apiClient.get<ArtimationPage<ArtimationRun>>(`${root(target)}/runs`, { signal, params: { skip, take: 25, state: state || undefined, runnerType: runnerType || undefined } })
  if (!Array.isArray(data.items) || !Number.isInteger(data.totalCount) || data.totalCount < 0) throw new Error('Unexpected run page.'); data.items.forEach(item => run(item, target)); return data
}
export async function readRun(target: string, id: string, signal: AbortSignal) {
  const { data } = await apiClient.get<ArtimationRun>(`${root(target)}/jobs/${encodeURIComponent(id)}`, { signal }); return run(data, target, id)
}
function admission(value: RunAdmission, target: string, key: string, assessment: string | null) {
  run(value.job, target); if (!value.admissionId || value.job.idempotencyKey !== key || value.job.assessmentId !== assessment) throw new Error('Unexpected admission receipt.'); return value
}
export async function admitRun(target: string, body: ManualRunBody, signal: AbortSignal) {
  const { data } = await apiClient.post<RunAdmission>(`${root(target)}/jobs/manual`, body, { signal }); return admission(data, target, body.idempotencyKey, body.assessmentId)
}
export async function continueRun(target: string, parent: ArtimationRun, operation: 'retry' | 'rerun', body: RunContinuationBody, signal: AbortSignal) {
  run(parent, target)
  const { data } = await apiClient.post<RunAdmission>(`${root(target)}/jobs/${encodeURIComponent(parent.id)}/${operation}`, body, { signal }); admission(data, target, body.idempotencyKey, parent.assessmentId)
  if (data.job.id === parent.id || data.job.executionId === parent.executionId) throw new Error('Unexpected continuation identity.'); return data
}
export async function cancelRun(target: string, id: string, token: string, signal: AbortSignal) {
  const { data } = await apiClient.post<ArtimationRun>(`${root(target)}/jobs/${encodeURIComponent(id)}/cancel`, { expectedConcurrencyToken: token }, { signal }); return run(data, target, id)
}
export async function readRunEvidence(target: string, id: string, signal: AbortSignal, expected?: { assessmentId: string | null; originArtifactId?: string | null }) {
  const { data } = await apiClient.get<RunEvidence | null>(`${root(target)}/evidence/jobs/${encodeURIComponent(id)}`, { signal })
  if (data === null) return null
  if (!data || data.targetOrganizationId !== target || data.jobId !== id || !data.materializationId || !Array.isArray(data.outputs) ||
    !Number.isInteger(data.outputCount) || data.outputCount < 0 || data.outputCount !== data.outputs.length ||
    !Number.isInteger(data.completedOutputCount) || data.completedOutputCount < 0 || data.completedOutputCount > data.outputCount ||
    !['Preparing', 'Uploading', 'Quarantined'].includes(data.state) ||
    data.originArtifactId && data.outputs.filter(output => output.isPrimary).length !== 1 ||
    !data.assessmentId && !data.originArtifactId || data.outputs.some(output => !output.outputId || !output.artifactId ||
      data.originArtifactId && output.isPrimary && output.artifactId !== data.originArtifactId)) throw new Error('Unexpected evidence identity.')
  if (expected && (data.assessmentId !== expected.assessmentId || expected.originArtifactId && data.originArtifactId !== expected.originArtifactId)) throw new Error('Unexpected evidence scope.')
  return data
}
export async function readExecutionAutomation(target: string, id: string, version: string, signal: AbortSignal) {
  const { data } = await apiClient.get<ArtimationAutomation>(`${root(target)}/automations/${encodeURIComponent(id)}/versions/${encodeURIComponent(version)}`, { signal })
  if (data.artifactDefinitionId !== id || data.artifactDefinitionVersionId !== version || !data.recipeVersionId || !data.artifactFingerprint) throw new Error('Unexpected automation version.'); return data
}