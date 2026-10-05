import { apiClient } from './client'
import { authoringPath } from './artimationAuthoring'
import type { ArtimationPage } from './artimationWorkspace'
export type TestMode = 'Step' | 'Branch' | 'From' | 'Through' | 'Run'
export type RecipeTestPlan = { recipeId: string; draftConcurrencyToken: string; draftFingerprint: string; runnerType: string; serviceType: string
  scope: { mode: TestMode; nodeId: string | null; nodeIds: string[]; fingerprint: string; sourcePlanFingerprint: string; scopedPlanFingerprint: string } }
export type RecipeTestRun = { id: string; recipeId: string; targetOrganizationId: string; snapshotId: string; executionId: string; mode: TestMode; nodeId: string | null
  draftFingerprint: string; scopeFingerprint: string; state: string; createdAtUtc: string; startedAtUtc: string | null; completedAtUtc: string | null
  admittedNotAfterUtc: string; cancellationRequested: boolean; failureCode: string | null; completionFingerprint: string | null; concurrencyToken: string }
export type TestConnection = { id: string; targetOrganizationId: string; key: string; serviceType: string; status: string; currentPublishedVersionNumber: number | null }
export type TestConnectionVersion = { connectionId: string; connectionVersionId: string; targetOrganizationId: string; versionNumber: number; serviceType: string; cloudEnvironment: string; fingerprint: string }
const connectionPath = (target: string) => `/api/organizations/${encodeURIComponent(target)}/artimation/connections`
function requireRun(run: RecipeTestRun, target: string, recipe: string) {
  if (!run || run.targetOrganizationId !== target || run.recipeId !== recipe || !run.id || !run.snapshotId || !run.concurrencyToken) throw new Error('Unexpected Recipe test identity.')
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
  return run
}
export async function cancelRecipeTest(target: string, recipe: string, run: RecipeTestRun, signal: AbortSignal) {
  requireRun(run, target, recipe)
  const { data } = await apiClient.post<RecipeTestRun>(`${authoringPath(target, 'recipes', recipe)}/test-runs/${encodeURIComponent(run.id)}/cancel`, { expectedConcurrencyToken: run.concurrencyToken }, { signal })
  const cancelled = requireRun(data, target, recipe)
  if (cancelled.id !== run.id || cancelled.snapshotId !== run.snapshotId) throw new Error('Unexpected cancelled test identity.')
  return cancelled
}