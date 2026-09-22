import { AxiosHeaders, type AxiosRequestConfig } from 'axios'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { apiClient } from './client'
import { getApplicationUsers, getApplicationUserDetail, getApplicationPrincipalOptions } from './applicationUsers'
import { parseApplicationUserQuery, type ApplicationUsersScope } from '../../features/admin/users/applicationUsersModel'
import {
  directoryScope, directoryList, directoryDetail, directoryUserId, directoryOtherId, directoryRoleId,
} from '../../features/admin/users/applicationUsersTestFixtures'

const transport = vi.hoisted(() => ({ get: vi.fn() }))
vi.mock('./client', () => ({ apiClient: transport }))
const query = parseApplicationUserQuery(new URLSearchParams())
const readScope = () => directoryScope()

beforeEach(() => vi.resetAllMocks())

describe('Application users issued-target read clients', () => {
  it('pins the request token and reads the authorized page', async () => {
    transport.get.mockResolvedValue({ data: directoryList() })
    expect((await getApplicationUsers(readScope, query)).items[0].displayName).toBe('Jordan Example')
    expect(apiClient.get).toHaveBeenCalledWith(expect.stringContaining('/api/admin/targets/Organization/'),
      expect.objectContaining({ headers: { Authorization: 'Bearer fixture-token' } }))
  })
  it('never sends a directory request without scope', async () => {
    await expect(getApplicationUsers(() => null, query)).rejects.toThrow()
    expect(apiClient.get).not.toHaveBeenCalled()
  })
  it('rejects a response from another target', async () => {
    transport.get.mockResolvedValue({ data: directoryList({ targetId: directoryOtherId }) })
    await expect(getApplicationUsers(readScope, query)).rejects.toThrow('different target')
  })
  it('rejects a ProviderSelf response for an Organization request', async () => {
    transport.get.mockResolvedValue({ data: directoryList({ targetKind: 'ProviderSelf' }) })
    await expect(getApplicationUsers(readScope, query)).rejects.toThrow('different target')
  })
  it('rejects a response after a workspace transition', async () => {
    let scope: ApplicationUsersScope | null = directoryScope()
    transport.get.mockImplementation(async () => {
      scope = null
      return { data: directoryList() }
    })
    await expect(getApplicationUsers(() => scope, query)).rejects.toThrow('workspace changed')
  })
  it('rejects a response after the token changes', async () => {
    let scope = directoryScope()
    transport.get.mockImplementation(async () => {
      scope = directoryScope({ token: 'different-token' })
      return { data: directoryList() }
    })
    await expect(getApplicationUsers(() => scope, query)).rejects.toThrow('workspace changed')
  })
  it('rejects duplicate users instead of rendering duplicate records', async () => {
    const value = directoryList()
    transport.get.mockResolvedValue({ data: { ...value, items: [value.items[0], value.items[0]] } })
    await expect(getApplicationUsers(readScope, query)).rejects.toThrow('duplicate')
  })
  it('rejects invalid counts and unexpected pagination', async () => {
    transport.get.mockResolvedValue({ data: directoryList({ totalCount: -1 }) })
    await expect(getApplicationUsers(readScope, query)).rejects.toThrow('count')
    transport.get.mockResolvedValue({ data: directoryList({ page: 2 }) })
    await expect(getApplicationUsers(readScope, query)).rejects.toThrow('unexpected page')
  })
  it('loads a matching detail without substituting another user', async () => {
    transport.get.mockResolvedValue({ data: directoryDetail() })
    const result = await getApplicationUserDetail(readScope, directoryUserId)
    expect(result.assignments[0].roleName).toBe('Application reviewer')
    expect(result.assignments[0].rolePermissions[0].displayName).toBe('View artifacts')
    transport.get.mockResolvedValue({ data: directoryDetail({ userId: directoryOtherId }) })
    await expect(getApplicationUserDetail(readScope, directoryUserId)).rejects.toThrow('different application user')
  })
  it('rejects unknown detail access paths', async () => {
    const value = directoryDetail()
    transport.get.mockResolvedValue({
      data: { ...value, assignments: [{ ...value.assignments[0], accessPath: 'invented' }] },
    })
    await expect(getApplicationUserDetail(readScope, directoryUserId)).rejects.toThrow('unknown access path')
  })
  it('keeps role picker results typed and target scoped', async () => {
    transport.get.mockResolvedValue({
      data: { ...directoryList(), kind: 'Role',
        items: [{ kind: 'Role', id: directoryRoleId, displayName: 'Application reviewer', detail: null }] },
    })
    expect((await getApplicationPrincipalOptions(readScope, 'Role', 'review'))[0].kind).toBe('Role')
    expect(apiClient.get).toHaveBeenCalledWith(expect.stringContaining('/selectors/Role?'), expect.anything())
  })
  it('rejects mixed picker identities', async () => {
    transport.get.mockResolvedValue({
      data: { ...directoryList(), kind: 'Role',
        items: [{ kind: 'User', id: directoryUserId, displayName: 'Jordan', detail: null }] },
    })
    await expect(getApplicationPrincipalOptions(readScope, 'Role', '')).rejects.toThrow('mixed principal')
  })
  it('refuses an active token substituted by the shared interceptor before dispatch', async () => {
    transport.get.mockImplementation(async (_url: string, config: AxiosRequestConfig) => {
      const transform = Array.isArray(config.transformRequest) ? config.transformRequest[0] : config.transformRequest
      if (typeof transform !== 'function') throw new Error('Expected a dispatch guard.')
      const headers = new AxiosHeaders({ Authorization: 'Bearer another-workspace-token' })
      transform.call({ ...config, headers }, undefined, headers)
      return { data: directoryList() }
    })
    await expect(getApplicationUsers(readScope, query)).rejects.toThrow('before the application directory request')
  })
  it('allows dispatch only while the captured target and token remain current', async () => {
    transport.get.mockImplementation(async (_url: string, config: AxiosRequestConfig) => {
      const transform = Array.isArray(config.transformRequest) ? config.transformRequest[0] : config.transformRequest
      if (typeof transform !== 'function') throw new Error('Expected a dispatch guard.')
      const headers = new AxiosHeaders({ Authorization: 'Bearer fixture-token' })
      transform.call({ ...config, headers }, undefined, headers)
      return { data: directoryList() }
    })
    expect((await getApplicationUsers(readScope, query)).totalCount).toBe(1)
  })
  it('does not start an aborted request', async () => {
    const controller = new AbortController()
    controller.abort()
    await expect(getApplicationUsers(readScope, query, controller.signal)).rejects.toThrow()
    expect(apiClient.get).not.toHaveBeenCalled()
  })
})
