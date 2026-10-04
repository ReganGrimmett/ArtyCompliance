import { afterEach, describe, expect, it, vi } from 'vitest'
import type { AxiosResponse } from 'axios'
import { apiClient } from './client'
import { getArtimationCalendarPage, getOperatingCalendarPage } from './calendar'

afterEach(() => vi.restoreAllMocks())
describe('Persisted Calendar transport', () => {
  it('requests only the canonical Target workspace with bounded paging and cancellation', async () => {
    const signal = new AbortController().signal
    const page = { skip: 25, take: 25, total: 26, items: [] }
    const get = vi.spyOn(apiClient, 'get').mockResolvedValue({ data: page } as AxiosResponse)
    expect(await getOperatingCalendarPage('target-b', '2026-10-04T00:00:00Z', '2026-10-05T00:00:00Z', 25, signal)).toBe(page)
    expect(get).toHaveBeenCalledWith('/api/organizations/target-b/calendar/workspace', {
      params: { fromUtc: '2026-10-04T00:00:00Z', toUtc: '2026-10-05T00:00:00Z', skip: 25, take: 25 }, signal,
    })
  })
  it('preserves the exact server continuation and projection kind without client authority', async () => {
    const page = { kind: 'Occurrences', items: [], hasMore: true, continuation: 'opaque-next' }
    const get = vi.spyOn(apiClient, 'get').mockResolvedValue({ data: page } as AxiosResponse)
    expect(await getArtimationCalendarPage('target-a', 'from', 'to', 'Occurrences', 'opaque-prior')).toBe(page)
    expect(get).toHaveBeenCalledWith('/api/organizations/target-a/calendar/artimation', {
      params: { fromUtc: 'from', toUtc: 'to', kind: 'Occurrences', continuation: 'opaque-prior', take: 25 }, signal: undefined,
    })
  })
  it('does not turn denied or unavailable requests into fabricated empty success', async () => {
    vi.spyOn(apiClient, 'get').mockRejectedValue(new Error('Synthetic access denied'))
    await expect(getArtimationCalendarPage('target-a', 'from', 'to', 'Planned')).rejects.toThrow('Synthetic access denied')
  })
})
