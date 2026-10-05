import { apiClient } from './client'
export type ArtimationOverview = {
  targetOrganizationId: string; assessmentId: string | null; asOfUtc: string
  automationCount: number; runCount: number | null; activeRunCount: number | null
  connectionCount: number | null; scheduleCount: number | null; evidenceCount: number | null
  failedRunCount?: number | null; retryingRunCount?: number | null; activeScheduleCount?: number; nextSchedule?: { scheduleId: string; name: string; scheduledForUtc: string; timeZoneId: string } | null
}
export type ArtimationAutomation = {
  artifactDefinitionId: string; artifactDefinitionVersionId: string; key: string; name: string
  sourceType: string; sourceOrganizationId: string | null; status: string; versionNumber: number
  recipeId: string; recipeVersionId: string; artifactFingerprint: string; canConfigure: boolean; canPublish: boolean
}
export type ArtimationPage<T> = { skip: number; take: number; totalCount: number; items: T[] }
export async function readArtimationOverview(target: string, signal: AbortSignal) {
  const { data } = await apiClient.get<ArtimationOverview>(
    `/api/organizations/${encodeURIComponent(target)}/artimation/overview`, { signal })
  if (data.targetOrganizationId !== target || !Number.isFinite(Date.parse(data.asOfUtc)) ||
    [data.automationCount, data.runCount, data.activeRunCount, data.connectionCount, data.scheduleCount, data.evidenceCount, data.failedRunCount, data.retryingRunCount, data.activeScheduleCount].some(value => value != null && (!Number.isInteger(value) || value < 0)) ||
    data.nextSchedule && (!data.nextSchedule.scheduleId || !data.nextSchedule.name || !data.nextSchedule.timeZoneId || !data.activeScheduleCount || !Number.isFinite(Date.parse(data.nextSchedule.scheduledForUtc)))) throw new Error('Unexpected workspace response.')
  return data
}
export async function readArtimationAutomations(target: string, signal: AbortSignal, skip = 0) {
  const { data } = await apiClient.get<ArtimationPage<ArtimationAutomation>>(
    `/api/organizations/${encodeURIComponent(target)}/artimation/automations`, { signal, params: { skip, take: 25 } })
  return data
}
export type ArtimationFreshnessItem = { artifactId: string; artifactVersionId: string | null; name: string; storageState: string | null; freshnessState: string; evidenceObservedAtUtc: string | null; freshUntilUtc: string | null; expiresAtUtc: string | null }
export async function readArtimationFreshnessPreview(target: string, signal: AbortSignal) {
  const { data } = await apiClient.get<ArtimationPage<ArtimationFreshnessItem>>(`/api/organizations/${encodeURIComponent(target)}/artimation/evidence-freshness`, { signal, params: { skip: 0, take: 5 } })
  if (!Array.isArray(data.items) || !Number.isInteger(data.totalCount) || data.totalCount < 0 || data.items.length > 5 || data.items.some(item => !item.artifactId || !['Missing', 'Fresh', 'Stale', 'Expired', 'Unknown'].includes(item.freshnessState) || item.freshnessState !== 'Missing' && !item.artifactVersionId)) throw new Error('Unexpected evidence freshness preview.')
  return data
}