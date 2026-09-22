import { apiClient } from './client'
import { getComplianceOperationsAccess } from './complianceOperationsAccess'
import {
  canComplianceOperation, canComplianceSubject, complianceScopeKey,
  type ComplianceAccess, type ComplianceRequestScope,
} from '../../features/compliance/security/complianceOperationsAccess'
import { complianceOperationsPermissions as P } from '../../features/compliance/security/complianceOperationsPermissions'

export type PendingChangeBannerScope = 'Workspace' | 'OverviewOnly'
export type CompliancePendingChangeCategory = Readonly<{
  categoryKey: string
  displayName: string
  pendingCount: number
}>
export type CompliancePendingChangeAttentionResult = Readonly<{
  targetKind: ComplianceRequestScope['target']['kind']
  targetId: string
  userId: string
  attention: Readonly<{
    evaluatedAtUtc: string
    bannerScope: PendingChangeBannerScope
    pendingCount: number
    oldestPendingAtUtc: string | null
    categories: readonly CompliancePendingChangeCategory[]
  }>
}>
export type ComplianceWorkspaceSource = Readonly<{
  sourceKey: string
  isVisible: boolean
  isConfigured: boolean
  status: string
  lastSuccessfulSyncAtUtc: string | null
  lastEventReceivedAtUtc: string | null
  lastAttemptAtUtc: string | null
  lastFailureAtUtc: string | null
  lastReconciliationAtUtc: string | null
  effectiveStaleAfterHours: number
  reconciliationEveryHours: number
  nextReconciliationAtUtc: string | null
  consecutiveFailures: number
  isReconciliationDue: boolean
  capabilityLimitationCodes: readonly string[]
}>
export type ComplianceWorkspaceSourceHealth = Readonly<{
  targetKind: ComplianceRequestScope['target']['kind']
  targetId: string
  evaluatedAtUtc: string
  canSync: boolean
  items: readonly ComplianceWorkspaceSource[]
}>
export type ComplianceWorkspaceSyncRun = Readonly<{
  syncRunId: string
  scopeKey: string
  mode: string
  status: string
  wasReplay: boolean
  capabilityLimitationCode: string | null
}>
export type ComplianceWorkspaceSyncResult = Readonly<{
  targetKind: ComplianceRequestScope['target']['kind']
  targetId: string
  result: Readonly<{
    sourceKey: string
    requestedMode: string
    effectiveMode: string
    runs: readonly ComplianceWorkspaceSyncRun[]
  }>
}>
type ReadScope = () => ComplianceRequestScope | null
type JsonObject = Record<string, unknown>

const nonEmptyGuid = (value: unknown): value is string =>
  typeof value === 'string' &&
  /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(value) &&
  value !== '00000000-0000-0000-0000-000000000000'
const isObject = (value: unknown): value is JsonObject =>
  value !== null && typeof value === 'object' && !Array.isArray(value)
const isCount = (value: unknown): value is number =>
  typeof value === 'number' && Number.isSafeInteger(value) && value >= 0
const isText = (value: unknown): value is string =>
  typeof value === 'string' && value.trim().length > 0 && value.length <= 250
const isDate = (value: unknown): value is string =>
  typeof value === 'string' && Number.isFinite(Date.parse(value))
const isNullableDate = (value: unknown): value is string | null =>
  value === null || isDate(value)
const isSourceKey = (value: unknown): value is string =>
  typeof value === 'string' && /^[A-Za-z][A-Za-z0-9.-]{0,79}$/.test(value)

export function complianceWorkspaceRuntimeStamp(scope: ComplianceRequestScope | null): string | null {
  if (!scope) return null
  const key = complianceScopeKey(scope)
  return key ? JSON.stringify([key, [...scope.permissions].sort()]) : null
}

function requireLive(readScope: ReadScope, stamp: string, signal?: AbortSignal) {
  const live = readScope()
  if (signal?.aborted || !live || complianceWorkspaceRuntimeStamp(live) !== stamp)
    throw new Error('The Compliance Operations security context changed. Reload before continuing.')
  return live
}

async function authorize(readScope: ReadScope, permission: string, signal?: AbortSignal) {
  const issued = readScope()
  const stamp = complianceWorkspaceRuntimeStamp(issued)
  if (!issued || !stamp || signal?.aborted)
    throw new Error('An authorized Compliance Operations target is required.')

  const access = await getComplianceOperationsAccess(readScope, signal)
  const live = requireLive(readScope, stamp, signal)
  if (!canComplianceOperation(access, live, permission))
    throw new Error('The required Compliance Operations permission is unavailable.')
  return { issued, stamp, access }
}

function targetResponse(value: unknown, scope: ComplianceRequestScope): JsonObject {
  if (!isObject(value) || value.targetKind !== scope.target.kind ||
      !nonEmptyGuid(value.targetId) ||
      value.targetId.toLowerCase() !== scope.target.id.toLowerCase())
    throw new Error('The Compliance Operations response does not match the requested target.')
  return value
}

function base(scope: ComplianceRequestScope) {
  return `/api/compliance-operations/targets/${encodeURIComponent(scope.target.kind)}/${encodeURIComponent(scope.target.id)}`
}

export function parseCompliancePendingChangeAttention(
  value: unknown, scope: ComplianceRequestScope, access: ComplianceAccess,
): CompliancePendingChangeAttentionResult {
  const root = targetResponse(value, scope)
  const attention = root.attention
  if (!nonEmptyGuid(root.userId) || root.userId.toLowerCase() !== access.userId.toLowerCase() ||
      !isObject(attention) || !isDate(attention.evaluatedAtUtc) ||
      (attention.bannerScope !== 'Workspace' && attention.bannerScope !== 'OverviewOnly') ||
      !isCount(attention.pendingCount) || !isNullableDate(attention.oldestPendingAtUtc) ||
      !Array.isArray(attention.categories))
    throw new Error('The pending-change attention response is invalid.')

  const categories: CompliancePendingChangeCategory[] = attention.categories.map((item: unknown) => {
    if (!isObject(item) || !isText(item.categoryKey) || !isText(item.displayName) ||
        !isCount(item.pendingCount) || item.pendingCount === 0 ||
        !canComplianceSubject(access, scope, P.changeReviewsView, item.categoryKey))
      throw new Error('A pending-change category is invalid or outside the authorized subject scope.')
    return { categoryKey: item.categoryKey, displayName: item.displayName, pendingCount: item.pendingCount }
  })
  if (new Set(categories.map(item => item.categoryKey)).size !== categories.length ||
      categories.reduce((total, item) => total + item.pendingCount, 0) !== attention.pendingCount ||
      (attention.pendingCount === 0) !== (attention.oldestPendingAtUtc === null))
    throw new Error('The pending-change attention totals are inconsistent.')

  return {
    targetKind: scope.target.kind, targetId: scope.target.id, userId: root.userId,
    attention: {
      evaluatedAtUtc: attention.evaluatedAtUtc,
      bannerScope: attention.bannerScope as PendingChangeBannerScope,
      pendingCount: attention.pendingCount,
      oldestPendingAtUtc: attention.oldestPendingAtUtc,
      categories,
    },
  }
}

export function parseComplianceWorkspaceSourceHealth(
  value: unknown, scope: ComplianceRequestScope, access: ComplianceAccess,
): ComplianceWorkspaceSourceHealth {
  const root = targetResponse(value, scope)
  if (!isDate(root.evaluatedAtUtc) || typeof root.canSync !== 'boolean' || !Array.isArray(root.items))
    throw new Error('The source-health response is invalid.')

  const items: ComplianceWorkspaceSource[] = root.items.map((item: unknown) => {
    if (!isObject(item) || !isSourceKey(item.sourceKey) || item.isVisible !== true ||
        typeof item.isConfigured !== 'boolean' || !isText(item.status) ||
        !isNullableDate(item.lastSuccessfulSyncAtUtc) || !isNullableDate(item.lastEventReceivedAtUtc) ||
        !isNullableDate(item.lastAttemptAtUtc) || !isNullableDate(item.lastFailureAtUtc) ||
        !isNullableDate(item.lastReconciliationAtUtc) || !isNullableDate(item.nextReconciliationAtUtc) ||
        !isCount(item.consecutiveFailures) || typeof item.isReconciliationDue !== 'boolean' ||
        !isCount(item.effectiveStaleAfterHours) || item.effectiveStaleAfterHours < 1 ||
        item.effectiveStaleAfterHours > 8760 || !isCount(item.reconciliationEveryHours) ||
        item.reconciliationEveryHours < 1 || item.reconciliationEveryHours > 720)
      throw new Error('A source-health item is invalid.')

    const limitations: unknown = item.capabilityLimitationCodes ?? []
    if (!Array.isArray(limitations) || !limitations.every(isText) ||
        new Set(limitations).size !== limitations.length ||
        (!item.isConfigured && (item.nextReconciliationAtUtc !== null || item.isReconciliationDue)))
      throw new Error('Source capability or scheduling state is inconsistent.')

    return {
      sourceKey: item.sourceKey, isVisible: true, isConfigured: item.isConfigured, status: item.status,
      lastSuccessfulSyncAtUtc: item.lastSuccessfulSyncAtUtc, lastEventReceivedAtUtc: item.lastEventReceivedAtUtc,
      lastAttemptAtUtc: item.lastAttemptAtUtc, lastFailureAtUtc: item.lastFailureAtUtc,
      lastReconciliationAtUtc: item.lastReconciliationAtUtc,
      effectiveStaleAfterHours: item.effectiveStaleAfterHours, reconciliationEveryHours: item.reconciliationEveryHours,
      nextReconciliationAtUtc: item.nextReconciliationAtUtc, consecutiveFailures: item.consecutiveFailures,
      isReconciliationDue: item.isReconciliationDue, capabilityLimitationCodes: limitations,
    }
  })
  if (new Set(items.map(item => item.sourceKey.toLowerCase())).size !== items.length)
    throw new Error('The source-health response contains duplicate sources.')

  return {
    targetKind: scope.target.kind, targetId: scope.target.id, evaluatedAtUtc: root.evaluatedAtUtc,
    canSync: root.canSync && canComplianceOperation(access, scope, P.sourcesSync), items,
  }
}

export function parseComplianceWorkspaceSyncResult(
  value: unknown, scope: ComplianceRequestScope, requestedSource: string,
): ComplianceWorkspaceSyncResult {
  const root = targetResponse(value, scope)
  const result = root.result
  if (!isObject(result) || !isSourceKey(result.sourceKey) ||
      result.sourceKey.toLowerCase() !== requestedSource.toLowerCase() ||
      result.requestedMode !== 'Manual' || !isText(result.effectiveMode) ||
      !Array.isArray(result.runs) || result.runs.length === 0)
    throw new Error('The source synchronization receipt is invalid.')

  const runs: ComplianceWorkspaceSyncRun[] = result.runs.map((run: unknown) => {
    if (!isObject(run) || !nonEmptyGuid(run.syncRunId) || !isText(run.scopeKey) ||
        !isText(run.mode) || !isText(run.status) || typeof run.wasReplay !== 'boolean' ||
        (run.capabilityLimitationCode != null && !isText(run.capabilityLimitationCode)))
      throw new Error('A source synchronization run receipt is invalid.')
    return {
      syncRunId: run.syncRunId, scopeKey: run.scopeKey, mode: run.mode, status: run.status,
      wasReplay: run.wasReplay, capabilityLimitationCode: (run.capabilityLimitationCode as string | null | undefined) ?? null,
    }
  })
  if (new Set(runs.map(run => run.syncRunId.toLowerCase())).size !== runs.length)
    throw new Error('The source synchronization receipt contains duplicate run identities.')

  return { targetKind: scope.target.kind, targetId: scope.target.id,
    result: { sourceKey: result.sourceKey, requestedMode: 'Manual', effectiveMode: result.effectiveMode, runs } }
}

export async function getCompliancePendingChangeAttention(readScope: ReadScope, signal?: AbortSignal) {
  const { issued, stamp, access } = await authorize(readScope, P.changeReviewsView, signal)
  const response = await apiClient.get<unknown>(`${base(issued)}/attention`, { signal })
  const live = requireLive(readScope, stamp, signal)
  return parseCompliancePendingChangeAttention(response.data, live, access)
}

/** Refresh reads persisted Arty state; it never calls the external-source dispatcher. */
export async function getComplianceWorkspaceSourceHealth(readScope: ReadScope, signal?: AbortSignal) {
  const { issued, stamp, access } = await authorize(readScope, P.sourcesViewHealth, signal)
  const response = await apiClient.get<unknown>(`${base(issued)}/sources/health`, { signal })
  const live = requireLive(readScope, stamp, signal)
  return parseComplianceWorkspaceSourceHealth(response.data, live, access)
}

/** The caller retains this key for any explicit retry after an uncertain result.
 * No automatic retry or replacement key is generated here. */
export async function syncComplianceWorkspaceSource(
  readScope: ReadScope, sourceKey: string, idempotencyKey: string, signal?: AbortSignal,
) {
  if (!isSourceKey(sourceKey) || !nonEmptyGuid(idempotencyKey))
    throw new Error('A source and non-empty synchronization idempotency key are required.')
  const { issued, stamp } = await authorize(readScope, P.sourcesSync, signal)
  requireLive(readScope, stamp, signal)
  const response = await apiClient.post<unknown>(
    `${base(issued)}/sources/${encodeURIComponent(sourceKey)}/sync`, { idempotencyKey }, { signal },
  )
  const live = requireLive(readScope, stamp, signal)
  return parseComplianceWorkspaceSyncResult(response.data, live, sourceKey)
}
