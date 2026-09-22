import { beforeEach, describe, expect, it, vi } from 'vitest'
import {
  complianceScopeKey, type ComplianceAccess, type ComplianceRequestScope,
} from '../../features/compliance/security/complianceOperationsAccess'
import { complianceOperationsPermissions as P } from '../../features/compliance/security/complianceOperationsPermissions'

const transport = vi.hoisted(() => ({ get: vi.fn(), post: vi.fn() }))
const authority = vi.hoisted(() => ({ get: vi.fn() }))
vi.mock('./client', () => ({ apiClient: transport }))
vi.mock('./complianceOperationsAccess', () => ({ getComplianceOperationsAccess: authority.get }))

import {
  complianceWorkspaceRuntimeStamp,
  getCompliancePendingChangeAttention, getComplianceWorkspaceSourceHealth,
  parseCompliancePendingChangeAttention, parseComplianceWorkspaceSourceHealth,
  parseComplianceWorkspaceSyncResult, syncComplianceWorkspaceSource,
} from './complianceOperationsWorkspaceRuntime'

const target = '10000000-0000-0000-0000-000000000001'
const actor = '10000000-0000-0000-0000-000000000002'
const user = '20000000-0000-0000-0000-000000000001'
const key = '30000000-0000-0000-0000-000000000001'
const now = '2026-09-22T12:00:00Z'

function scope(): ComplianceRequestScope {
  return {
    sessionKey: 'batch-c-session', target: { kind: 'Organization', id: target },
    targetOrganizationId: target, actorOrganizationId: target, accessPath: 'DirectMember',
    designation: null, accessGrantId: null, permissions: Object.values(P),
  }
}
function access(current: ComplianceRequestScope): ComplianceAccess {
  return {
    scopeKey: complianceScopeKey(current)!, target: current.target,
    targetName: 'Target', actorOrganizationName: 'Actor', userId: user, evaluatedAtUtc: now,
    grantedPermissions: [...current.permissions] as ComplianceAccess['grantedPermissions'],
    permissionRequirements: Object.fromEntries(Object.values(P).map(permission =>
      [permission, [...new Set([P.workspaceView, permission])]])) as unknown as ComplianceAccess['permissionRequirements'],
  }
}
function attention() {
  return {
    targetKind: 'Organization', targetId: target, userId: user,
    attention: {
      evaluatedAtUtc: now, bannerScope: 'Workspace', pendingCount: 2,
      oldestPendingAtUtc: now,
      categories: [
        { categoryKey: 'Groups', displayName: 'Groups', pendingCount: 1 },
        { categoryKey: 'ServiceAccounts', displayName: 'Service Accounts', pendingCount: 1 },
      ],
    },
  }
}
function health() {
  return {
    targetKind: 'Organization', targetId: target, evaluatedAtUtc: now, canSync: true,
    items: [{
      sourceKey: 'Entra', isVisible: true, isConfigured: true, status: 'Healthy',
      lastSuccessfulSyncAtUtc: now, lastEventReceivedAtUtc: null, lastAttemptAtUtc: now,
      lastFailureAtUtc: null, lastReconciliationAtUtc: now, effectiveStaleAfterHours: 48,
      reconciliationEveryHours: 24, nextReconciliationAtUtc: '2026-09-23T12:00:00Z',
      consecutiveFailures: 0, isReconciliationDue: false, capabilityLimitationCodes: [],
    }],
  }
}
function receipt() {
  return {
    targetKind: 'Organization', targetId: target,
    result: {
      sourceKey: 'Entra', requestedMode: 'Manual', effectiveMode: 'Full',
      runs: [{ syncRunId: key, scopeKey: 'users', mode: 'Full', status: 'Succeeded',
        wasReplay: false, capabilityLimitationCode: null }],
    },
  }
}

beforeEach(() => {
  vi.resetAllMocks()
  authority.get.mockResolvedValue(access(scope()))
})

describe('Batch C workspace runtime client', () => {
  it('reads pending Groups and Service Accounts without a mutation', async () => {
    transport.get.mockResolvedValue({ data: attention() })
    const result = await getCompliancePendingChangeAttention(scope)
    expect(result.attention.categories.map(value => value.categoryKey)).toEqual(['Groups', 'ServiceAccounts'])
    expect(transport.get.mock.calls[0][0]).toBe(`/api/compliance-operations/targets/Organization/${target}/attention`)
    expect(transport.post).not.toHaveBeenCalled()
  })

  it('refreshes persisted source health without dispatching sync', async () => {
    transport.get.mockResolvedValue({ data: health() })
    const result = await getComplianceWorkspaceSourceHealth(scope)
    expect(result.items[0].reconciliationEveryHours).toBe(24)
    expect(transport.post).not.toHaveBeenCalled()
  })

  it('sends only the retained idempotency key to the governed inventory sync route', async () => {
    transport.post.mockResolvedValue({ data: receipt() })
    await syncComplianceWorkspaceSource(scope, 'Entra', key)
    expect(transport.post).toHaveBeenCalledWith(
      `/api/compliance-operations/targets/Organization/${target}/sources/Entra/sync`,
      { idempotencyKey: key }, { signal: undefined },
    )
  })

  it('does not automatically retry an uncertain synchronization result', async () => {
    transport.post.mockRejectedValue(new Error('Connection interrupted'))
    await expect(syncComplianceWorkspaceSource(scope, 'Entra', key)).rejects.toThrow('Connection interrupted')
    expect(transport.post).toHaveBeenCalledTimes(1)
    transport.post.mockResolvedValue({ data: receipt() })
    await syncComplianceWorkspaceSource(scope, 'Entra', key)
    expect(transport.post.mock.calls[0][1]).toEqual(transport.post.mock.calls[1][1])
  })

  it('rejects a permission change during authorization before dispatch', async () => {
    let current = scope()
    authority.get.mockImplementation(async () => {
      const issued = access(current)
      current = { ...current, permissions: current.permissions.filter(value => value !== P.sourcesSync) }
      return issued
    })
    await expect(syncComplianceWorkspaceSource(() => current, 'Entra', key)).rejects.toThrow('context changed')
    expect(transport.post).not.toHaveBeenCalled()
  })

  it('discards a response after the active workspace changes', async () => {
    let current = scope()
    transport.get.mockImplementation(async () => {
      current = { ...current, sessionKey: 'different-session' }
      return { data: attention() }
    })
    await expect(getCompliancePendingChangeAttention(() => current)).rejects.toThrow('context changed')
  })

  it('does not issue a request for an already-aborted read', async () => {
    const controller = new AbortController()
    controller.abort()
    await expect(getCompliancePendingChangeAttention(scope, controller.signal)).rejects.toThrow()
    expect(authority.get).not.toHaveBeenCalled()
    expect(transport.get).not.toHaveBeenCalled()
  })

  it('rejects missing source-sync permission before a POST', async () => {
    const current = { ...scope(), permissions: [P.workspaceView, P.sourcesViewHealth] }
    authority.get.mockResolvedValue(access(current))
    await expect(syncComplianceWorkspaceSource(() => current, 'Entra', key)).rejects.toThrow('permission')
    expect(transport.post).not.toHaveBeenCalled()
  })

  it('preserves explicit ProviderSelf routing', async () => {
    const current: ComplianceRequestScope = { ...scope(), target: { kind: 'ProviderSelf', id: target } }
    authority.get.mockResolvedValue(access(current))
    transport.get.mockResolvedValue({ data: { ...health(), targetKind: 'ProviderSelf' } })
    await getComplianceWorkspaceSourceHealth(() => current)
    expect(transport.get.mock.calls[0][0]).toContain(`/ProviderSelf/${target}/sources/health`)
  })

  it('routes delegated source reads to the customer rather than the actor organization', async () => {
    const current: ComplianceRequestScope = {
      ...scope(), accessPath: 'ProviderDelegated', actorOrganizationId: actor, accessGrantId: key,
    }
    authority.get.mockResolvedValue(access(current))
    transport.get.mockResolvedValue({ data: health() })
    await getComplianceWorkspaceSourceHealth(() => current)
    expect(transport.get.mock.calls[0][0]).toContain(`/Organization/${target}/sources/health`)
    expect(transport.get.mock.calls[0][0]).not.toContain(actor)
  })

  it('rejects an attention response for another canonical user', () => {
    expect(() => parseCompliancePendingChangeAttention(
      { ...attention(), userId: actor }, scope(), access(scope()),
    )).toThrow('invalid')
  })

  it('rejects category counts outside the subject permission boundary', () => {
    const current = { ...scope(), permissions: [P.workspaceView, P.changeReviewsView, P.groupsView] }
    expect(() => parseCompliancePendingChangeAttention(attention(), current, access(current))).toThrow('subject scope')
  })

  it('rejects duplicate attention categories', () => {
    const value = attention()
    value.attention.categories = [value.attention.categories[0], value.attention.categories[0]]
    expect(() => parseCompliancePendingChangeAttention(value, scope(), access(scope()))).toThrow('inconsistent')
  })

  it('rejects attention totals that do not match the visible categories', () => {
    const value = attention()
    value.attention.pendingCount = 20
    expect(() => parseCompliancePendingChangeAttention(value, scope(), access(scope()))).toThrow('inconsistent')
  })

  it('rejects a malformed banner scope rather than coercing it to a string', () => {
    const value = attention()
    expect(() => parseCompliancePendingChangeAttention(
      { ...value, attention: { ...value.attention, bannerScope: ['Workspace'] } }, scope(), access(scope()),
    )).toThrow('invalid')
  })

  it('does not elevate source-sync capability from an untrusted response flag', () => {
    const current = { ...scope(), permissions: [P.workspaceView, P.sourcesViewHealth] }
    expect(parseComplianceWorkspaceSourceHealth(health(), current, access(current)).canSync).toBe(false)
  })

  it('rejects duplicate sources and hidden source rows', () => {
    const value = health()
    value.items.push(value.items[0])
    expect(() => parseComplianceWorkspaceSourceHealth(value, scope(), access(scope()))).toThrow('duplicate')
    const hidden = health()
    hidden.items[0].isVisible = false
    expect(() => parseComplianceWorkspaceSourceHealth(hidden, scope(), access(scope()))).toThrow('invalid')
  })

  it('rejects invented schedules on an unconfigured source', () => {
    const value = health()
    value.items[0].isConfigured = false
    expect(() => parseComplianceWorkspaceSourceHealth(value, scope(), access(scope()))).toThrow('inconsistent')
  })

  it('rejects an empty synchronization receipt instead of treating it as success', () => {
    const value = receipt()
    value.result.runs = []
    expect(() => parseComplianceWorkspaceSyncResult(value, scope(), 'Entra')).toThrow('invalid')
  })

  it('rejects a receipt from a different source', () => {
    expect(() => parseComplianceWorkspaceSyncResult(receipt(), scope(), 'Intune')).toThrow('invalid')
  })

  it('preserves failed run status instead of reporting success merely from HTTP 200', () => {
    const value = receipt()
    value.result.runs[0].status = 'Failed'
    expect(parseComplianceWorkspaceSyncResult(value, scope(), 'Entra').result.runs[0].status).toBe('Failed')
  })

  it('binds a request to the complete permission set without depending on permission order', () => {
    const current = scope()
    expect(complianceWorkspaceRuntimeStamp(current)).toBe(
      complianceWorkspaceRuntimeStamp({ ...current, permissions: [...current.permissions].reverse() }),
    )
    expect(complianceWorkspaceRuntimeStamp(current)).not.toBe(
      complianceWorkspaceRuntimeStamp({ ...current, permissions: [P.workspaceView] }),
    )
  })
})
