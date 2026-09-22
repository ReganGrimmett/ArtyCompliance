import { describe, expect, it } from 'vitest'
import {
  complianceSyncIntentKey, completeComplianceSyncIntent, readComplianceSyncIntent,
  retainComplianceSyncIntent, type SyncIntentStorage,
} from './complianceOperationsSyncIntent'
import type { ComplianceRequestScope } from '../security/complianceOperationsAccess'
import { complianceOperationsPermissions as P } from '../security/complianceOperationsPermissions'

const user = '10000000-0000-0000-0000-000000000001'
const target = '20000000-0000-0000-0000-000000000001'
const request = '30000000-0000-0000-0000-000000000001'
const other = '40000000-0000-0000-0000-000000000001'
const now = '2026-09-22T12:00:00Z'
const scope: ComplianceRequestScope = {
  sessionKey: 'session', target: { kind: 'Organization', id: target },
  targetOrganizationId: target, actorOrganizationId: target,
  accessPath: 'DirectMember', designation: null, accessGrantId: null,
  permissions: [P.workspaceView, P.sourcesViewHealth, P.sourcesSync],
}
function store(): SyncIntentStorage {
  const values = new Map<string, string>()
  return { getItem: key => values.get(key) ?? null, setItem: (key, value) => { values.set(key, value) },
    removeItem: key => { values.delete(key) } }
}
describe('Batch C retained Manual Sync request identity', () => {
  it('persists the request before returning an identity usable for dispatch', () => {
    const storage = store()
    const key = complianceSyncIntentKey(user, scope, 'Entra')
    const intent = retainComplianceSyncIntent(storage, key, () => request, now)
    expect(readComplianceSyncIntent(storage, key)).toEqual(intent)
  })
  it('reuses an unresolved identity instead of issuing a replacement key', () => {
    const storage = store()
    retainComplianceSyncIntent(storage, 'key', () => request, now)
    expect(retainComplianceSyncIntent(storage, 'key', () => other, now).idempotencyKey).toBe(request)
  })
  it('retains retry identity across a workspace session reload for the same principal', () => {
    expect(complianceSyncIntentKey(user, scope, 'Entra'))
      .toBe(complianceSyncIntentKey(user, { ...scope, sessionKey: 'reloaded-session' }, 'Entra'))
  })
  it('isolates principal, target and source coordinates', () => {
    const key = complianceSyncIntentKey(user, scope, 'Entra')
    expect(key).not.toBe(complianceSyncIntentKey(other, scope, 'Entra'))
    expect(key).not.toBe(complianceSyncIntentKey(user, scope, 'Intune'))
    expect(key).not.toBe(complianceSyncIntentKey(user, {
      ...scope, target: { kind: 'Organization', id: other }, targetOrganizationId: other, actorOrganizationId: other,
    }, 'Entra'))
  })
  it('fails closed for malformed retained data instead of discarding it', () => {
    const storage = store()
    storage.setItem('key', '{"version":1,"idempotencyKey":"invalid"}')
    expect(() => retainComplianceSyncIntent(storage, 'key', () => request, now)).toThrow()
    expect(storage.getItem('key')).toContain('invalid')
  })
  it('fails closed when browser storage rejects the write', () => {
    const storage: SyncIntentStorage = { getItem: () => null, setItem: () => { throw new Error('Denied') }, removeItem: () => undefined }
    expect(() => retainComplianceSyncIntent(storage, 'key', () => request, now)).toThrow('Denied')
  })
  it('removes only the exact resolved request identity', () => {
    const storage = store()
    const intent = retainComplianceSyncIntent(storage, 'key', () => request, now)
    expect(() => completeComplianceSyncIntent(storage, 'key', { ...intent, idempotencyKey: other })).toThrow()
    expect(readComplianceSyncIntent(storage, 'key')?.idempotencyKey).toBe(request)
    completeComplianceSyncIntent(storage, 'key', intent)
    expect(readComplianceSyncIntent(storage, 'key')).toBeNull()
  })
  it('rejects unauthorized scope, empty request identities and unsafe source path segments', () => {
    expect(() => complianceSyncIntentKey(user, { ...scope, permissions: [] }, 'Entra'))
      .toThrow('A canonical user and authorized target are required for banner preferences.')
    expect(() => retainComplianceSyncIntent(store(), 'key', () => '00000000-0000-0000-0000-000000000000', now)).toThrow()
    expect(() => complianceSyncIntentKey(user, scope, '../other')).toThrow()
  })
})
