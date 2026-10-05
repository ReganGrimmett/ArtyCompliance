import { beforeEach, expect, it, vi } from 'vitest'
const transport = vi.hoisted(() => ({ get: vi.fn() }))
vi.mock('./client', () => ({ apiClient: transport }))
import { readOperationalSettings, readWorkspaceRunners } from './artimationOperations'
beforeEach(() => vi.clearAllMocks())
it('uses the scoped Runner route with server paging and status filters', async () => {
  transport.get.mockResolvedValue({ data: { skip: 25, take: 25, totalCount: 26, items: [{ runnerInstanceId: 'runner', concurrencyToken: 'nonce', scopeType: 'Organization' }] } })
  const signal = new AbortController().signal
  await readWorkspaceRunners('target', signal, 25, 'Web', false)
  expect(transport.get).toHaveBeenCalledWith('/api/organizations/target/artimation/runners', { signal, params: { skip: 25, take: 25, runnerType: 'Web', enabled: false } })
})
it('rejects global infrastructure and malformed Runner identities', async () => {
  transport.get.mockResolvedValue({ data: { items: [{ runnerInstanceId: 'global', concurrencyToken: 'nonce', scopeType: 'Arty' }] } })
  await expect(readWorkspaceRunners('target', new AbortController().signal)).rejects.toThrow('Unexpected Runner')
})
it('rejects Settings from another Target and preserves unconfigured policy values', async () => {
  transport.get.mockResolvedValueOnce({ data: { targetOrganizationId: 'foreign', actions: [] } })
  await expect(readOperationalSettings('target', new AbortController().signal)).rejects.toThrow('scope')
  transport.get.mockResolvedValueOnce({ data: { targetOrganizationId: 'target', actions: [], hasConfiguredApplicabilityPolicy: false, requireTechnologyAssociations: null } })
  expect((await readOperationalSettings('target', new AbortController().signal)).requireTechnologyAssociations).toBeNull()
})