import overviewNavigationSource from './ComplianceOperationsWorkspacePage.tsx?raw'
import r3ChromeSource from './ComplianceOperationsWorkspaceChrome.tsx?raw'
import { complianceWorkspaceNavigation as r3Navigation } from '../../models/complianceOperationsWorkspaceGuiModel'
import { complianceScopeKey, type ComplianceAccess, type ComplianceRequestScope } from '../../security/complianceOperationsAccess'
import { complianceOperationsPermissions as P } from '../../security/complianceOperationsPermissions'

import {
  describe,
  expect,
  it,
} from 'vitest'

import source
  from './ComplianceOperationsWorkspacePage.tsx?raw'

describe(
  'Compliance Operations Change Review navigation',
  () => {
    it(
      'opens Change Review Center as a subordinate Compliance Operations workspace',
      () => {
    expect(source).toContain('useComplianceWorkspace')
            const current = r3NavigationContext()
            expect(r3Navigation(current.access, current.scope).find(item => item.key === 'changes'))
              .toMatchObject({ label: 'Change Review Center', path: '/compliance/change-reviews', enabled: true })
            expect(r3Navigation(null, current.scope)).toEqual([])
            const denied = r3NavigationContext([P.workspaceView, P.inventoryViewOverview])
            expect(r3Navigation(denied.access, denied.scope).some(item => item.key === 'changes')).toBe(false)
            expect(r3ChromeSource).toMatch(/complianceWorkspaceNavigation\(\s*runtime\.access,\s*runtime\.scope,?\s*\)/)
  },
    )

    it(
      'retains Asset Inventory beside Change Review Center',
      () => {
    expect(source).toContain('complianceInventoryMetricPath')
            const current = r3NavigationContext()
            const entries = r3Navigation(current.access, current.scope)
            const inventory = entries.find(item => item.key === 'inventory')
            expect(inventory).toMatchObject({ label: 'Asset Inventory', enabled: true })
            expect(inventory?.path.split('?')[0]).toBe('/compliance/inventory')
            const keys = entries.filter(item => item.key === 'inventory' || item.key === 'changes').map(item => item.key)
            expect(keys).toEqual(['inventory', 'changes'])
            expect(overviewNavigationSource).toMatch(/onClick=\{\(\)\s*=>\s*navigate\(\s*entry\.path\s*,?\s*\)\s*\}/)
  },
    )
  },
)

function r3NavigationContext(permissions: readonly string[] = [
  P.workspaceView, P.inventoryViewOverview, P.changeReviewsView,
]): { scope: ComplianceRequestScope; access: ComplianceAccess } {
  const id = '10000000-0000-0000-0000-000000000001'
  const scope: ComplianceRequestScope = {
    sessionKey: 'r24r3', target: { kind: 'Organization', id },
    targetOrganizationId: id, actorOrganizationId: id, accessPath: 'DirectMember',
    designation: null, accessGrantId: null, permissions: [...permissions],
  }
  const scopeKey = complianceScopeKey(scope)
  if (!scopeKey) throw new Error('The authorized navigation fixture has no valid scope.')
  const access: ComplianceAccess = {
    scopeKey, target: scope.target, targetName: 'Target', actorOrganizationName: 'Target',
    userId: id, evaluatedAtUtc: '2026-09-22T12:00:00Z',
    grantedPermissions: Object.values(P).filter(permission => permissions.includes(permission)),
    permissionRequirements: Object.fromEntries(Object.values(P).map(permission =>
      [permission, [...new Set([P.workspaceView, permission])]])) as unknown as ComplianceAccess['permissionRequirements'],
  }
  return { scope, access }
}
