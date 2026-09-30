import { describe, expect, it } from 'vitest'
import {
  complianceInventoryAreaDefinitions,
  isComplianceInventoryArea,
  parseComplianceInventoryQueryState,
} from './complianceOperationsInventoryWorkspaceModel'
import { complianceInventoryDetailDefinition } from './complianceOperationsInventoryDetailModel'
import {
  complianceOperationsPermissions,
  isComplianceOperationsPermission,
} from '../security/complianceOperationsPermissions'
import { requirements } from '../security/complianceOperationsAccessFixtures'

describe('Deferred integration retirement boundaries', () => {
  it('preserves every remaining Asset Inventory area', () => {
    expect(complianceInventoryAreaDefinitions.map(value => value.key)).toEqual([
      'overview',
      'users',
      'devices',
      'groups',
      'privileged-access',
      'service-accounts',
      'software',
    ])
  })

  it('does not route a retired inventory area to a removed API', () => {
    expect(isComplianceInventoryArea('sharepoint')).toBe(false)
    expect(
      parseComplianceInventoryQueryState(new URLSearchParams('area=sharepoint')).area,
    ).toBe('overview')
  })

  it('removes retired User and Group tabs while keeping their other views', () => {
    for (const area of ['users', 'groups'] as const) {
      const tabs = complianceInventoryDetailDefinition(area).tabs.map(value => value.key)
      expect(tabs).not.toContain('sharepoint-access')
      expect(tabs).toContain('overview')
      expect(tabs).toContain('source-details')
      expect(tabs).toContain(area === 'users' ? 'privileged-access' : 'privileged-assignments')
    }
  })

  it('rejects the retired permission without removing other canonical permissions', () => {
    expect(isComplianceOperationsPermission('compliance.operations.inventory.sharepoint.view'))
      .toBe(false)
    expect(Object.values(complianceOperationsPermissions)).toHaveLength(97)
    expect(isComplianceOperationsPermission(complianceOperationsPermissions.usersView)).toBe(true)
    expect(isComplianceOperationsPermission(complianceOperationsPermissions.sourcesConfigure)).toBe(true)
  })

  it('keeps complete fail-closed requirements for all remaining registered permissions', () => {
    expect(Object.keys(requirements()).sort())
      .toEqual(Object.values(complianceOperationsPermissions).sort())
  })
})
