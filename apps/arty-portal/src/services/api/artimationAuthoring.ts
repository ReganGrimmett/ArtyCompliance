import { apiClient } from './client'
import type { ArtimationPage } from './artimationWorkspace'
export type DefinitionState = { id: string; key: string; sourceType: string; ownerOrganizationId: string | null
  status: string; currentPublishedVersionNumber: number | null; draftBaseVersionNumber: number | null; concurrencyToken: string; hasDraft?: boolean }
export type RecipeDraft = { name: string; description: string | null; schemaVersion: number; runnerType: string
  serviceType: string; recipeJson: string; supportedCloudEnvironments: string[]; destinationHosts: string[] }
export type RecipeItem = { state: DefinitionState; name: string; description: string | null; runnerType: string | null; serviceType: string | null; createdAtUtc: string; updatedAtUtc: string | null }
export type RecipeDetail = { recipe: RecipeItem; draft: RecipeDraft | null }
export type RecipeVersion = { version: { artimationDefinitionId: string; artimationVersionId: string; versionNumber: number; fingerprint: string }; recipe: RecipeDraft; publishedAtUtc: string }
export type ScriptDraft = { name: string; description: string | null; runtimeEngine: string; content: string
  parameters: { name: string; valueType: string; required: boolean }[]
  outputs: { key: string; kind: string; isPrimary: boolean; fileName: string | null; contentType: string | null }[]
  requiredModules: { name: string; minimumVersion: string }[]; requiredRunnerCapabilities: string[] }
export type ScriptDetail = { state: DefinitionState; draft: { draft: ScriptDraft; concurrencyToken: string } | null }
export type ScriptVersion = { scriptVersionId: string; scriptDefinitionId: string; versionNumber: number; name: string; runtimeEngine: string; publicationFingerprint: string; publishedAtUtc: string }
export type ScriptValidation = { id: string; succeeded: boolean; diagnosticsJson: string; draftFingerprint: string }
export const authoringPath = (target: string, kind: 'recipes' | 'scripts', id?: string) =>
  `/api/organizations/${encodeURIComponent(target)}/artimation/${kind}${id ? `/${encodeURIComponent(id)}` : ''}`
export async function readRecipeList(target: string, signal: AbortSignal, skip = 0, query = '') {
  return (await apiClient.get<ArtimationPage<RecipeItem>>(authoringPath(target, 'recipes'), { signal, params: { skip, take: 25, query } })).data
}
export async function readScriptList(target: string, signal: AbortSignal, skip = 0, query = '') {
  return (await apiClient.get<ArtimationPage<DefinitionState>>(`${authoringPath(target, 'scripts')}/inventory`, { signal, params: { skip, take: 25, query } })).data
}
export async function readRecipeDetail(target: string, id: string, signal: AbortSignal) {
  const data = (await apiClient.get<RecipeDetail>(authoringPath(target, 'recipes', id), { signal })).data
  if (data.recipe.state.ownerOrganizationId !== target || data.recipe.state.id !== id) throw new Error('Unexpected Recipe owner or identity.')
  return data
}
export async function readScriptDetail(target: string, id: string, signal: AbortSignal): Promise<ScriptDetail> {
  const state = (await apiClient.get<DefinitionState>(authoringPath(target, 'scripts', id), { signal })).data
  if (state.ownerOrganizationId !== target || state.id !== id) throw new Error('Unexpected Script owner.')
  const draft = state.hasDraft ? (await apiClient.get<ScriptDetail['draft']>(`${authoringPath(target, 'scripts', id)}/draft`, { signal })).data : null
  return { state, draft }
}
export async function authoringWrite<T>(target: string, kind: 'recipes' | 'scripts', id: string | undefined,
  action: string, body: unknown, signal: AbortSignal, method: 'post' | 'put' = 'post'): Promise<T> {
  return (await apiClient[method]<T>(`${authoringPath(target, kind, id)}${action ? `/${action}` : ''}`, body, { signal })).data
}
export async function readRecipeVersions(target: string, id: string, signal: AbortSignal, skip = 0) {
  return (await apiClient.get<ArtimationPage<RecipeVersion>>(`${authoringPath(target, 'recipes', id)}/versions`, { signal, params: { skip, take: 25 } })).data
}
export async function readScriptVersions(target: string, id: string, signal: AbortSignal) {
  return (await apiClient.get<ScriptVersion[]>(`${authoringPath(target, 'scripts', id)}/versions`, { signal })).data
}
export async function readScriptSource(target: string, id: string, version: string, signal: AbortSignal) {
  return (await apiClient.get<{ version: ScriptVersion; content: string }>(`${authoringPath(target, 'scripts', id)}/versions/${encodeURIComponent(version)}/source`, { signal })).data
}
export type ScriptTestRun = { id: string; state: string; validationSnapshotId: string; targetOrganizationId: string
  testSnapshotId: string | null; concurrencyToken: string; failureCode: string | null }
export async function readScriptTestRuns(target: string, id: string, signal: AbortSignal) {
  return (await apiClient.get<ScriptTestRun[]>(`${authoringPath(target, 'scripts', id)}/test-runs`, { signal })).data
}
