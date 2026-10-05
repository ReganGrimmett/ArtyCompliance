import { beforeEach, expect, it, vi } from 'vitest'
import { readArtifactAutomationInventory } from './artifactAutomationExperience'
const get = vi.hoisted(() => vi.fn())
vi.mock('./client', () => ({ apiClient: { get } }))
const target = 'target'; const artifactId = 'artifact'
const sample = () => ({ artifactId, artifactName: 'Existing Artifact', targetOrganizationId: target, recipeId: 'recipe', recipeVersionId: 'version', recipeName: 'Bound immutable recipe', recipeVersionNumber: 2, state: 'Published binding', scheduleExpression: null, scheduleCount: 1, activeScheduleCount: 0, nextSchedule: null, activeRunCount: 0, latestRun: null, latestEvidence: null })
function reply(item: unknown) { get.mockResolvedValue({ data: { items: [item], totalCount: 1, skip: 0, take: 25 } }) }
beforeEach(() => get.mockReset())
it('reads the verified bounded inventory with canonical operational summaries', async () => {
  reply(sample()); const result = await readArtifactAutomationInventory(target, new AbortController().signal, 0, 'Existing')
  expect(result.items[0].recipeVersionNumber).toBe(2); expect(get.mock.calls[0][1].params).toEqual({ skip: 0, take: 25, query: 'Existing' })
})
it.each(['target', 'counts', 'active-count', 'next-without-active', 'foreign-evidence', 'invalid-run'])('rejects an invalid operational summary: %s', async cause => {
  const value = { ...sample() } as Record<string, unknown>
  if (cause === 'target') value.targetOrganizationId = 'other'
  if (cause === 'counts') value.scheduleCount = -1
  if (cause === 'active-count') value.activeScheduleCount = 2
  if (cause === 'next-without-active') value.nextSchedule = { scheduleId: 'schedule', scheduledForUtc: '2026-10-05T12:00:00Z' }
  if (cause === 'foreign-evidence') value.latestEvidence = { artifactId: 'other-artifact', artifactVersionId: 'evidence-version', versionNumber: 3, collectedAtUtc: '2026-10-05T12:00:00Z' }
  if (cause === 'invalid-run') value.latestRun = { id: 'job', state: 'Invented', queuedAtUtc: '2026-10-05T12:00:00Z' }
  reply(value); await expect(readArtifactAutomationInventory(target, new AbortController().signal)).rejects.toThrow()
})