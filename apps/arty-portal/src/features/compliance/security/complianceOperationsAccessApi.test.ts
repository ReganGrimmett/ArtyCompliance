import { beforeEach, describe, expect, it, vi } from 'vitest'
import { getComplianceOperationsAccess } from '../../../services/api/complianceOperationsAccess'
import { response, scope } from './complianceOperationsAccessFixtures'

const api = vi.hoisted(() => ({
  get: vi.fn<(url: string, config?: { signal?: AbortSignal }) => Promise<{ data: unknown }>>(),
}))
vi.mock('../../../services/api/client', () => ({ apiClient: api }))

beforeEach(() => vi.resetAllMocks())

describe('Compliance Operations access client publication boundary', () => {
  it('uses the canonical API client and explicit logical target', async () => {
    const live = scope()
    api.get.mockResolvedValue({ data: response(live) })
    const access = await getComplianceOperationsAccess(() => live)
    expect(access.target.id).toBe(live.target.id)
    expect(api.get).toHaveBeenCalledWith(
      `/api/compliance-operations/targets/Organization/${live.target.id}/access`, { signal: undefined })
  })

  it('does not request access without a resolved session', async () => {
    await expect(getComplianceOperationsAccess(() => null)).rejects.toThrow()
    expect(api.get).not.toHaveBeenCalled()
  })

  it('does not request a cancelled read', async () => {
    const controller = new AbortController()
    controller.abort()
    await expect(getComplianceOperationsAccess(() => scope(), controller.signal)).rejects.toThrow()
    expect(api.get).not.toHaveBeenCalled()
  })

  it('does not publish a response after a session switch', async () => {
    let live = scope()
    const issued = live
    api.get.mockImplementation(async () => {
      live = { ...live, sessionKey: 'different-session' }
      return { data: response(issued) }
    })
    await expect(getComplianceOperationsAccess(() => live)).rejects.toThrow()
  })

  it('does not publish after sign-out', async () => {
    const issued = scope()
    let signedIn = true
    api.get.mockImplementation(async () => {
      signedIn = false
      return { data: response(issued) }
    })
    await expect(getComplianceOperationsAccess(() => signedIn ? issued : null)).rejects.toThrow()
  })

  it('discards cancellation occurring while the request is pending', async () => {
    const controller = new AbortController()
    const live = scope()
    api.get.mockImplementation(async () => {
      controller.abort()
      return { data: response(live) }
    })
    await expect(getComplianceOperationsAccess(() => live, controller.signal)).rejects.toThrow()
  })

  it('rejects a foreign response instead of retrying against another tenant', async () => {
    const live = scope()
    api.get.mockResolvedValue({ data: { ...response(live), targetId: 'ffffffff-ffff-ffff-ffff-ffffffffffff' } })
    await expect(getComplianceOperationsAccess(() => live)).rejects.toThrow()
    expect(api.get).toHaveBeenCalledTimes(1)
  })

  it('propagates denial without a permissive fallback', async () => {
    const denial = new Error('Forbidden')
    api.get.mockRejectedValue(denial)
    await expect(getComplianceOperationsAccess(() => scope())).rejects.toThrow('Forbidden')
    expect(api.get).toHaveBeenCalledTimes(1)
  })
})
