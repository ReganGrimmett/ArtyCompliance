import { afterEach, expect, it, vi } from 'vitest'
import { apiClient } from './client'
import { changeConnectionStatus, publishConnection, readConnection, readConnections, readConnectionVersions, validateConnection } from './artimationConnections'
afterEach(() => vi.restoreAllMocks())
it('rejects foreign Target or mismatched Connection identity on reads', async () => {
  const get = vi.spyOn(apiClient, 'get').mockResolvedValue({ data: { id: 'id', targetOrganizationId: 'foreign', concurrencyToken: 'token' } })
  await expect(readConnection('target', 'id', new AbortController().signal)).rejects.toThrow('owner')
  get.mockResolvedValue({ data: { items: [{ targetOrganizationId: 'foreign' }], totalCount: 1 } })
  await expect(readConnections('target', new AbortController().signal)).rejects.toThrow('owner')
  get.mockResolvedValue({ data: { connectionId: 'other', items: [], totalCount: 0 } })
  await expect(readConnectionVersions('target', 'id', new AbortController().signal)).rejects.toThrow('history')
})
it('uses bounded scoped filters and abortable requests', async () => {
  const signal = new AbortController().signal
  const get = vi.spyOn(apiClient, 'get').mockResolvedValue({ data: { items: [], totalCount: 0 } })
  await readConnections('target', signal, 25, 'portal', 'Disabled')
  expect(get).toHaveBeenCalledWith('/api/organizations/target/artimation/connections', { signal, params: { skip: 25, take: 25, query: 'portal', status: 'Disabled' } })
})
it('publishes only selected approved source pins and the server concurrency token', async () => {
  const post = vi.spyOn(apiClient, 'post').mockResolvedValue({ data: { targetOrganizationId: 'target', connectionId: 'id', connectionVersionId: 'v', fingerprint: 'seal' } })
  const signal = new AbortController().signal
  await publishConnection('target', 'id', 'token', { sourceId: 'source', sourceVersionId: 'sv' }, signal)
  expect(post).toHaveBeenCalledWith('/api/organizations/target/artimation/connections/id/versions/from-source', { expectedConcurrencyToken: 'token', sourceId: 'source', sourceVersionId: 'sv' }, { signal })
})
it('rejects mismatched validation and status receipts', async () => {
  const post = vi.spyOn(apiClient, 'post').mockResolvedValue({ data: { connectionId: 'id', sourceId: 'other', sourceVersionId: 'sv', fingerprint: 'seal' } })
  await expect(validateConnection('target', 'id', { sourceId: 'source', sourceVersionId: 'sv' }, new AbortController().signal)).rejects.toThrow('receipt')
  post.mockResolvedValue({ data: { targetOrganizationId: 'target', id: 'other' } })
  await expect(changeConnectionStatus('target', 'id', 'disable', 'token', new AbortController().signal)).rejects.toThrow('receipt')
})