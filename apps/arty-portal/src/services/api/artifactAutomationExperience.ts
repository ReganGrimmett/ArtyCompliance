import { apiClient } from './client'
export type ArtifactAutomationUiDraft = { recipeId: string | null; wizardStep: number }
export type ArtifactAutomationExperience = { targetOrganizationId: string; artifactId: string; concurrencyToken: string | null; draft: ArtifactAutomationUiDraft }
const path = (target: string, artifact: string) => `/api/organizations/${encodeURIComponent(target)}/artifacts/library/${encodeURIComponent(artifact)}/automation-ui`
function scoped(data: ArtifactAutomationExperience, target: string, artifact: string) {
  if (!data || data.targetOrganizationId !== target || data.artifactId !== artifact || !data.draft ||
    !Number.isInteger(data.draft.wizardStep) || data.draft.wizardStep < 0 || data.draft.wizardStep > 3) throw new Error('Unexpected Artifact automation checkpoint.')
  return data
}
export async function readArtifactAutomationExperience(target: string, artifact: string, signal: AbortSignal) {
  return scoped((await apiClient.get<ArtifactAutomationExperience>(path(target, artifact), { signal })).data, target, artifact)
}
export async function saveArtifactAutomationExperience(target: string, artifact: string, artifactToken: string,
  token: string | null, draft: ArtifactAutomationUiDraft, signal: AbortSignal) {
  return scoped((await apiClient.put<ArtifactAutomationExperience>(path(target, artifact),
    { expectedArtifactConcurrencyToken: artifactToken, expectedConcurrencyToken: token, draft }, { signal })).data, target, artifact)
}
export async function createArtifactRecipe(target: string, artifact: string, artifactToken: string, token: string | null, signal: AbortSignal) {
  return scoped((await apiClient.post<ArtifactAutomationExperience>(`${path(target, artifact)}/recipe`,
    { expectedArtifactConcurrencyToken: artifactToken, expectedConcurrencyToken: token }, { signal })).data, target, artifact)
}
export type ArtifactAutomationInventoryItem = { artifactId: string; artifactName: string; targetOrganizationId: string; recipeId: string | null; recipeVersionId: string | null; state: string; scheduleExpression: string | null }
export async function readArtifactAutomationInventory(target: string, signal: AbortSignal, skip = 0, query = '') {
  const { data } = await apiClient.get<{ items: ArtifactAutomationInventoryItem[]; totalCount: number; skip: number; take: number }>(
    `/api/organizations/${encodeURIComponent(target)}/artimation/artifact-automations`, { signal, params: { skip, take: 25, query } })
  if (!Array.isArray(data.items) || data.items.some(item => item.targetOrganizationId !== target || !item.artifactId) || !Number.isInteger(data.totalCount)) throw new Error('Unexpected Artifact automation inventory.')
  return data
}
export async function readArtifactAuthoringContexts(target: string, reference: string, kind: 'recipe' | 'automation', signal: AbortSignal) {
  const { data } = await apiClient.get<ArtifactAutomationInventoryItem[]>(`/api/organizations/${encodeURIComponent(target)}/artimation/artifact-context/${kind}/${encodeURIComponent(reference)}`, { signal })
  if (!Array.isArray(data) || data.some(item => item.targetOrganizationId !== target || !item.artifactId)) throw new Error('Unexpected Artifact authoring context.')
  return data
}
export type ArtifactAutomationPublicationReceipt = { checkpoint: ArtifactAutomationExperience; artifactConcurrencyToken: string;
  artifactDefinitionId: string; artifactDefinitionVersionId: string; recipeId: string; recipeVersionId: string }
export async function publishArtifactAutomationBinding(target: string, artifact: string, artifactToken: string,
  token: string, recipeId: string, recipeVersionId: string, signal: AbortSignal) {
  const { data } = await apiClient.post<ArtifactAutomationPublicationReceipt>(`${path(target, artifact)}/publish`,
    { expectedArtifactConcurrencyToken: artifactToken, expectedConcurrencyToken: token, recipeVersionId }, { signal })
  scoped(data.checkpoint, target, artifact)
  if (data.recipeId !== recipeId || data.recipeVersionId !== recipeVersionId || data.checkpoint.draft.recipeId !== recipeId ||
    !data.artifactConcurrencyToken || !data.artifactDefinitionId || !data.artifactDefinitionVersionId) throw new Error('Unexpected Artifact automation publication receipt.')
  return data
}
export type ArtifactAutomationRun = { id: string; executionId: string; state: string; runnerType: string; attemptCount: number;
  queuedAtUtc: string; startedAtUtc: string | null; completedAtUtc: string | null; cancellationRequested: boolean;
  artifactDefinitionVersionId: string; recipeVersionId: string; connectionId: string; connectionVersionId: string;
  evidenceState: string | null; outputCount: number; completedOutputCount: number }
export type ArtifactAutomationRuntime = { targetOrganizationId: string; artifactId: string; activeRunCount: number;
  runs: { items: ArtifactAutomationRun[]; skip: number; take: number; totalCount: number } }
export async function readArtifactAutomationRuntime(target: string, artifact: string, signal: AbortSignal, skip = 0) {
  const { data } = await apiClient.get<ArtifactAutomationRuntime>(`${path(target, artifact)}/runtime`, { signal, params: { skip, take: 25 } })
  if (data?.targetOrganizationId !== target || data.artifactId !== artifact || !Number.isInteger(data.activeRunCount) || data.activeRunCount < 0 ||
    !data.runs || !Array.isArray(data.runs.items) || data.runs.skip !== skip || !Number.isInteger(data.runs.totalCount) || data.runs.totalCount < 0 ||
    data.runs.items.some(item => !item.id || !item.executionId || !item.artifactDefinitionVersionId || !item.recipeVersionId ||
      !item.connectionVersionId || !['Queued', 'Dispatching', 'Running', 'ReviewPending', 'Succeeded', 'Failed', 'Cancelled', 'TimedOut'].includes(item.state) ||
      !Number.isInteger(item.outputCount) || item.outputCount < 0 || !Number.isInteger(item.completedOutputCount) || item.completedOutputCount < 0 || item.completedOutputCount > item.outputCount))
    throw new Error('Unexpected Artifact automation runtime scope.')
  return data
}