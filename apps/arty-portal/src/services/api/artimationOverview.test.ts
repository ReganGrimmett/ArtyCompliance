import { beforeEach, expect, it, vi } from 'vitest'
import { readArtimationOverview, readArtimationFreshnessPreview } from './artimationWorkspace'
const get = vi.hoisted(() => vi.fn())
vi.mock('./client', () => ({ apiClient: { get } }))
const overview = () => ({ targetOrganizationId: 'target', assessmentId: null, asOfUtc: '2026-10-05T12:00:00Z', automationCount: 1, runCount: 2, activeRunCount: 1, failedRunCount: 1, retryingRunCount: 0, connectionCount: null, scheduleCount: 1, activeScheduleCount: 1, evidenceCount: 1, nextSchedule: { scheduleId: 'schedule', name: 'Actual recurrence', scheduledForUtc: '2026-10-06T12:00:00Z', timeZoneId: 'UTC' } })
beforeEach(() => get.mockReset())
it('reads actual permission-filtered health and persisted next occurrence', async () => { get.mockResolvedValue({ data: overview() }); expect((await readArtimationOverview('target', new AbortController().signal)).nextSchedule?.scheduleId).toBe('schedule') })
it.each(['target', 'count', 'cursor', 'time'])('rejects invalid Overview scope or summary: %s', async cause => {
  const data = overview(); if (cause === 'target') data.targetOrganizationId = 'foreign'; if (cause === 'count') data.failedRunCount = -1; if (cause === 'cursor') data.activeScheduleCount = 0; if (cause === 'time') data.asOfUtc = 'invalid'
  get.mockResolvedValue({ data }); await expect(readArtimationOverview('target', new AbortController().signal)).rejects.toThrow()
})
it('reads bounded exact Artifact evidence preview without claiming acceptance', async () => {
  get.mockResolvedValue({ data: { items: [{ artifactId: 'artifact', artifactVersionId: 'version', name: 'Evidence', storageState: 'Quarantined', freshnessState: 'Fresh' }], totalCount: 20, skip: 0, take: 5 } })
  const data = await readArtimationFreshnessPreview('target', new AbortController().signal); expect(data.items[0].storageState).toBe('Quarantined'); expect(get.mock.calls[0][1].params.take).toBe(5)
})
it('rejects freshness labels that lack an actual Evidence Version', async () => { get.mockResolvedValue({ data: { items: [{ artifactId: 'artifact', artifactVersionId: null, freshnessState: 'Fresh' }], totalCount: 1 } }); await expect(readArtimationFreshnessPreview('target', new AbortController().signal)).rejects.toThrow() })