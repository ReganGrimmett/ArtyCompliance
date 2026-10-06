import { sha256Hex } from '../../features/artifacts/services/organizationArtifactRichTextImageUpload'
import { apiClient } from './client'
import { authoringPath } from './artimationAuthoring'
import type { ArtimationPage } from './artimationWorkspace'
export type TestMode = 'Step' | 'Branch' | 'From' | 'Through' | 'Run'
export type RecipeTestPlan = { recipeId: string; draftConcurrencyToken: string; draftFingerprint: string; runnerType: string; serviceType: string
  scope: { mode: TestMode; nodeId: string | null; nodeIds: string[]; fingerprint: string; sourcePlanFingerprint: string; scopedPlanFingerprint: string } }
export type RecipeTestRun = { id: string; recipeId: string; targetOrganizationId: string; snapshotId: string; executionId: string; mode: TestMode; nodeId: string | null
  draftFingerprint: string; scopeFingerprint: string; state: string; createdAtUtc: string; startedAtUtc: string | null; completedAtUtc: string | null
  admittedNotAfterUtc: string; cancellationRequested: boolean; failureCode: string | null; failedNodeId: string | null; failedActionType: string | null
  failedActionVersion: number | null; failedActionCode: string | null; completionFingerprint: string | null; concurrencyToken: string; outputs?: RecipeTestOutput[] | null; progress?: { admittedActions: number; completedActions: number; activeSteps: { nodeId: string; actionType: string; actionVersion: number; startedAtUtc: string }[] } | null }
export type TestConnection = { id: string; targetOrganizationId: string; key: string; serviceType: string; status: string; currentPublishedVersionNumber: number | null }
export type TestConnectionVersion = { connectionId: string; connectionVersionId: string; targetOrganizationId: string; versionNumber: number; serviceType: string; cloudEnvironment: string; fingerprint: string }
const connectionPath = (target: string) => `/api/organizations/${encodeURIComponent(target)}/artimation/connections`
function requireRun(run: RecipeTestRun, target: string, recipe: string) {
  if (!run || run.targetOrganizationId !== target || run.recipeId !== recipe || !run.id || !run.snapshotId || !run.concurrencyToken) throw new Error('Unexpected Recipe test identity.')
  run.outputs?.forEach(output => requireTestOutput(output, target, recipe, run.id))
  return run
}
export async function readTestConnections(target: string, signal: AbortSignal, skip = 0, query = '', serviceType = '') {
  const { data } = await apiClient.get<ArtimationPage<TestConnection>>(connectionPath(target), { signal, params: { skip, take: 25, query, status: 'Active', serviceType: serviceType || undefined } })
  if (!Array.isArray(data.items) || data.items.some(item => item.targetOrganizationId !== target)) throw new Error('Unexpected Connection owner.')
  return data
}
export async function readTestConnectionVersions(target: string, id: string, signal: AbortSignal, skip = 0) {
  const { data } = await apiClient.get<ArtimationPage<TestConnectionVersion> & { connectionId: string }>(`${connectionPath(target)}/${encodeURIComponent(id)}/versions`, { signal, params: { skip, take: 25 } })
  if (data.connectionId !== id || !Array.isArray(data.items) || data.items.some(item => item.targetOrganizationId !== target || item.connectionId !== id)) throw new Error('Unexpected Connection version identity.')
  return data
}
export async function prepareRecipeTest(target: string, recipe: string, token: string, mode: TestMode, nodeId: string | null, signal: AbortSignal) {
  const { data } = await apiClient.post<RecipeTestPlan>(`${authoringPath(target, 'recipes', recipe)}/test-plans`, { expectedConcurrencyToken: token, mode, nodeId }, { signal })
  if (data.recipeId !== recipe || data.draftConcurrencyToken !== token || data.scope.mode !== mode || data.scope.nodeId !== nodeId || !Array.isArray(data.scope.nodeIds)) throw new Error('Unexpected saved Recipe test scope.')
  return data
}
export async function readRecipeTests(target: string, recipe: string, signal: AbortSignal) {
  const { data } = await apiClient.get<RecipeTestRun[]>(`${authoringPath(target, 'recipes', recipe)}/test-runs`, { signal, params: { take: 25 } })
  if (!Array.isArray(data)) throw new Error('Unexpected Recipe test response.')
  return data.map(run => requireRun(run, target, recipe))
}
export async function queueRecipeTest(target: string, recipe: string, body: { requestId: string; expectedConcurrencyToken: string; mode: TestMode; nodeId: string | null
  connectionId: string; connectionVersionId: string; initialVariables: Record<string, unknown>; timeoutSeconds: number }, signal: AbortSignal) {
  const { data } = await apiClient.post<RecipeTestRun>(`${authoringPath(target, 'recipes', recipe)}/test-runs`, body, { signal })
  const run = requireRun(data, target, recipe)
  if (run.mode !== body.mode || run.nodeId !== body.nodeId) throw new Error('Unexpected Recipe test scope.')
  run.outputs?.forEach(output => requireTestOutput(output, target, recipe, run.id))
  return run
}
export async function cancelRecipeTest(target: string, recipe: string, run: RecipeTestRun, signal: AbortSignal) {
  requireRun(run, target, recipe)
  const { data } = await apiClient.post<RecipeTestRun>(`${authoringPath(target, 'recipes', recipe)}/test-runs/${encodeURIComponent(run.id)}/cancel`, { expectedConcurrencyToken: run.concurrencyToken }, { signal })
  const cancelled = requireRun(data, target, recipe)
  if (cancelled.id !== run.id || cancelled.snapshotId !== run.snapshotId) throw new Error('Unexpected cancelled test identity.')
  return cancelled
}

export type RecipeTestOutput = { id: string; testRunId: string; targetOrganizationId: string; recipeId: string; invocationId: string
  nodeId: string; outputKey: string; fileName: string; contentType: string; bytes: number; sha256: string; capturedAtUtc: string; retainUntilUtc: string }
export function requireTestOutput(output: RecipeTestOutput, target: string, recipe: string, run: string) {
  if (!output || output.targetOrganizationId !== target || output.recipeId !== recipe || output.testRunId !== run || !output.id ||
    !Number.isSafeInteger(output.bytes) || output.bytes < 1 || output.bytes > 100 * 1024 * 1024 || !/^[a-f0-9]{64}$/.test(output.sha256) ||
    !output.fileName || (/[\\/]/.test(output.fileName) || Array.from(output.fileName).some(c => c.charCodeAt(0) < 32)) || output.fileName.length > 260 ||
    !['image/png','image/jpeg','application/pdf','application/octet-stream','text/plain','text/csv','application/json'].includes(output.contentType)) throw new Error('Unexpected test output identity or bounds.')
  return output
}
export async function downloadRecipeTestOutput(target: string, recipe: string, run: string, output: RecipeTestOutput, signal: AbortSignal) {
  requireTestOutput(output, target, recipe, run)
  const path = authoringPath(target, 'recipes', recipe) + '/test-runs/' + encodeURIComponent(run) + '/outputs/' + encodeURIComponent(output.id) + '/download'
  const { data: destination } = await apiClient.post<{ downloadUri: string; expiresAtUtc: string; requiredHeaders: Record<string, string> }>(path, {}, { signal })
  const url = new URL(destination.downloadUri)
  if ((url.protocol !== 'https:' && !(url.protocol === 'http:' && ['localhost','127.0.0.1','[::1]'].includes(url.hostname))) ||
    url.username || url.password || url.hash || !Number.isFinite(Date.parse(destination.expiresAtUtc)) ||
    Date.parse(destination.expiresAtUtc) <= Date.now() || !destination.requiredHeaders || Object.keys(destination.requiredHeaders).length > 32) throw new Error('Invalid test output authorization.')
  const headers = new Headers()
  for (const [name, value] of Object.entries(destination.requiredHeaders)) {
    if (['authorization','cookie','proxy-authorization','host','origin','referer','content-length','transfer-encoding','connection'].includes(name.trim().toLowerCase()) || name.length > 128 || value.length > 8192) throw new Error('Invalid storage header.')
    headers.set(name, value)
  }
  const response = await fetch(url, { signal, method: 'GET', headers, credentials: 'omit', redirect: 'error', cache: 'no-store' })
  if (!response.ok || !response.body) throw new Error('Test output download failed.')
  const reader = response.body.getReader(); const chunks: BlobPart[] = []; let bytes = 0
  try {
    while (true) {
      const part = await reader.read(); if (part.done) break
      bytes += part.value.byteLength
      if (bytes > output.bytes || signal.aborted) { await reader.cancel(); throw new Error('Test output exceeds its immutable bounds.') }
      chunks.push(new Uint8Array(part.value))
    }
  } finally { reader.releaseLock() }
  const blob = new Blob(chunks, { type: output.contentType })
  if (blob.size !== output.bytes || await sha256Hex(blob) !== output.sha256 || signal.aborted) throw new Error('Test output integrity check failed.')
  return blob
}
export async function queueArtifactRecipeTest(target: string, artifact: string, body: { requestId: string; expectedConcurrencyToken?: string; mode?: TestMode;
  nodeId?: string | null; initialVariables?: Record<string, unknown>; timeoutSeconds?: number }, signal: AbortSignal, recipe?: string) {
  const path = `/api/organizations/${encodeURIComponent(target)}/artifacts/library/${encodeURIComponent(artifact)}/automation-ui/test-runs`
  const { data } = await apiClient.post<RecipeTestRun>(path, body, { signal })
  const run = requireRun(data, target, recipe ?? data.recipeId)
  if (run.mode !== (body.mode ?? 'Run') || run.nodeId !== (body.nodeId ?? null)) throw new Error('Unexpected Artifact test scope.')
  return run
}
