import { act, type ReactNode } from 'react'
import { createRoot, type Root } from 'react-dom/client'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { page, userEvent } from 'vitest/browser'
import { CssBaseline, ThemeProvider } from '@mui/material'
import { MemoryRouter, useLocation } from 'react-router-dom'
import { createArtyTheme, type ArtyThemeMode } from '../../src/app/theme'
import ArtyActionButton from '../../src/components/actions/ArtyActionButton'
import SettingHelp from '../../src/components/settings/SettingHelp'
import { complianceSettingsHelp } from '../../src/features/compliance/models/complianceSettingsHelp'
import { WorkspaceSettingsContext, type WorkspaceSettingsCatalog } from '../../src/features/settings/WorkspaceSettingsContext'
import { WorkspaceSettingsAction, WorkspaceSettingsDirectory } from '../../src/features/settings/WorkspaceSettingsNavigation'

vi.mock('../../src/services/api/complianceOperationsAccess', () => ({
  getComplianceOperationsAccess: vi.fn(),
}))

let root: Root | null = null
let host: HTMLDivElement | null = null

async function render(node: ReactNode, mode: ArtyThemeMode) {
  Object.assign(globalThis, { IS_REACT_ACT_ENVIRONMENT: true })
  if (!host) {
    host = document.createElement('div')
    document.body.append(host)
    root = createRoot(host)
  }
  await act(async () => {
    root!.render(<ThemeProvider theme={createArtyTheme(mode)}><CssBaseline />{node}</ThemeProvider>)
  })
}

async function settleMuiTransitions() {
  await new Promise<void>(
    resolve => {
      window.setTimeout(
        resolve,
        350,
      )
    },
  )
}
afterEach(async () => {
  await act(async () => root?.unmount())
  host?.remove()
  host = null
  root = null
})

export function Location() {
  const value = useLocation()
  return <output aria-label="Current route">{value.pathname}{value.search}</output>
}

const catalog: WorkspaceSettingsCatalog = {
  loading: false, error: null, reload: () => undefined,
  entries: [{
    key: 'compliance-operations', targetKind: 'Organization',
    targetId: 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', targetName: 'Example organization',
    sections: [{
      key: 'data-sources', label: 'Data Sources', group: 'Integration',
      description: 'Configure data sources.', viewPermission: 'fixture.view',
      managePermission: 'fixture.manage', canManage: false,
    }],
  }],
}

for (const mode of ['light', 'dark'] as const) {
  describe(`Batch A settings interactions in ${mode}`, () => {
    it('opens information by keyboard and restores focus after Escape', async () => {
      await render(<SettingHelp metadata={complianceSettingsHelp['data-sources']} />, mode)
      const trigger = host!.querySelector<HTMLButtonElement>('button')!
      await act(async () => {
        trigger.focus()
        await userEvent.keyboard('{Enter}')
        await settleMuiTransitions()
      })
      await expect.element(page.getByRole('dialog')).toBeVisible()
      await expect.element(page.getByText('Example', { exact: true })).toBeVisible()
      await act(async () => {
        await userEvent.keyboard('{Escape}')
        await settleMuiTransitions()
      })
      await expect.poll(() => document.querySelector('[role="dialog"]')).toBeNull()
      await expect.poll(() => document.activeElement === trigger).toBe(true)
    })

    it('blocks loading actions and exposes a keyboard-readable disabled reason', async () => {
      const clicked = vi.fn()
      await render(<>
        <ArtyActionButton intent="sync" loading onClick={clicked}>Sync</ArtyActionButton>
        <ArtyActionButton intent="confirm" disabled disabledReason="Select an owner.">Confirm</ArtyActionButton>
      </>, mode)
      const button = host!.querySelector<HTMLButtonElement>('button[data-action-intent="sync"]')!
      expect(button.disabled).toBe(true)
      button.click()
      expect(clicked).not.toHaveBeenCalled()
      const explanation = host!.querySelector<HTMLElement>('[role="group"]')!
      await act(async () => { explanation.focus() })
      expect(document.activeElement).toBe(explanation)
      const descriptionId = explanation.getAttribute('aria-describedby')!
      expect(document.getElementById(descriptionId)?.textContent).toBe('Select an owner.')
    })

    it('hides unauthorized local settings and navigates authorized access to the canonical route', async () => {
      const body = (allowed: boolean) => (
        <MemoryRouter initialEntries={['/compliance']}>
          <WorkspaceSettingsContext.Provider value={allowed ? catalog : { ...catalog, entries: [] }}>
            <WorkspaceSettingsAction workspaceKey="compliance-operations" />
            <Location />
          </WorkspaceSettingsContext.Provider>
        </MemoryRouter>
      )
      await render(body(false), mode)
      expect(host!.querySelector('[data-action-intent="settings"]')).toBeNull()
      await render(body(true), mode)
      await act(async () => {
        await userEvent.click(page.getByRole('button', { name: 'Compliance Operations settings' }))
      })
      await expect.element(page.getByText('/compliance/settings', { exact: true })).toBeVisible()
    })

    it('opens the authorized section from main Settings without exposing the target ID', async () => {
      await render(
        <MemoryRouter initialEntries={['/settings']}>
          <WorkspaceSettingsContext.Provider value={catalog}>
            <WorkspaceSettingsDirectory />
            <Location />
          </WorkspaceSettingsContext.Provider>
        </MemoryRouter>, mode,
      )
      expect(host!.textContent).toContain('View only')
      expect(host!.textContent).not.toContain('aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa')
      await act(async () => {
        await userEvent.click(page.getByRole('button', { name: 'Open Data Sources settings' }))
      })
      await expect.element(page.getByText('/settings/workspaces/compliance-operations?section=data-sources', { exact: true }))
        .toBeVisible()
    })
  })
}
