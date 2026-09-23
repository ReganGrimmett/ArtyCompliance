import { artyPermissions } from '../../../auth/permissions'
import {
  canComplianceOperation, type ComplianceAccess, type ComplianceRequestScope,
} from '../security/complianceOperationsAccess'
import { complianceOperationsPermissions as P } from '../security/complianceOperationsPermissions'
import {
  complianceInventoryAreaDefinitions, defaultComplianceInventoryQueryState,
  serializeComplianceInventoryQueryState, type ComplianceInventoryArea,
} from './complianceOperationsInventoryWorkspaceModel'

export type ComplianceNavigationEntry = Readonly<{
  key: string
  label: string
  path: string
  enabled: boolean
  unavailableReason?: string
}>
const within = (pathname: string, root: string) =>
  pathname === root || pathname.startsWith(`${root}/`)

export function isComplianceOperationsLocation(pathname: string): boolean {
  return ['/compliance', '/findings', '/poam', '/tasks'].some(root => within(pathname, root)) ||
    pathname === '/settings/workspaces/compliance-operations'
}

/** Existing Finding/POA&M deep links stay valid. This maps presentation scope only. */
export function complianceBannerLocation(pathname: string): string {
  if (within(pathname, '/compliance')) return pathname
  if (within(pathname, '/findings')) return '/compliance/findings'
  if (within(pathname, '/poam')) return '/compliance/poam'
  if (within(pathname, '/tasks')) return '/compliance/tasks'
  if (pathname === '/settings/workspaces/compliance-operations') return '/compliance/settings'
  return pathname
}

export function complianceInventoryMetricPath(
  area: ComplianceInventoryArea,
  filters: Readonly<Record<string, string>> = {},
  pendingReviewOnly = false,
): string {
  const params = serializeComplianceInventoryQueryState({
    ...defaultComplianceInventoryQueryState(area), filters, pendingReviewOnly,
  })
  return `/compliance/inventory?${params.toString()}`
}

export function complianceWorkspaceNavigation(
  access: ComplianceAccess | null, scope: ComplianceRequestScope | null,
): readonly ComplianceNavigationEntry[] {
  if (!scope || !canComplianceOperation(access, scope, P.workspaceView)) return []
  const can = (permission: string) => canComplianceOperation(access, scope, permission)
  const entries: ComplianceNavigationEntry[] = []
  if (can(P.inventoryViewOverview))
    entries.push({ key: 'overview', label: 'Overview', path: '/compliance', enabled: true })
  const area = complianceInventoryAreaDefinitions.find(item => can(item.permission))
  if (area)
    entries.push({ key: 'inventory', label: 'Asset Inventory',
      path: complianceInventoryMetricPath(area.key), enabled: true })
  if (can(P.changeReviewsView))
    entries.push({ key: 'changes', label: 'Change Review Center',
      path: '/compliance/change-reviews', enabled: true })
  // Explicit later-roadmap dependency: Batch H replaces the captured preview-only Tasks page.
  // Do not mount taskWorkspacePreview or fabricate a production task queue.
  if (scope.permissions.includes(artyPermissions.workView))
    entries.push({ key: 'tasks', label: 'Tasks / My Tasks', path: '/tasks', enabled: false,
      unavailableReason: 'The canonical Tasks workspace is not available in this build.' })
  if (scope.permissions.includes(artyPermissions.findingView) || scope.permissions.includes('poam.view'))
    entries.push({ key: 'findings', label: 'Findings / POA&M',
      path: scope.permissions.includes(artyPermissions.findingView) ? '/findings' : '/poam',
      enabled: true })
  if (can(P.vulnerabilityViewShell))
    entries.push({ key: 'vulnerability', label: 'Vulnerability Management',
      path: '/compliance/vulnerabilities', enabled: true })
  if (can(P.scheduledReviewsView))
    entries.push({ key: 'scheduled-reviews', label: 'Scheduled reviews',
      path: '/compliance/scheduled-reviews', enabled: true })
  return entries
}

export function complianceNavigationSelected(entry: ComplianceNavigationEntry, pathname: string): boolean {
  if (entry.key === 'overview') return pathname === '/compliance' || pathname === '/compliance/'
  if (entry.key === 'findings') return within(pathname, '/findings') || within(pathname, '/poam')
  return within(pathname, entry.path.split('?')[0])
}

export function complianceDateLabel(value: string | null | undefined): string {
  if (!value || !Number.isFinite(Date.parse(value))) return 'Not available'
  return new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(value))
}

export function complianceSourceLabel(source: string): string {
  const labels: Readonly<Record<string, string>> = {
    Entra: 'Microsoft Entra', Intune: 'Microsoft Intune', Defender: 'Microsoft Defender',
    Azure: 'Microsoft Azure', SharePoint: 'SharePoint',
  }
  return labels[source] ?? source
}

export function complianceSourceStatusLabel(status: string): string {
  return status === 'NotConfigured' ? 'Not configured' : status
}
