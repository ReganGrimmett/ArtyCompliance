import type { ComplianceRequestScope } from '../security/complianceOperationsAccess'
import { pendingChangePreferenceKey } from './complianceOperationsAttentionModel'

export type SyncIntent = Readonly<{ version: 1; idempotencyKey: string; startedAtUtc: string }>
export type SyncIntentStorage = Pick<Storage, 'getItem' | 'setItem' | 'removeItem'>
const validId = (value: unknown): value is string =>
  typeof value === 'string' && /^[0-9a-f]{8}-(?:[0-9a-f]{4}-){3}[0-9a-f]{12}$/i.test(value) &&
  value !== '00000000-0000-0000-0000-000000000000'

export function complianceSyncIntentKey(userId: string, scope: ComplianceRequestScope, sourceKey: string): string {
  if (!/^[A-Za-z][A-Za-z0-9.-]{0,79}$/.test(sourceKey)) throw new Error('Invalid source.')
  return pendingChangePreferenceKey(userId, scope).replace('pendingChangeBanner.v1', 'manualSyncIntent.v1') +
    ':' + sourceKey.toLowerCase()
}

export function readComplianceSyncIntent(storage: SyncIntentStorage, key: string): SyncIntent | null {
  const raw = storage.getItem(key)
  if (raw === null) return null
  const value: unknown = JSON.parse(raw)
  if (typeof value !== 'object' || value === null ||
      !('version' in value) || value.version !== 1 ||
      !('idempotencyKey' in value) || !validId(value.idempotencyKey) ||
      !('startedAtUtc' in value) || typeof value.startedAtUtc !== 'string' ||
      !Number.isFinite(Date.parse(value.startedAtUtc)))
    throw new Error('The retained synchronization request is invalid. No new request was started.')
  return value as SyncIntent
}

/** Persist before dispatch. A retry, reload or uncertain response must not silently create a new key. */
export function retainComplianceSyncIntent(
  storage: SyncIntentStorage, key: string, createId: () => string, now: string,
): SyncIntent {
  const previous = readComplianceSyncIntent(storage, key)
  if (previous) return previous
  const idempotencyKey = createId()
  if (!validId(idempotencyKey) || !Number.isFinite(Date.parse(now))) throw new Error('Invalid synchronization request.')
  const next: SyncIntent = { version: 1, idempotencyKey, startedAtUtc: now }
  storage.setItem(key, JSON.stringify(next))
  const retained = readComplianceSyncIntent(storage, key)
  if (retained?.idempotencyKey !== idempotencyKey) throw new Error('The synchronization request could not be retained.')
  return retained
}

export function completeComplianceSyncIntent(storage: SyncIntentStorage, key: string, intent: SyncIntent): void {
  const current = readComplianceSyncIntent(storage, key)
  if (current && current.idempotencyKey !== intent.idempotencyKey)
    throw new Error('A different synchronization request is retained; it was not removed.')
  storage.removeItem(key)
}
