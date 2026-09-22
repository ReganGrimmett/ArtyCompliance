import { AxiosHeaders, type AxiosRequestConfig } from 'axios'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import {
  approveApplicationUserSyncSource,
  disableApplicationUserSyncSource,
  getApplicationUserSyncConfigurationOptions,
  getApplicationUserSyncHealth,
  getApplicationUserSyncRuns,
  getApplicationUserSyncSourceHistory,
  getApplicationUserSyncSources,
  synchronizeApplicationUsers,
} from './applicationUsers'
import type { ApplicationUsersScope } from '../../features/admin/users/applicationUsersModel'
import {
  directoryRoleId,
  directoryScope,
  directoryTargetId,
} from '../../features/admin/users/applicationUsersTestFixtures'
import { artyPermissions as P } from '../../auth/permissions'

const transport = vi.hoisted(() => ({
  get: vi.fn(),
  post: vi.fn(),
  put: vi.fn(),
}))

vi.mock('./client', () => ({
  apiClient: transport,
}))

const sourceId = '11111111-1111-4111-8111-111111111111'
const providerId = '22222222-2222-4222-8222-222222222222'
const applicationId = '33333333-3333-4333-8333-333333333333'
const connectionId = '44444444-4444-4444-8444-444444444444'
const connectionVersionId = '55555555-5555-4555-8555-555555555555'
const sourceVersionId = '66666666-6666-4666-8666-666666666666'
const concurrencyToken = '77777777-7777-4777-8777-777777777777'
const runId = '88888888-8888-4888-8888-888888888888'
const operationId = '99999999-9999-4999-8999-999999999999'
const now = '2026-09-22T13:00:00Z'

const managedScope = () => directoryScope({
  permissions: [P.usersView, P.usersManage],
})

function version(overrides: Record<string, unknown> = {}) {
  return {
    id: sourceVersionId,
    versionNumber: 1,
    isEnabled: true,
    connectionId,
    connectionVersionId,
    connectionFingerprint: 'server-only-fingerprint',
    directoryTenantId: 'aaaaaaaa-1111-4111-8111-aaaaaaaaaaaa',
    authorityIssuer: 'https://login.microsoftonline.com/tenant/v2.0',
    servicePrincipalId: 'bbbbbbbb-1111-4111-8111-bbbbbbbbbbbb',
    applicationName: 'Arty enterprise application',
    assignmentRequired: true,
    initialRoleId: directoryRoleId,
    initialRoleName: 'Application reviewer',
    rolePermissionsFingerprint: 'server-only-role-fingerprint',
    assignmentPreviewCompletedAtUtc: now,
    approvedByUserId: 'cccccccc-1111-4111-8111-cccccccccccc',
    actorOrganizationId: directoryTargetId,
    accessPath: 'DirectMember',
    designation: null,
    accessGrantId: null,
    reason: 'Approved synchronization source.',
    createdAtUtc: now,
    ...overrides,
  }
}

function source(overrides: Record<string, unknown> = {}) {
  return {
    targetKind: 'Organization',
    targetId: directoryTargetId,
    sourceId,
    identityProviderId: providerId,
    enterpriseApplicationId: applicationId,
    concurrencyToken,
    currentVersionNumber: 1,
    version: version(),
    configurationStatus: 'Approved',
    provisioningPerformedByThisOperation: false,
    ...overrides,
  }
}

function health(overrides: Record<string, unknown> = {}) {
  return {
    targetKind: 'Organization',
    targetId: directoryTargetId,
    sourceId,
    configurationStatus: 'Approved',
    currentVersionNumber: 1,
    sourceConcurrencyToken: concurrencyToken,
    runStatus: 'Succeeded',
    lastStartedAtUtc: now,
    lastCompletedAtUtc: now,
    lastSucceededAtUtc: now,
    currentPrincipalCount: 4,
    failureStatusCode: null,
    failureCode: null,
    failureMessage: null,
    ...overrides,
  }
}

function run(overrides: Record<string, unknown> = {}) {
  return {
    targetKind: 'Organization',
    targetId: directoryTargetId,
    sourceId,
    runId,
    sourceVersionId,
    sourceVersionNumber: 1,
    status: 'Succeeded',
    startedAtUtc: now,
    completedAtUtc: now,
    observedUserCount: 4,
    eligibleDirectoryUserCount: 4,
    createdUserCount: 1,
    updatedUserCount: 1,
    createdIdentityCount: 1,
    createdMembershipCount: 1,
    removedMembershipCount: 0,
    preservedMembershipCount: 3,
    canonicalInactiveUserCount: 0,
    disabledDirectoryUserCount: 0,
    currentPrincipalCount: 4,
    pagesRead: 2,
    ignoredServicePrincipalAssignments: 1,
    ignoredNonUserGroupMembers: 0,
    failureStatusCode: null,
    failureCode: null,
    failureMessage: null,
    wasReplay: false,
    ...overrides,
  }
}

function options() {
  return {
    targetKind: 'Organization',
    targetId: directoryTargetId,
    enterpriseApplicationId: applicationId,
    enterpriseApplicationName: 'Arty enterprise application',
    authorities: [{ identityProviderId: providerId, displayName: 'Microsoft Entra ID' }],
    connections: [{
      connectionId,
      connectionVersionId,
      displayName: 'graph Â· Commercial Â· version 3',
      versionNumber: 3,
      cloudEnvironment: 'Commercial',
    }],
    roles: [{ roleId: directoryRoleId, displayName: 'Application reviewer', description: 'Review access' }],
  }
}

function dispatch(config: AxiosRequestConfig, authorization = 'Bearer fixture-token') {
  const transform = Array.isArray(config.transformRequest)
    ? config.transformRequest[0]
    : config.transformRequest
  if (typeof transform !== 'function') throw new Error('Expected a dispatch guard.')
  const headers = new AxiosHeaders({ Authorization: authorization })
  transform.call({ ...config, headers }, undefined, headers)
}

beforeEach(() => vi.resetAllMocks())

describe('Application user synchronization target-bound clients', () => {
  it('loads friendly configuration options without exposing transport state', async () => {
    transport.get.mockResolvedValue({ data: options() })
    const result = await getApplicationUserSyncConfigurationOptions(managedScope)
    expect(result.enterpriseApplicationName).toBe('Arty enterprise application')
    expect(result.connections[0].displayName).toContain('Commercial')
    expect(transport.get).toHaveBeenCalledWith(
      expect.stringContaining('/users/synchronization/options'),
      expect.objectContaining({ headers: { Authorization: 'Bearer fixture-token' } }),
    )
  })

  it('loads approved sources and rejects duplicate source identities', async () => {
    transport.get.mockResolvedValue({
      data: { targetKind: 'Organization', targetId: directoryTargetId, page: 1, pageSize: 100, totalCount: 1, items: [source()] },
    })
    expect((await getApplicationUserSyncSources(managedScope)).items).toHaveLength(1)
    transport.get.mockResolvedValue({
      data: { targetKind: 'Organization', targetId: directoryTargetId, page: 1, pageSize: 100, totalCount: 2, items: [source(), source()] },
    })
    await expect(getApplicationUserSyncSources(managedScope)).rejects.toThrow('duplicate')
  })

  it('loads synchronization health and requires the requested source', async () => {
    transport.get.mockResolvedValue({ data: health() })
    expect((await getApplicationUserSyncHealth(managedScope, sourceId)).currentPrincipalCount).toBe(4)
    transport.get.mockResolvedValue({ data: health({ sourceId: providerId }) })
    await expect(getApplicationUserSyncHealth(managedScope, sourceId)).rejects.toThrow('another source')
  })

  it('loads bounded run history and rejects duplicate runs', async () => {
    transport.get.mockResolvedValue({
      data: { targetKind: 'Organization', targetId: directoryTargetId, sourceId, items: [run()] },
    })
    expect((await getApplicationUserSyncRuns(managedScope, sourceId)).items[0].createdUserCount).toBe(1)
    transport.get.mockResolvedValue({
      data: { targetKind: 'Organization', targetId: directoryTargetId, sourceId, items: [run(), run()] },
    })
    await expect(getApplicationUserSyncRuns(managedScope, sourceId)).rejects.toThrow('duplicate')
  })

  it('loads immutable source-version history', async () => {
    transport.get.mockResolvedValue({
      data: {
        targetKind: 'Organization',
        targetId: directoryTargetId,
        sourceId,
        items: [version()],
        nextBeforeVersion: null,
      },
    })
    expect((await getApplicationUserSyncSourceHistory(managedScope, sourceId)).items[0].initialRoleName)
      .toBe('Application reviewer')
  })

  it('approves a source with a guarded target-scoped PUT', async () => {
    transport.put.mockImplementation(async (_url: string, _body: unknown, config: AxiosRequestConfig) => {
      dispatch(config)
      return { data: { source: source(), appliedVersion: version(), wasReplay: false } }
    })
    const result = await approveApplicationUserSyncSource(managedScope, sourceId, {
      idempotencyKey: operationId,
      expectedConcurrencyToken: null,
      identityProviderId: providerId,
      enterpriseApplicationId: applicationId,
      connectionId,
      connectionVersionId,
      initialRoleId: directoryRoleId,
      reason: 'Approve this source.',
    })
    expect(result.sourceId).toBe(sourceId)
    expect(transport.put).toHaveBeenCalledWith(
      expect.stringContaining(`/sources/${sourceId}`),
      expect.objectContaining({ identityProviderId: providerId }),
      expect.anything(),
    )
  })

  it('disables a source with its current concurrency token', async () => {
    transport.post.mockImplementation(async (_url: string, _body: unknown, config: AxiosRequestConfig) => {
      dispatch(config)
      return {
        data: {
          source: source({
            concurrencyToken: operationId,
            currentVersionNumber: 2,
            version: version({ id: operationId, versionNumber: 2, isEnabled: false }),
            configurationStatus: 'Disabled',
          }),
          appliedVersion: version({ id: operationId, versionNumber: 2, isEnabled: false }),
          wasReplay: false,
        },
      }
    })
    const result = await disableApplicationUserSyncSource(managedScope, sourceId, {
      idempotencyKey: operationId,
      expectedConcurrencyToken: concurrencyToken,
      reason: 'Disable this source.',
    })
    expect(result.configurationStatus).toBe('Disabled')
  })

  it('synchronizes only through a guarded target-scoped POST', async () => {
    transport.post.mockImplementation(async (_url: string, _body: unknown, config: AxiosRequestConfig) => {
      dispatch(config)
      return { data: run() }
    })
    const result = await synchronizeApplicationUsers(managedScope, sourceId, {
      idempotencyKey: operationId,
      expectedSourceConcurrencyToken: concurrencyToken,
      reason: 'Synchronize assigned users.',
    })
    expect(result.status).toBe('Succeeded')
    expect(transport.post).toHaveBeenCalledWith(
      expect.stringContaining(`/sources/${sourceId}/sync`),
      expect.objectContaining({ expectedSourceConcurrencyToken: concurrencyToken }),
      expect.anything(),
    )
  })

  it('rejects users.view-only mutation calls before transport', async () => {
    const viewer = () => directoryScope({ permissions: [P.usersView] })
    await expect(synchronizeApplicationUsers(viewer, sourceId, {
      idempotencyKey: operationId,
      expectedSourceConcurrencyToken: concurrencyToken,
      reason: 'Unauthorized synchronization.',
    })).rejects.toThrow('management permission')
    expect(transport.post).not.toHaveBeenCalled()
  })

  it('rejects token replacement at mutation dispatch', async () => {
    transport.post.mockImplementation(async (_url: string, _body: unknown, config: AxiosRequestConfig) => {
      dispatch(config, 'Bearer another-workspace-token')
      return { data: run() }
    })
    await expect(synchronizeApplicationUsers(managedScope, sourceId, {
      idempotencyKey: operationId,
      expectedSourceConcurrencyToken: concurrencyToken,
      reason: 'Synchronize users.',
    })).rejects.toThrow('before the application-user management request')
  })

  it('rejects responses after the workspace changes', async () => {
    let scope: ApplicationUsersScope | null = managedScope()
    transport.post.mockImplementation(async () => {
      scope = null
      return { data: run() }
    })
    await expect(synchronizeApplicationUsers(() => scope, sourceId, {
      idempotencyKey: operationId,
      expectedSourceConcurrencyToken: concurrencyToken,
      reason: 'Synchronize users.',
    })).rejects.toThrow('workspace changed')
  })

  it('rejects malformed target and status responses', async () => {
    transport.get.mockResolvedValue({ data: health({ targetId: providerId }) })
    await expect(getApplicationUserSyncHealth(managedScope, sourceId)).rejects.toThrow('different target')
    transport.get.mockResolvedValue({ data: health({ runStatus: 'Unknown' }) })
    await expect(getApplicationUserSyncHealth(managedScope, sourceId)).rejects.toThrow('run status')
  })

  it('does not dispatch an aborted synchronization read', async () => {
    const controller = new AbortController()
    controller.abort()
    await expect(getApplicationUserSyncConfigurationOptions(managedScope, controller.signal)).rejects.toThrow()
    expect(transport.get).not.toHaveBeenCalled()
  })
})
