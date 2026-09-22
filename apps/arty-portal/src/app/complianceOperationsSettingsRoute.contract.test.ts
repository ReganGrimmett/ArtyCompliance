import { describe, expect, it } from 'vitest'
import routerSource from './router.tsx?raw'
import workspaceSource from '../features/compliance/components/workspace/ComplianceOperationsWorkspacePage.tsx?raw'
import settingsSource from '../features/compliance/components/workspace/ComplianceOperationsSettingsWorkspacePage.tsx?raw'
import registrySource from '../features/settings/workspaceSettingsRegistry.ts?raw'

describe('Compliance Operations settings routing contract', () => {
  it('retains the existing canonical local settings route and editor', () => {
    expect(routerSource).toContain("path: 'compliance/settings'")
    expect(routerSource).toContain('<ComplianceOperationsSettingsWorkspacePage />')
  })

  it('protects local settings with the existing workspace guard', () => {
    const index = routerSource.indexOf("path: 'compliance/settings'")
    expect(index).toBeGreaterThanOrEqual(0)
    expect(routerSource.slice(index, index + 500)).toContain('.complianceWorkspaceView')
  })

  it('moves the settings entry into header actions, not the normal workspace navigation', () => {
    expect(workspaceSource).toContain('<WorkspaceSettingsAction workspaceKey="compliance-operations" />')
    const headerAction = workspaceSource.indexOf('<WorkspaceSettingsAction')
    const navigation = workspaceSource.indexOf('aria-label="Compliance Operations workspace navigation"')
    expect(headerAction).toBeLessThan(navigation)
    const homeNav = workspaceSource.slice(navigation, workspaceSource.indexOf('</Paper>', navigation))
    expect(homeNav).not.toContain('>Settings<')
    expect(homeNav).not.toContain("'/compliance/settings'")
    const settingsNav = settingsSource.indexOf('aria-label="Compliance Operations workspace navigation"')
    expect(settingsSource.slice(settingsNav, settingsSource.indexOf('</Paper>', settingsNav)))
      .not.toMatch(/>\s*Settings\s*</)
  })

  it('registers main Settings through the same local editor without a parallel configuration store', () => {
    expect(routerSource).toContain("path: 'settings/workspaces/:workspaceKey'")
    expect(registrySource).toContain("canonicalPath: '/compliance/settings'")
    expect(registrySource).toContain("import('../compliance/components/workspace/ComplianceOperationsSettingsWorkspacePage')")
    expect(routerSource).not.toContain("path: 'compliance-settings'")
  })
})
