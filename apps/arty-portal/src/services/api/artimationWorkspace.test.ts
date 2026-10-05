import { afterEach, expect, it, vi } from 'vitest'
import { apiClient } from './client'
import { readArtimationOverview, readArtimationAutomations } from './artimationWorkspace'
afterEach(() => vi.restoreAllMocks())
it('rejects a mismatched Target overview response', async () => {
  vi.spyOn(apiClient, 'get').mockResolvedValue({ data: { targetOrganizationId: 'other' } })
  await expect(readArtimationOverview('target', new AbortController().signal)).rejects.toThrow('Unexpected workspace response.')
})
it('uses a scoped cancellable request and bounded automation page', async () => {
  const get = vi.spyOn(apiClient, 'get').mockResolvedValue({ data: { items: [], totalCount: 0 } })
  const signal = new AbortController().signal
  await readArtimationAutomations('target', signal, 25)
  expect(get).toHaveBeenCalledWith('/api/organizations/target/artimation/automations', { signal, params: { skip: 25, take: 25 } })
})