import { apiClient } from './client'
import type { ArtimationPage } from './artimationWorkspace'
export type ScheduleRecurrence = { anchorUtc: string; timeZoneId: string; recurrenceRule: string | null; endsAtUtc: string | null; misfirePolicy: string; maximumCatchUpOccurrences: number; overlapPolicy: string; maximumConcurrentRuns: number; misfireGraceSeconds: number }
export type ScheduleVersion = { id: string; scheduleId: string; versionNumber: number; name: string; fingerprint: string; artifactDefinitionId: string; artifactDefinitionVersionId: string; artimationDefinitionId: string; artimationVersionId: string; connectionId: string; connectionVersionId: string; runnerType: string; serviceType: string; assessmentId: string | null; recurrence: ScheduleRecurrence; maxAttempts: number; retryBaseDelaySeconds: number; timeoutSeconds: number; createdAtUtc: string }
export type Schedule = { id: string; targetOrganizationId: string; key: string; status: string; currentVersionNumber: number; concurrencyToken: string; version: ScheduleVersion; updatedAtUtc: string }
export type ScheduleDraft = { name: string; selection: { artifactDefinitionId: string; artifactDefinitionVersionId: string; connectionId: string; connectionVersionId: string; assessmentId: string | null; initialVariablesJson: string }; recurrence: ScheduleRecurrence }
export type SchedulePreview = { fingerprint: string; recurrence: ScheduleRecurrence; occurrencesUtc: string[]; connectivityStatus: string }
export type ScheduleCapabilities = { targetOrganizationId: string; defaults: ScheduleRecurrence; misfirePolicies: string[]; overlapPolicies: string[]; maximumPreviewOccurrences: number; maximumCatchUpOccurrences: number; maximumConcurrentRuns: number; maximumMisfireGraceSeconds: number }
const path = (target: string, id = '', suffix = '') => `/api/organizations/${encodeURIComponent(target)}/artimation/schedules${id ? `/${encodeURIComponent(id)}` : ''}${suffix}`
function scoped(value: Schedule, target: string, id?: string) { if (!value || value.targetOrganizationId !== target || !value.id || !value.concurrencyToken || value.version.scheduleId !== value.id || id && value.id !== id) throw new Error('Unexpected Schedule identity.'); return value }
export async function readSchedules(target: string, signal: AbortSignal, skip = 0, query = '', status = '') {
  const { data } = await apiClient.get<ArtimationPage<Schedule>>(path(target), { signal, params: { skip, take: 25, query, status: status || undefined } }); if (!Array.isArray(data.items)) throw new Error('Unexpected Schedule page.'); data.items.forEach(item => scoped(item, target)); return data
}
export async function readSchedule(target: string, id: string, signal: AbortSignal) { const { data } = await apiClient.get<Schedule>(path(target, id), { signal }); return scoped(data, target, id) }
export async function readScheduleHistory(target: string, id: string, signal: AbortSignal, skip = 0) {
  const { data } = await apiClient.get<ArtimationPage<ScheduleVersion> & { scheduleId: string }>(path(target, id, '/versions'), { signal, params: { skip, take: 25 } }); if (data.scheduleId !== id || !Array.isArray(data.items) || data.items.some(item => item.scheduleId !== id)) throw new Error('Unexpected Schedule history.'); return data
}
export async function readScheduleCapabilities(target: string, signal: AbortSignal) { const { data } = await apiClient.get<ScheduleCapabilities>(path(target, '', '/capabilities'), { signal }); if (data.targetOrganizationId !== target || !data.defaults || !Array.isArray(data.misfirePolicies) || !Array.isArray(data.overlapPolicies)) throw new Error('Unexpected Schedule policies.'); return data }
export async function previewSchedule(target: string, draft: ScheduleDraft, signal: AbortSignal) {
  const { data } = await apiClient.post<SchedulePreview>(path(target, '', '/preview'), { draft, fromUtc: draft.recurrence.anchorUtc, take: 10 }, { signal }); if (!data.fingerprint || !Array.isArray(data.occurrencesUtc) || data.occurrencesUtc.length > 10 || data.occurrencesUtc.some(value => !Number.isFinite(Date.parse(value)))) throw new Error('Unexpected Schedule preview.'); return data
}
export async function saveSchedule(target: string, draft: ScheduleDraft, signal: AbortSignal, key: string, current?: Schedule) {
  const { data } = await apiClient.post<Schedule>(current ? path(target, current.id, '/versions') : path(target), current ? { expectedConcurrencyToken: current.concurrencyToken, draft } : { key, draft }, { signal }); return scoped(data, target, current?.id)
}
export async function changeSchedule(target: string, current: Schedule, operation: 'pause' | 'resume' | 'retire', signal: AbortSignal) {
  const { data } = await apiClient.post<Schedule>(path(target, current.id, `/${operation}`), { expectedConcurrencyToken: current.concurrencyToken }, { signal }); return scoped(data, target, current.id)
}