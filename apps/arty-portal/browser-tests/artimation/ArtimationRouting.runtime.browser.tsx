import { assertArtimationAccessibility } from './accessibility'
import { act } from 'react'
import { createRoot, type Root } from 'react-dom/client'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { page, userEvent } from 'vitest/browser'
import { Alert, CssBaseline, ThemeProvider } from '@mui/material'
import { createMemoryRouter, RouterProvider } from 'react-router-dom'
import { createArtyTheme } from '../../src/app/theme'
import { ArtySessionContext, type ArtySessionValue } from '../../src/auth/ArtySessionContext'
import { artyPermissions as P } from '../../src/auth/permissions'
import ArtimationShell from '../../src/features/artimation/ArtimationShell'
import { artimationRoutes } from '../../src/features/artimation/artimationRoutes'
const transport = vi.hoisted(() => ({ get: vi.fn() }))
vi.mock('../../src/services/api/client', () => ({ apiClient: transport }))
let root: Root | null = null; let host: HTMLDivElement | null = null
const target = '10000000-0000-0000-0000-000000000001'
const settings = { targetOrganizationId: target, protocolVersion: 1, scheduleSweepIntervalSeconds: 30, scheduleCandidateTimeoutSeconds: 15, hasConfiguredApplicabilityPolicy: false, requireTechnologyAssociations: null, requireServiceAgreementAssociations: null, actions: [] }
function session(permissions = Object.values(P)): ArtySessionValue {
  return { context: { organizationId: target, organizationName: 'Target', targetOrganizationId: target, targetOrganizationName: 'Target', actorOrganizationId: target, actorOrganizationName: 'Actor', role: 'Member', accessPath: 'DirectMember', accessGrantId: null, designation: null, token: 'test-only', permissions }, account: null, workspaces: [], workspaceSessionKey: 'test-session', preferredWorkspaceKey: null, initializing: false, busy: false, error: null, signIn: async () => {}, selectWorkspace: async () => {}, chooseWorkspace: () => {}, signOut: async () => {}, clearError: () => {} }
}
async function render(path: string, permissions = Object.values(P), mode: 'light' | 'dark' = 'light') {
  Object.assign(globalThis, { IS_REACT_ACT_ENVIRONMENT: true }); host = document.createElement('div'); document.body.append(host); root = createRoot(host)
  const router = createMemoryRouter([{ path: '/compliance/artimation', element: <ArtimationShell />, HydrateFallback: () => <Alert severity="info" role="status">Loading Artimation workspace</Alert>, children: artimationRoutes }], { initialEntries: [path] })
  await act(async () => { root!.render(<ThemeProvider theme={createArtyTheme(mode)}><CssBaseline /><ArtySessionContext.Provider value={session(permissions)}><RouterProvider router={router} /></ArtySessionContext.Provider></ThemeProvider>); await new Promise(done => setTimeout(done, 400)) })
}
async function accessibility() { await assertArtimationAccessibility(host!) }
beforeEach(() => { transport.get.mockImplementation(async (url: string) => ({ data: url.endsWith('/settings') ? settings : { skip: 0, take: 25, totalCount: 0, items: [] } })) })
afterEach(async () => { try { if (host) await assertArtimationAccessibility(host) } finally { await act(async () => root?.unmount()); host?.remove(); root = null; host = null; vi.resetAllMocks() } })
it('loads operational modules through the actual route registry and preserves shell navigation', async () => {
  await render('/compliance/artimation/connections')
  await expect.element(page.getByRole('heading', { name: 'Authentication Sources', exact: true })).toBeVisible()
  await accessibility()
  for (const name of ['Runs', 'Schedules', 'Runners', 'Settings']) {
    await act(async () => { await userEvent.click(page.getByRole('tab', { name, exact: true })); await new Promise(done => setTimeout(done, 400)) })
    await expect.element(page.getByRole('heading', { name: name === 'Settings' ? 'Artimation Settings' : name, exact: true })).toBeVisible()
    await accessibility()
  }
  expect(transport.get.mock.calls.every(([url]) => url.startsWith(`/api/organizations/${target}/`))).toBe(true)
})
it('keeps granular authorization inside a directly loaded deferred Runner route', async () => {
  await render('/compliance/artimation/runners', [P.artimationAutomationView])
  await expect.element(page.getByText('Runner inventory requires direct Target membership and Runner administration permission.')).toBeVisible()
  expect(transport.get).not.toHaveBeenCalled()
})
it('keeps deferred operational navigation accessible and responsive in dark mode', async () => {
  await render('/compliance/artimation/runners', Object.values(P), 'dark')
  await expect.element(page.getByRole('heading', { name: 'Runners', exact: true })).toBeVisible()
  for (const width of [390, 1366, 2560]) {
    await act(async () => { await page.viewport(width, 900); await new Promise(done => setTimeout(done, 400)) })
    expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(width + 1)
    await accessibility()
  }
  await act(async () => { await page.viewport(1366, 900); await new Promise(done => setTimeout(done, 400)) })
})
