import overviewNavigationSource from '../features/compliance/components/workspace/ComplianceOperationsWorkspacePage.tsx?raw'
import r3ChromeSource from '../features/compliance/components/workspace/ComplianceOperationsWorkspaceChrome.tsx?raw'

import { describe, expect, it } from 'vitest'
import routerSource from './router.tsx?raw'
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

  it('keeps Settings in shared management tools while primary navigation remains Overview-local', () => {
    const tools =
      r3ChromeSource.indexOf(
        'aria-label="Compliance Operations workspace tools"',
      )

    const settingsAction =
      r3ChromeSource.indexOf(
        'workspaceKey="compliance-operations"',
      )

    expect(
      tools,
    ).toBeGreaterThanOrEqual(
      0,
    )

    expect(
      settingsAction,
    ).toBeGreaterThan(
      tools,
    )

    expect(
      r3ChromeSource,
    ).not.toContain(
      'aria-label="Compliance Operations workspace navigation"',
    )

    expect(
      overviewNavigationSource,
    ).toContain(
      'aria-label="Compliance Operations primary navigation"',
    )

    expect(
      overviewNavigationSource,
    ).not.toContain(
      'WorkspaceSettingsAction',
    )
  })
  it('registers main Settings through the same local editor without a parallel configuration store', () => {
    expect(routerSource).toContain("path: 'settings/workspaces/:workspaceKey'")
    expect(registrySource).toContain("canonicalPath: '/compliance/settings'")
    expect(registrySource).toContain("import('../compliance/components/workspace/ComplianceOperationsSettingsWorkspacePage')")
    expect(routerSource).not.toContain("path: 'compliance-settings'")
  })
})
