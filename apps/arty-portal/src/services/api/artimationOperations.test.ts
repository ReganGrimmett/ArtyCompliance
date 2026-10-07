import { beforeEach, expect, it, vi } from 'vitest'
const transport = vi.hoisted(() => ({ get: vi.fn(), put: vi.fn() }))
vi.mock('./client', () => ({ apiClient: transport }))
import { readEvidenceGovernanceSettings, readOperationalSettings, readWorkspaceRunners, updateEvidenceGovernanceSettings } from './artimationOperations'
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


it('reads and updates administrator-controlled official collection release settings in Target scope', async () => {
  const settings = { requireArtifactQaApproval: true, holdArtimationEvidenceForSecurityClearance: false,
    defaultRetentionDays: 30, isPersisted: true, concurrencyToken: 'version-1', updatedAtUtc: '2026-10-07T12:00:00Z' }
  transport.get.mockResolvedValueOnce({ data: settings })
  expect((await readEvidenceGovernanceSettings('target', new AbortController().signal)).holdArtimationEvidenceForSecurityClearance).toBe(false)
  expect(transport.get).toHaveBeenLastCalledWith('/api/organizations/target/evidence-governance/settings', expect.objectContaining({ signal: expect.any(AbortSignal) }))
  transport.put.mockResolvedValueOnce({ data: { ...settings, concurrencyToken: 'version-2' } })
  await updateEvidenceGovernanceSettings('target', { requireArtifactQaApproval: true,
    holdArtimationEvidenceForSecurityClearance: true, defaultRetentionDays: 30, expectedConcurrencyToken: 'version-1' })
  expect(transport.put).toHaveBeenCalledWith('/api/organizations/target/evidence-governance/settings', expect.objectContaining({
    holdArtimationEvidenceForSecurityClearance: true, expectedConcurrencyToken: 'version-1' }))
})

it('rejects malformed evidence release settings', async () => {
  transport.get.mockResolvedValueOnce({ data: { requireArtifactQaApproval: true, isPersisted: false } })
  await expect(readEvidenceGovernanceSettings('target', new AbortController().signal)).rejects.toThrow('evidence governance')
})
