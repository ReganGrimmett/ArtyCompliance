import { apiClient } from './client'
export type ArtimationOverview = {
  targetOrganizationId: string; assessmentId: string | null; asOfUtc: string
  automationCount: number; runCount: number | null; activeRunCount: number | null
  connectionCount: number | null; scheduleCount: number | null; evidenceCount: number | null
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
  if (data.targetOrganizationId !== target) throw new Error('Unexpected workspace response.')
  return data
}
export async function readArtimationAutomations(target: string, signal: AbortSignal, skip = 0) {
  const { data } = await apiClient.get<ArtimationPage<ArtimationAutomation>>(
    `/api/organizations/${encodeURIComponent(target)}/artimation/automations`, { signal, params: { skip, take: 25 } })
  return data
}