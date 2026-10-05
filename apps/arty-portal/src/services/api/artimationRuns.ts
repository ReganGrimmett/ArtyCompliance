import { apiClient } from './client'
import type { ArtimationAutomation, ArtimationPage } from './artimationWorkspace'
export type ArtimationRun = { id: string; executionBindingId: string; executionId: string; correlationId: string; targetOrganizationId: string; assessmentId: string | null; originArtifactId?: string | null; operationalSummary?: RunSourceSummary | null; idempotencyKey: string; runnerType: string; cloudEnvironment: string; state: string; maxAttempts: number; attemptCount: number; retryBaseDelaySeconds: number; timeoutSeconds: number; nextAttemptAtUtc: string | null; cancellationRequested: boolean; createdAtUtc: string; queuedAtUtc: string; startedAtUtc: string | null; completedAtUtc: string | null; concurrencyToken: string }
export type RunAdmission = { admissionId: string; job: ArtimationRun; wasReplay: boolean }
export type ManualRunBody = { artifactDefinitionId: string; artifactDefinitionVersionId: string; connectionId: string; connectionVersionId: string; assessmentId: string | null; idempotencyKey: string; initialVariablesJson: string }
export type RunContinuationBody = { expectedConcurrencyToken: string; idempotencyKey: string }
export type RunEvidence = { targetOrganizationId: string; jobId: string; assessmentId: string | null; originArtifactId?: string | null; materializationId: string; state: string; outputCount: number; completedOutputCount: number; completedAtUtc: string | null; outputs: { outputId: string; outputKey: string; kind: string; isPrimary?: boolean; artifactId: string; artifactVersionId: string | null; completedAtUtc: string | null }[] }
const root = (target: string) => `/api/organizations/${encodeURIComponent(target)}/artimation`
function run(value: ArtimationRun, target: string, id?: string) {
  if (!value || value.targetOrganizationId !== target || !value.id || !value.executionId || !value.concurrencyToken || id && value.id !== id || value.operationalSummary && !validSummary(value.operationalSummary)) throw new Error('Unexpected run identity.'); return value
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
export type RunSourceSummary = { originArtifactId: string | null; artifactName: string | null; artifactDefinitionId: string; artifactDefinitionVersionId: string; recipeId: string; recipeVersionId: string; recipeName: string | null; recipeVersionNumber: number | null; runnerInstanceId: string | null; nodeCount: number; runningNodeCount: number; settledNodeCount: number; evidenceState: string | null; outputCount: number | null; completedOutputCount: number | null }
export type RunNodeObservation = { id: string; nodeId: string; nodeType: string; state: string; executionCount: number; retryCount: number; iterationCount: number; lastAttemptId: string | null; failureCode: string | null; updatedAtUtc: string; microsoftAuthenticationActive?: boolean }
export type RunAttemptObservation = { id: string; attemptNumber: number; state: string; runnerInstanceId: string; applicationVersion: string; leaseAcquiredAtUtc: string; leaseExpiresAtUtc: string; lastHeartbeatAtUtc: string | null; startedAtUtc: string | null; completedAtUtc: string | null; retryable: boolean; failureCode: string | null }
export type RunTransitionObservation = { id: string; sequenceNumber: number; fromState: string | null; toState: string; reasonCode: string; attemptId: string | null; userId: string | null; runnerInstanceId: string | null; occurredAtUtc: string }
export type RunOperationalState = { targetOrganizationId: string; jobId: string; asOfUtc: string; state: string; summary: RunSourceSummary; nodes: ArtimationPage<RunNodeObservation>; attempts: ArtimationPage<RunAttemptObservation>; provenance: { actorOrganizationId: string; targetOrganizationId: string; requestedByUserId: string | null; accessPath: string; accessGrantId: string | null } | null; transitions: ArtimationPage<RunTransitionObservation> | null }
const nonnegative = (value: unknown) => typeof value === 'number' && Number.isInteger(value) && value >= 0
function validSummary(value: RunSourceSummary) {
  return value && value.artifactDefinitionId && value.artifactDefinitionVersionId && value.recipeId && value.recipeVersionId &&
    [value.nodeCount, value.runningNodeCount, value.settledNodeCount].every(nonnegative) && value.runningNodeCount + value.settledNodeCount <= value.nodeCount &&
    (value.recipeVersionNumber === null || Number.isInteger(value.recipeVersionNumber) && value.recipeVersionNumber > 0) &&
    (value.outputCount === null && value.completedOutputCount === null || nonnegative(value.outputCount) && nonnegative(value.completedOutputCount) && value.completedOutputCount! <= value.outputCount!)
}
export async function readRunOperationalState(target: string, id: string, signal: AbortSignal, nodeSkip = 0, attemptSkip = 0, transitionSkip = 0) {
  const { data } = await apiClient.get<RunOperationalState>(`${root(target)}/runs/${encodeURIComponent(id)}/operational-state`, { signal, params: { nodeSkip, attemptSkip, transitionSkip } })
  const validPage = (value: ArtimationPage<unknown> | null, skip: number, take: number) => value && value.skip === skip && value.take === take && Number.isInteger(value.totalCount) && value.totalCount >= 0 && Array.isArray(value.items) && value.items.length <= take
  if (!data || data.targetOrganizationId !== target || data.jobId !== id || !Number.isFinite(Date.parse(data.asOfUtc)) || !validSummary(data.summary) ||
    !validPage(data.nodes, nodeSkip, 100) || !validPage(data.attempts, attemptSkip, 25) || data.transitions && !validPage(data.transitions, transitionSkip, 25) ||
    data.provenance && data.provenance.targetOrganizationId !== target ||
    [data.summary.nodeCount, data.summary.runningNodeCount, data.summary.settledNodeCount].some(value => !Number.isInteger(value) || value < 0) ||
    data.summary.runningNodeCount + data.summary.settledNodeCount > data.summary.nodeCount ||
    data.nodes.items.some(item => item.microsoftAuthenticationActive !== undefined && typeof item.microsoftAuthenticationActive !== 'boolean' || !item.id || !item.nodeId || !['Pending', 'Ready', 'Running', 'WaitingRetry', 'WaitingJoin', 'Succeeded', 'Failed', 'Skipped', 'Cancelled'].includes(item.state)) ||
    data.attempts.items.some(item => !item.id || !item.runnerInstanceId || !Number.isInteger(item.attemptNumber) || item.attemptNumber < 1)) throw new Error('Unexpected run operational observation.')
  return data
}