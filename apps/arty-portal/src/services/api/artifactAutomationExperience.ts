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
export async function copyArtifactRecipeSteps(target: string, artifact: string, artifactToken: string,
  configurationToken: string, recipeToken: string, sourceRecipeId: string, sourceRecipeToken: string, signal: AbortSignal) {
  const { data } = await apiClient.post<{ id: string; concurrencyToken: string }>(`${path(target, artifact)}/recipe/copy-steps`, {
    expectedArtifactConcurrencyToken: artifactToken,
    expectedConfigurationConcurrencyToken: configurationToken,
    expectedRecipeConcurrencyToken: recipeToken,
    sourceRecipeId,
    expectedSourceConcurrencyToken: sourceRecipeToken,
  }, { signal })
  if (!data?.id || !data.concurrencyToken) throw new Error('Unexpected copied automation response.')
  return data
}
export type ArtifactAutomationInventoryItem = { artifactId: string; artifactName: string; targetOrganizationId: string; recipeId: string | null; recipeVersionId: string | null; state: string; scheduleExpression: string | null; recipeName?: string | null; recipeVersionNumber?: number | null; scheduleCount?: number; activeScheduleCount?: number; nextSchedule?: ArtifactAutomationRuntime['nextSchedule']; activeRunCount?: number | null; latestRun?: { id: string; state: string; runnerType: string; attemptCount: number; queuedAtUtc: string; startedAtUtc: string | null; completedAtUtc: string | null; cancellationRequested: boolean } | null; latestEvidence?: ArtifactAutomationEvidenceSnapshot | null; evidenceFreshnessState?: string | null }
export async function readArtifactAutomationInventory(target: string, signal: AbortSignal, skip = 0, query = '') {
  const { data } = await apiClient.get<{ items: ArtifactAutomationInventoryItem[]; totalCount: number; skip: number; take: number }>(
    `/api/organizations/${encodeURIComponent(target)}/artimation/artifact-automations`, { signal, params: { skip, take: 25, query } })
  if (!Array.isArray(data.items) || data.items.some(item => item.targetOrganizationId !== target || !item.artifactId) || !Number.isInteger(data.totalCount)) throw new Error('Unexpected Artifact automation inventory.')
  for (const item of data.items) {
    if (item.scheduleCount !== undefined && (!Number.isInteger(item.scheduleCount) || item.scheduleCount < 0) ||
      item.activeScheduleCount !== undefined && (!Number.isInteger(item.activeScheduleCount) || item.activeScheduleCount < 0 || item.scheduleCount === undefined || item.activeScheduleCount > item.scheduleCount) ||
      item.activeRunCount != null && (!Number.isInteger(item.activeRunCount) || item.activeRunCount < 0) ||
      item.recipeVersionNumber != null && (!Number.isInteger(item.recipeVersionNumber) || item.recipeVersionNumber < 1 || !item.recipeId || !item.recipeVersionId) ||
      item.nextSchedule && (!item.nextSchedule.scheduleId || !item.activeScheduleCount || !Number.isFinite(Date.parse(item.nextSchedule.scheduledForUtc))) ||
      item.latestRun && (!item.latestRun.id || !['Queued', 'Dispatching', 'Running', 'ReviewPending', 'Succeeded', 'Failed', 'Cancelled', 'TimedOut'].includes(item.latestRun.state) || !Number.isFinite(Date.parse(item.latestRun.queuedAtUtc))) ||
      item.latestEvidence && (item.latestEvidence.artifactId !== item.artifactId || !item.latestEvidence.artifactVersionId || !Number.isInteger(item.latestEvidence.versionNumber) || item.latestEvidence.versionNumber < 1 || !Number.isFinite(Date.parse(item.latestEvidence.collectedAtUtc))))
      throw new Error('Unexpected Artifact automation operational summary.')
  }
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
  token: string, recipeId: string, signal: AbortSignal) {
  const { data } = await apiClient.post<ArtifactAutomationPublicationReceipt>(`${path(target, artifact)}/publish`,
    { expectedArtifactConcurrencyToken: artifactToken, expectedConcurrencyToken: token }, { signal })
  scoped(data.checkpoint, target, artifact)
  if (data.recipeId !== recipeId || data.checkpoint.draft.recipeId !== recipeId || !data.recipeVersionId ||
    !data.artifactConcurrencyToken || !data.artifactDefinitionId || !data.artifactDefinitionVersionId) throw new Error('Unexpected Artifact automation publication receipt.')
  return data
}
export type ArtifactAutomationRun = { id: string; executionId: string; state: string; runnerType: string; attemptCount: number;
  queuedAtUtc: string; startedAtUtc: string | null; completedAtUtc: string | null; cancellationRequested: boolean;
  artifactDefinitionVersionId: string; recipeVersionId: string; connectionId: string; connectionVersionId: string;
  evidenceState: string | null; outputCount: number; completedOutputCount: number }
export type ArtifactAutomationEvidenceSnapshot = { artifactId: string; jobId: string; artifactVersionId: string; versionNumber: number; storageState: string; lifecycleState: string; collectedAtUtc: string; observedAtUtc: string | null; freshUntilUtc: string | null; expiresAtUtc: string | null }
export type ArtifactAutomationRuntime = { lastSuccessfulRun?: ArtifactAutomationRun | null; latestEvidence?: ArtifactAutomationEvidenceSnapshot | null; activeScheduleCount?: number; nextSchedule?: { scheduleId: string; name: string; scheduledForUtc: string; timeZoneId: string } | null; targetOrganizationId: string; artifactId: string; activeRunCount: number;
  runs: { items: ArtifactAutomationRun[]; skip: number; take: number; totalCount: number } }
export async function readArtifactAutomationRuntime(target: string, artifact: string, signal: AbortSignal, skip = 0) {
  const { data } = await apiClient.get<ArtifactAutomationRuntime>(`${path(target, artifact)}/runtime`, { signal, params: { skip, take: 25 } })
  if (data?.targetOrganizationId !== target || data.artifactId !== artifact || !Number.isInteger(data.activeRunCount) || data.activeRunCount < 0 ||
    !data.runs || !Array.isArray(data.runs.items) || data.runs.skip !== skip || !Number.isInteger(data.runs.totalCount) || data.runs.totalCount < 0 ||
    data.runs.items.some(item => !item.id || !item.executionId || !item.artifactDefinitionVersionId || !item.recipeVersionId ||
      !item.connectionVersionId || !['Queued', 'Dispatching', 'Running', 'ReviewPending', 'Succeeded', 'Failed', 'Cancelled', 'TimedOut'].includes(item.state) ||
      !Number.isInteger(item.outputCount) || item.outputCount < 0 || !Number.isInteger(item.completedOutputCount) || item.completedOutputCount < 0 || item.completedOutputCount > item.outputCount))
    throw new Error('Unexpected Artifact automation runtime scope.')
  if (data.activeScheduleCount !== undefined && (!Number.isInteger(data.activeScheduleCount) || data.activeScheduleCount < 0) ||
    data.lastSuccessfulRun && (data.lastSuccessfulRun.state !== 'Succeeded' || !data.lastSuccessfulRun.id || !data.lastSuccessfulRun.executionId || !data.lastSuccessfulRun.recipeVersionId) ||
    data.nextSchedule && (!data.nextSchedule.scheduleId || !data.nextSchedule.name || !data.nextSchedule.timeZoneId || !Number.isFinite(Date.parse(data.nextSchedule.scheduledForUtc)) || !data.activeScheduleCount) ||
    data.latestEvidence && (data.latestEvidence.artifactId !== artifact || !data.latestEvidence.jobId || !data.latestEvidence.artifactVersionId || !Number.isInteger(data.latestEvidence.versionNumber) || data.latestEvidence.versionNumber < 1 || !Number.isFinite(Date.parse(data.latestEvidence.collectedAtUtc))))
    throw new Error('Unexpected Artifact automation summary scope.')
  return data
}
