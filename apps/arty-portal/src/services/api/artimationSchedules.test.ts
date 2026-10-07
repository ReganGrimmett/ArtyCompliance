import { afterEach, expect, it, vi } from 'vitest'
import { apiClient } from './client'
import { changeSchedule, previewSchedule, readSchedule, readSchedules, readScheduleCapabilities, readScheduleHistory, saveSchedule, type Schedule, type ScheduleDraft } from './artimationSchedules'
const recurrence = { anchorUtc: '2026-10-05T00:00:00Z', timeZoneId: 'UTC', recurrenceRule: null, endsAtUtc: null, misfirePolicy: 'CoalesceLatest', maximumCatchUpOccurrences: 1, overlapPolicy: 'SkipWhileActive', maximumConcurrentRuns: 1, misfireGraceSeconds: 300 }
const current = { id: 'id', targetOrganizationId: 'target', concurrencyToken: 'token', version: { scheduleId: 'id' } } as Schedule
const draft: ScheduleDraft = { name: 'Schedule', selection: { artifactDefinitionId: 'artifact', artifactDefinitionVersionId: 'av', connectionId: 'connection', connectionVersionId: 'cv', artifactId: null, assessmentId: null, initialVariablesJson: '{}' }, recurrence }
afterEach(() => vi.restoreAllMocks())
it('rejects foreign Target Schedule data and capabilities', async () => {
  const get = vi.spyOn(apiClient, 'get').mockResolvedValue({ data: { ...current, targetOrganizationId: 'foreign' } })
  await expect(readSchedule('target', 'id', new AbortController().signal)).rejects.toThrow('identity')
  get.mockResolvedValue({ data: { targetOrganizationId: 'foreign' } })
  await expect(readScheduleCapabilities('target', new AbortController().signal)).rejects.toThrow('policies')
})
it('rejects version history belonging to another Schedule', async () => {
  vi.spyOn(apiClient, 'get').mockResolvedValue({ data: { scheduleId: 'id', items: [{ scheduleId: 'other' }] } })
  await expect(readScheduleHistory('target', 'id', new AbortController().signal)).rejects.toThrow('history')
})
it('previews only bounded server occurrences and rejects invalid timestamps', async () => {
  const post = vi.spyOn(apiClient, 'post').mockResolvedValue({ data: { fingerprint: 'seal', occurrencesUtc: ['invalid'] } })
  await expect(previewSchedule('target', draft, new AbortController().signal)).rejects.toThrow('preview')
  expect(post.mock.calls[0][1]).toEqual({ draft, fromUtc: recurrence.anchorUtc, take: 10 })
})
it('publishes an immutable version using only the current server token and exact selected draft', async () => {
  const signal = new AbortController().signal
  const post = vi.spyOn(apiClient, 'post').mockResolvedValue({ data: current })
  await saveSchedule('target', draft, signal, '', current)
  expect(post).toHaveBeenCalledWith('/api/organizations/target/artimation/schedules/id/versions', { expectedConcurrencyToken: 'token', draft }, { signal })
})
it('changes lifecycle with original server token and rejects a mismatched receipt', async () => {
  const post = vi.spyOn(apiClient, 'post').mockResolvedValue({ data: { ...current, id: 'other' } })
  await expect(changeSchedule('target', current, 'pause', new AbortController().signal)).rejects.toThrow('identity')
  expect(post.mock.calls[0][1]).toEqual({ expectedConcurrencyToken: 'token' })
})
it('sends the exact Artifact scope on canonical Schedule inventory, detail and history reads', async () => {
  const signal = new AbortController().signal
  const get = vi.spyOn(apiClient, 'get').mockResolvedValueOnce({ data: { artifactId: 'origin-artifact', items: [{ ...current, originArtifactId: 'origin-artifact' }], totalCount: 1 } }).mockResolvedValueOnce({ data: { ...current, originArtifactId: 'origin-artifact' } }).mockResolvedValueOnce({ data: { scheduleId: 'id', artifactId: 'origin-artifact', items: [] } })
  await readSchedules('target', signal, 0, '', '', 'origin-artifact')
  await readSchedule('target', 'id', signal, 'origin-artifact')
  await readScheduleHistory('target', 'id', signal, 0, 'origin-artifact')
  expect(get.mock.calls.map(call => call[1]?.params)).toEqual([
    { skip: 0, take: 25, query: '', status: undefined, artifactId: 'origin-artifact' }, { artifactId: 'origin-artifact' },
    { skip: 0, take: 25, artifactId: 'origin-artifact' },
  ])
})
it('rejects a same-Target Schedule response that does not prove the requested immutable Artifact scope', async () => {
  vi.spyOn(apiClient, 'get').mockResolvedValue({ data: { ...current, items: [current], scheduleId: 'id', artifactId: 'other-artifact', originArtifactId: 'other-artifact' } })
  const signal = new AbortController().signal
  await expect(readSchedules('target', signal, 0, '', '', 'origin-artifact')).rejects.toThrow('page')
  await expect(readSchedule('target', 'id', signal, 'origin-artifact')).rejects.toThrow('Artifact scope')
  await expect(readScheduleHistory('target', 'id', signal, 0, 'origin-artifact')).rejects.toThrow('history')
})
