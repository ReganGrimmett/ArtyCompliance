import type { ComplianceRequestScope } from '../security/complianceOperationsAccess'
import { complianceScopeKey } from '../security/complianceOperationsAccess'
import type { PendingChangeBannerScope } from '../../../services/api/complianceOperationsWorkspaceRuntime'
import {
  defaultComplianceChangeReviewQueryState, isComplianceChangeReviewCategory,
  serializeComplianceChangeReviewQueryState,
} from './complianceOperationsChangeReviewWorkspaceModel'

/** This is a filtered view of canonical Change Reviews, not a second review queue. */
export function pendingChangeReviewPath(category?: string): string {
  if (category !== undefined && !isComplianceChangeReviewCategory(category))
    throw new Error('Unsupported Change Review category.')
  const params = serializeComplianceChangeReviewQueryState({
    ...defaultComplianceChangeReviewQueryState,
    statuses: ['Pending'],
    categories: category === undefined ? [] : [category],
  })
  return `/compliance/change-reviews?${params.toString()}`
}

export function showPendingChangeBanner(
  policy: PendingChangeBannerScope, pathname: string, pendingCount: number,
): boolean {
  if (!Number.isSafeInteger(pendingCount) || pendingCount < 1) return false
  const inWorkspace = pathname === '/compliance' || pathname.startsWith('/compliance/')
  return inWorkspace && (policy === 'Workspace' ||
    (policy === 'OverviewOnly' && (pathname === '/compliance' || pathname === '/compliance/')))
}

/** The local preference contains only collapsed state. Policy remains target-owned server configuration. */
export function pendingChangePreferenceKey(
  userId: string, scope: ComplianceRequestScope,
): string {
  if (!/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(userId) ||
      userId === '00000000-0000-0000-0000-000000000000' || !complianceScopeKey(scope))
    throw new Error('A canonical user and authorized target are required for banner preferences.')

  return 'arty.compliance.pendingChangeBanner.v1:' + JSON.stringify([
    userId.toLowerCase(), scope.target.kind, scope.target.id.toLowerCase(),
    scope.actorOrganizationId?.toLowerCase(), scope.accessPath, scope.designation,
    scope.accessGrantId?.toLowerCase() ?? null,
  ])
}

export function parsePendingChangeCollapsedPreference(value: string | null): boolean {
  if (value === null) return false
  try {
    const parsed: unknown = JSON.parse(value)
    return typeof parsed === 'object' && parsed !== null &&
      'version' in parsed && parsed.version === 1 &&
      'collapsed' in parsed && parsed.collapsed === true
  } catch { return false }
}
