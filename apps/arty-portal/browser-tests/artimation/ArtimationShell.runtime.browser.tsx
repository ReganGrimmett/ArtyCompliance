import { assertArtimationAccessibility } from './accessibility'
import { act } from 'react'
import { createRoot, type Root } from 'react-dom/client'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { page, userEvent } from 'vitest/browser'
import { ThemeProvider, CssBaseline } from '@mui/material'
import { MemoryRouter, Routes, Route, useLocation } from 'react-router-dom'
import { createArtyTheme } from '../../src/app/theme'
import { ArtySessionContext, type ArtySessionValue } from '../../src/auth/ArtySessionContext'
import { artyPermissions as P } from '../../src/auth/permissions'
import ArtimationShell, { LegacyArtimationRedirect } from '../../src/features/artimation/ArtimationShell'
import ArtimationWorkspacePage from '../../src/features/artimation/ArtimationWorkspacePage'
import ArtimationAutomationWorkspacePage from '../../src/features/artimation/ArtimationAutomationWorkspacePage'
import type { ArtimationOverview } from '../../src/services/api/artimationWorkspace'

const transport = vi.hoisted(() => ({ overview: vi.fn(), automations: vi.fn(), freshness: vi.fn() }))
vi.mock('../../src/services/api/artifactAutomationExperience', () => ({ readArtifactAutomationInventory: transport.automations }))
vi.mock('../../src/services/api/artimationWorkspace', () => ({ readArtimationOverview: transport.overview, readArtimationAutomations: transport.automations, readArtimationFreshnessPreview: transport.freshness }))
let root: Root | null = null
let host: HTMLDivElement | null = null
const target = '10000000-0000-0000-0000-000000000001'
function session(id = target, permissions = [P.artimationAutomationView, P.artifactView] as string[]): ArtySessionValue {
  return { context: { organizationId: id, organizationName: 'Target', targetOrganizationId: id,
    targetOrganizationName: id === target ? 'Target Alpha' : 'Target Beta', actorOrganizationId: id,
    actorOrganizationName: 'Actor', role: 'Member', accessPath: 'DirectMember', designation: null,
    accessGrantId: null, token: 'test-only-token', permissions }, account: null, workspaces: [],
    workspaceSessionKey: `session-${id}`, preferredWorkspaceKey: null, initializing: false, busy: false, error: null,
    signIn: async () => {}, selectWorkspace: async () => {}, chooseWorkspace: () => {}, signOut: async () => {}, clearError: () => {} }
}
function result(id = target, count = 7): ArtimationOverview {
  return { targetOrganizationId: id, assessmentId: null, asOfUtc: '2026-10-04T12:00:00Z',
    automationCount: count, runCount: 3, activeRunCount: 1, connectionCount: null, scheduleCount: 2, evidenceCount: null }
}
export function Location() { const value = useLocation(); return <output aria-label="Current route">{value.pathname}{value.search}{value.hash}</output> }
async function render(value: ArtySessionValue, path = '/compliance/artimation') {
  Object.assign(globalThis, { IS_REACT_ACT_ENVIRONMENT: true })
  if (!host) { host = document.createElement('div'); document.body.append(host); root = createRoot(host) }
  await act(async () => root!.render(<ThemeProvider theme={createArtyTheme('light')}><CssBaseline />
    <ArtySessionContext.Provider value={value}><MemoryRouter initialEntries={[path]}>
      <Routes><Route path="/compliance/artimation" element={<ArtimationShell />}>
        <Route index element={<ArtimationWorkspacePage />} /><Route path="automations" element={<ArtimationAutomationWorkspacePage />} />
      </Route><Route path="/artimation/*" element={<LegacyArtimationRedirect />} />
        <Route path="/access-denied" element={<div>Denied workspace</div>} /></Routes><Location />
    </MemoryRouter></ArtySessionContext.Provider></ThemeProvider>))
}
afterEach(async () => { try { if (host) await assertArtimationAccessibility(host) } finally { await act(async () => root?.unmount()); host?.remove(); root = null; host = null; vi.resetAllMocks() } })
describe('Artimation canonical shell acceptance', () => {
  it('keeps overview controls usable across laptop, mobile and ultrawide widths', async () => {
    transport.overview.mockResolvedValue(result())
    await render(session())
    for (const width of [1366, 390, 2560]) {
      await act(async () => { await page.viewport(width, 900); await new Promise(done => setTimeout(done, 400)) })
      await expect.element(page.getByRole('button', { name: 'Refresh overview' })).toBeVisible()
      await expect.element(page.getByRole('tab', { name: 'Automations' })).toBeVisible()
      expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(width + 1)
    }
    await act(async () => { await page.viewport(1366, 900); await new Promise(done => setTimeout(done, 400)) })
  })
  it('renders persisted counts, hides unauthorized metrics, redirects and navigates', async () => {
    transport.overview.mockResolvedValue(result())
    transport.automations.mockResolvedValue({ skip: 0, take: 25, totalCount: 0, items: [] })
    await render(session(), '/artimation?scope=active#overview')
    await expect.element(page.getByLabelText('Current route')).toHaveTextContent('/compliance/artimation?scope=active#overview')
    await expect.element(page.getByRole('heading', { name: '7', exact: true })).toBeVisible()
    expect(document.body.textContent).not.toContain('Connections')
    await act(async () => userEvent.click(page.getByRole('tab', { name: 'Automations' })))
    await expect.element(page.getByRole('heading', { name: 'No Artifact automations configured' })).toBeVisible()
    expect(transport.overview.mock.calls[0][0]).toBe(target)
  })
  it('blocks unauthorized requests and preserves a granular shell', async () => {
    await render(session(target, [P.artimationScriptView]))
    await expect.element(page.getByRole('heading', { name: 'Artimation', exact: true })).toBeVisible()
    expect(transport.overview).not.toHaveBeenCalled()
    await render(session(target, []))
    await expect.element(page.getByText('Denied workspace')).toBeVisible()
  })
  it('aborts and hides stale Target results immediately', async () => {
    let release!: (data: ArtimationOverview) => void
    transport.overview.mockImplementationOnce(() => new Promise<ArtimationOverview>(resolve => { release = resolve }))
    await render(session())
    await expect.element(page.getByText('Loading Artimation overview')).toBeVisible()
    const signal = transport.overview.mock.calls[0][1] as AbortSignal
    const other = '10000000-0000-0000-0000-000000000002'
    transport.overview.mockResolvedValue(result(other, 11))
    await render(session(other))
    expect(signal.aborted).toBe(true)
    await act(async () => release(result(target, 999)))
    await expect.element(page.getByRole('heading', { name: '11', exact: true })).toBeVisible()
    expect(document.body.textContent).not.toContain('999')
    expect(document.body.textContent).not.toContain('Target Alpha')
  })
  it('exposes Settings to its granular editors and Runners only to direct administrators', async () => {
    await render(session(target, [P.artimationAutomationEdit, P.frameworkManage]))
    await expect.element(page.getByRole('tab', { name: 'Settings', exact: true })).toBeVisible()
    expect(document.body.textContent).not.toContain('Runners')
    await render(session(target, [P.artimationRunnerAdmin]))
    await expect.element(page.getByRole('tab', { name: 'Runners', exact: true })).toBeVisible()
    expect(document.body.textContent).not.toContain('Settings')
    const delegated = session(target, [P.artimationRunnerAdmin])
    delegated.context = { ...delegated.context!, actorOrganizationId: 'provider', accessPath: 'ProviderDelegated', accessGrantId: 'grant' }
    await render(delegated)
    expect(document.querySelector('[role="tab"]')).toBeNull()
  })
  it('shows a recoverable error and meaningful empty state', async () => {
    transport.overview.mockRejectedValueOnce(new Error('test transport failure'))
    await render(session())
    await expect.element(page.getByText('The current workspace overview could not be verified.')).toBeVisible()
    transport.overview.mockResolvedValue(result(target, 0))
    await act(async () => userEvent.click(page.getByRole('button', { name: 'Retry' })))
    await expect.element(page.getByText('No published Artifact automations are available in this workspace.')).toBeVisible()
  })
})