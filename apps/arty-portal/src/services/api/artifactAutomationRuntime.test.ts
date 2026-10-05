import { beforeEach, expect, it, vi } from 'vitest'
const get = vi.hoisted(() => vi.fn())
vi.mock('./client', () => ({ apiClient: { get } }))
import { readArtifactAutomationRuntime } from './artifactAutomationExperience'
const snapshot = { targetOrganizationId: 'target', artifactId: 'artifact', activeRunCount: 0, activeScheduleCount: 0, nextSchedule: null, latestEvidence: null, lastSuccessfulRun: null, runs: { skip: 0, take: 25, totalCount: 0, items: [] } }
beforeEach(() => get.mockReset())
it('reads server summary for the exact Artifact independently of its paginated history', async () => {
  get.mockResolvedValue({ data: { ...snapshot, runs: { ...snapshot.runs, skip: 25 } } })
  expect(await readArtifactAutomationRuntime('target', 'artifact', new AbortController().signal, 25)).toMatchObject({ activeScheduleCount: 0, nextSchedule: null })
  expect(get.mock.calls[0][1].params).toEqual({ skip: 25, take: 25 })
})
it.each([-1, 1.5])('rejects invalid persisted active Schedule count %s', async count => {
  get.mockResolvedValue({ data: { ...snapshot, activeScheduleCount: count } })
  await expect(readArtifactAutomationRuntime('target', 'artifact', new AbortController().signal)).rejects.toThrow('summary scope')
})
it('rejects a next dispatch without an active Schedule and rejects foreign primary evidence', async () => {
  get.mockResolvedValue({ data: { ...snapshot, nextSchedule: { scheduleId: 'schedule', name: 'Next', scheduledForUtc: '2026-10-06T00:00:00Z', timeZoneId: 'UTC' } } })
  await expect(readArtifactAutomationRuntime('target', 'artifact', new AbortController().signal)).rejects.toThrow('summary scope')
  get.mockResolvedValue({ data: { ...snapshot, latestEvidence: { artifactId: 'foreign', jobId: 'job', artifactVersionId: 'version', versionNumber: 1, collectedAtUtc: '2026-10-05T00:00:00Z' } } })
  await expect(readArtifactAutomationRuntime('target', 'artifact', new AbortController().signal)).rejects.toThrow('summary scope')
})
it('does not turn failed execution into a successful aggregate', async () => {
  get.mockResolvedValue({ data: { ...snapshot, lastSuccessfulRun: { id: 'job', executionId: 'execution', recipeVersionId: 'recipe', state: 'Failed' } } })
  await expect(readArtifactAutomationRuntime('target', 'artifact', new AbortController().signal)).rejects.toThrow('summary scope')
})