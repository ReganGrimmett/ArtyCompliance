import { describe, expect, it } from 'vitest'
import {
  complianceBannerLocation, complianceInventoryMetricPath, complianceNavigationSelected,
  complianceWorkspaceNavigation, isComplianceOperationsLocation, complianceDateLabel,
  complianceSourceLabel, complianceSourceStatusLabel,
} from './complianceOperationsWorkspaceGuiModel'
import {
  complianceScopeKey, type ComplianceAccess, type ComplianceRequestScope,
} from '../security/complianceOperationsAccess'
import { complianceOperationsPermissions as P } from '../security/complianceOperationsPermissions'

const target = '10000000-0000-0000-0000-000000000001'
function scope(): ComplianceRequestScope {
  return { sessionKey: 'session', target: { kind: 'Organization', id: target },
    targetOrganizationId: target, actorOrganizationId: target, accessPath: 'DirectMember',
    designation: null, accessGrantId: null,
    permissions: [...Object.values(P), 'finding.view', 'work.view', 'poam.view'] }
}
function access(current: ComplianceRequestScope): ComplianceAccess {
  return { scopeKey: complianceScopeKey(current)!, target: current.target, targetName: 'Target',
    actorOrganizationName: 'Target', userId: target, evaluatedAtUtc: '2026-09-22T12:00:00Z',
    grantedPermissions: Object.values(P).filter(permission => current.permissions.includes(permission)),
    permissionRequirements: Object.fromEntries(Object.values(P).map(permission =>
      [permission, [...new Set([P.workspaceView, permission])]])) as unknown as ComplianceAccess['permissionRequirements'] }
}

describe('Batch C canonical workspace navigation and metric links', () => {
  it('requires resolved live workspace authority before showing sections', () => {
    expect(complianceWorkspaceNavigation(null, scope())).toEqual([])
    expect(complianceWorkspaceNavigation(access(scope()), null)).toEqual([])
  })
  it('rejects access projected for another session', () => {
    expect(complianceWorkspaceNavigation(access(scope()), { ...scope(), sessionKey: 'other' })).toEqual([])
  })
  it('provides seven intended section entries without adding Settings', () => {
    expect(complianceWorkspaceNavigation(access(scope()), scope()).map(item => item.key))
      .toEqual(['overview', 'inventory', 'changes', 'tasks', 'findings', 'vulnerability', 'scheduled-reviews'])
  })
  it('uses the canonical Tasks workspace as a production destination', () => {
    const item = complianceWorkspaceNavigation(access(scope()), scope()).find(entry => entry.key === 'tasks')!
    expect(item.enabled).toBe(true)
    expect(item.path).toBe('/compliance/tasks')
    expect(item.unavailableReason).toBeUndefined()
  })
  it('uses work.view rather than assessment.view to present the Tasks dependency', () => {
    const current = { ...scope(), permissions: scope().permissions.filter(value => value !== 'work.view') }
    expect(complianceWorkspaceNavigation(access(current), current).some(item => item.key === 'tasks')).toBe(false)
  })
  it('selects an authorized inventory area when dashboard permission is absent', () => {
    const current = { ...scope(), permissions: [P.workspaceView, P.devicesView] }
    const items = complianceWorkspaceNavigation(access(current), current)
    expect(items.map(item => item.key)).toEqual(['inventory'])
    expect(new URLSearchParams(items[0].path.split('?')[1]).get('area')).toBe('devices')
  })
  it('uses the canonical Findings and POA&M workspace while preserving legacy deep-link selection', () => {
    const item = complianceWorkspaceNavigation(access(scope()), scope()).find(entry => entry.key === 'findings')!
    expect(item.path).toBe('/compliance/findings')
    expect(complianceNavigationSelected(item, '/findings/record')).toBe(true)
    expect(complianceNavigationSelected(item, '/poam')).toBe(true)
  })
  it('retains explicit provider-self permission boundaries', () => {
    const current: ComplianceRequestScope = { ...scope(), target: { kind: 'ProviderSelf', id: target },
      permissions: [P.workspaceView, P.devicesView] }
    expect(complianceWorkspaceNavigation(access(current), current)).toEqual([])
  })
  it('does not treat similarly prefixed routes as Compliance Operations', () => {
    expect(isComplianceOperationsLocation('/compliance-extra')).toBe(false)
    expect(isComplianceOperationsLocation('/findings-malicious')).toBe(false)
    expect(isComplianceOperationsLocation('/compliance/inventory/users/record')).toBe(true)
  })
  it('maps legacy deep links into canonical Compliance Operations workspaces', () => {
    expect(complianceBannerLocation('/findings/record')).toBe('/compliance/findings')
    expect(complianceBannerLocation('/poam')).toBe('/compliance/findings')
    expect(complianceBannerLocation('/settings/workspaces/compliance-operations')).toBe('/compliance/settings')
  })
  it('encodes the canonical operating-system filter without changing target coordinates', () => {
    const path = complianceInventoryMetricPath('devices', { operatingSystems: 'Windows 11 & later' })
    const params = new URLSearchParams(path.split('?')[1])
    expect(params.get('area')).toBe('devices')
    expect(params.get('operatingSystems')).toBe('Windows 11 & later')
    expect(params.has('targetId')).toBe(false)
  })
  it('uses actual software governance and service-account detection filters', () => {
    const software = new URLSearchParams(complianceInventoryMetricPath('software', { governanceStatuses: 'ReviewRequired' }).split('?')[1])
    const accounts = new URLSearchParams(complianceInventoryMetricPath('service-accounts', { detectionStatuses: 'Candidate' }).split('?')[1])
    expect(software.get('governanceStatuses')).toBe('ReviewRequired')
    expect(accounts.get('detectionStatuses')).toBe('Candidate')
  })
  it('rejects filter injection by using the existing inventory serializer allowlist', () => {
    expect(complianceInventoryMetricPath('devices', { targetId: 'other', permissions: 'all' })).not.toContain('other')
  })
  it('does not convert a missing or malformed timestamp into a success time', () => {
    expect(complianceDateLabel(null)).toBe('Not available')
    expect(complianceDateLabel('invalid')).toBe('Not available')
  })
  it('keeps future source names while presenting known sources readably', () => {
    expect(complianceSourceLabel('Entra')).toBe('Microsoft Entra')
    expect(complianceSourceLabel('CustomSource')).toBe('CustomSource')
    expect(complianceSourceStatusLabel('NotConfigured')).toBe('Not configured')
  })
  it('does not select the Overview tab for every nested workspace page', () => {
    const item = complianceWorkspaceNavigation(access(scope()), scope())[0]
    expect(complianceNavigationSelected(item, '/compliance')).toBe(true)
    expect(complianceNavigationSelected(item, '/compliance/inventory')).toBe(false)
  })
})
