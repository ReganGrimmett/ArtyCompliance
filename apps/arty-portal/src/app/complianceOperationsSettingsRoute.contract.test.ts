import r3ChromeSource from '../features/compliance/components/workspace/ComplianceOperationsWorkspaceChrome.tsx?raw'
import r3LayoutSource from '../components/layout/AppLayout.tsx?raw'
import r3NavigationSource from '../features/compliance/models/complianceOperationsWorkspaceGuiModel.ts?raw'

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
    expect(workspaceSource).not.toContain('<WorkspaceSettingsAction')
            expect(r3ChromeSource).toContain('<WorkspaceSettingsAction workspaceKey="compliance-operations" />')
            const navigation = r3ChromeSource.indexOf('aria-label="Compliance Operations workspace navigation"')
            expect(navigation).toBeGreaterThanOrEqual(0)
            const navigationEnd = r3ChromeSource.indexOf('</Box>', navigation)
            expect(navigationEnd).toBeGreaterThan(navigation)
            const headerAction = r3ChromeSource.indexOf('<WorkspaceSettingsAction')
            expect(headerAction).toBeGreaterThan(navigationEnd)
            const navigationBody = r3ChromeSource.slice(navigation, navigationEnd)
            expect(navigationBody).not.toContain('WorkspaceSettingsAction')
            expect(navigationBody).not.toMatch(/>\s*Settings\s*</)
            expect(r3NavigationSource).not.toMatch(/\bkey:\s*['"]settings['"]/)
            expect(r3NavigationSource).not.toContain("path: '/compliance/settings'")
            const settingsNav = settingsSource.indexOf('aria-label="Compliance Operations workspace navigation"')
            expect(settingsNav).toBeGreaterThanOrEqual(0)
            expect(settingsSource.slice(settingsNav, settingsSource.indexOf('</Paper>', settingsNav)))
              .not.toMatch(/>\s*Settings\s*</)
            expect(r3LayoutSource).toMatch(/<ComplianceOperationsWorkspaceChrome\b[^>]*>[\s\S]*?<Outlet\b[^>]*\/>[\s\S]*?<\/ComplianceOperationsWorkspaceChrome>/)
  })

  it('registers main Settings through the same local editor without a parallel configuration store', () => {
    expect(routerSource).toContain("path: 'settings/workspaces/:workspaceKey'")
    expect(registrySource).toContain("canonicalPath: '/compliance/settings'")
    expect(registrySource).toContain("import('../compliance/components/workspace/ComplianceOperationsSettingsWorkspacePage')")
    expect(routerSource).not.toContain("path: 'compliance-settings'")
  })
})
