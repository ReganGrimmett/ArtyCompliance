import { describe, expect, it } from 'vitest'
import layout from '../../components/layout/AppLayout.tsx?raw'
import router from '../../app/router.tsx?raw'
import provider from './WorkspaceSettingsProvider.tsx?raw'
import registry from './workspaceSettingsRegistry.ts?raw'
import settings from './SettingsPage.tsx?raw'
import navigation from './WorkspaceSettingsNavigation.tsx?raw'
import local from '../compliance/components/workspace/ComplianceOperationsSettingsWorkspacePage.tsx?raw'
import home from '../compliance/components/workspace/ComplianceOperationsWorkspacePage.tsx?raw'

describe('Shared workspace settings integration', () => {
  it('mounts one catalog provider without replacing the Arty session or workspace remount key', () => {
    expect(layout.match(/<WorkspaceSettingsProvider>/g)).toHaveLength(1)
    expect(layout).toContain("key={workspaceSessionKey ?? 'no-workspace'}")
    expect(layout).toContain('settingsCatalog.entries.length > 0')
  })
  it('keeps central registration separate from configuration persistence', () => {
    expect(router).toContain("path: 'settings/workspaces/:workspaceKey'")
    expect(registry).toContain('getComplianceOperationsAccess(readScope, signal)')
    expect(registry).toContain('canComplianceOperation(access, currentScope, section.viewPermission)')
    expect(registry).toContain('canComplianceOperation(access, currentScope, section.managePermission)')
    expect(registry).not.toContain('apiClient.put')
    expect(provider).not.toContain('localStorage')
  })
  it('keeps ordinary administration restricted while allowing authorized workspace settings', () => {
    expect(settings).toContain('hasPermission(permissions, artyPermissions.organizationManage)')
    expect(settings).toContain('{canAdminister && (')
    expect(settings).toContain('<WorkspaceSettingsDirectory />')
    expect(navigation).toContain('if (catalog.entries.length > 0) return children')
    expect(navigation).toContain('to="/access-denied"')
  })
  it('uses shared semantic actions on the inspected Compliance Operations surfaces', () => {
    expect(home).toContain('<ArtyActionButton intent="navigate"')
    expect(local).toContain('<ArtyActionButton intent="back"')
    expect(home).toContain(
      'aria-label="Compliance Operations primary navigation"',
    )
    expect(home).toMatch(
      /<Button[\s>]/,
    )
    expect(local).not.toMatch(/<Button[\s>]/)
  })
  it('adds help without replacing the canonical editor or its concurrency binding', () => {
    expect(local).toContain('<SettingHelp metadata={complianceSettingHelp(selectedKey)} />')
    expect(local).toContain('selectedSection.canManage')
    expect(local).toContain('selectedSection.concurrencyToken')
    expect(local).toContain('<ComplianceOperationsSettingsStructuredEditor')
    expect(local).toContain('<SectionSummary')
  })
  it('cancels old authorization reads and masks stale presentation state', () => {
    expect(provider).toContain('controller.abort()')
    expect(provider).toContain('resolved?.requestKey === requestKey')
    expect(provider).toContain('workspaceSettingsSessionIdentity(readSession()) !== identity')
    expect(provider).toContain('entries: []')
  })
})
