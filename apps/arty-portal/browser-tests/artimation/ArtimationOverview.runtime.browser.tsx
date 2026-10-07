import { act } from 'react'
import { createRoot, type Root } from 'react-dom/client'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { page } from 'vitest/browser'
import { CssBaseline, ThemeProvider } from '@mui/material'
import { MemoryRouter } from 'react-router-dom'
import { createArtyTheme } from '../../src/app/theme'
import { ArtySessionContext, type ArtySessionValue } from '../../src/auth/ArtySessionContext'
import { artyPermissions as P } from '../../src/auth/permissions'
import ArtimationWorkspacePage from '../../src/features/artimation/ArtimationWorkspacePage'
import { assertArtimationAccessibility } from './accessibility'
const transport = vi.hoisted(() => ({ get: vi.fn() }))
vi.mock('../../src/services/api/client', () => ({ apiClient: transport }))
const target = '10000000-0000-0000-0000-000000000001'
const session = { context: { organizationId: target, organizationName: 'Target', targetOrganizationId: target, targetOrganizationName: 'Target', actorOrganizationId: target, actorOrganizationName: 'Target', role: 'Owner', accessPath: 'DirectMember', accessGrantId: null, designation: null, token: 'test-only', permissions: Object.values(P) }, account: null, workspaces: [], workspaceSessionKey: 'overview', preferredWorkspaceKey: null, initializing: false, busy: false, error: null, signIn: async () => {}, selectWorkspace: async () => {}, chooseWorkspace: () => {}, signOut: async () => {}, clearError: () => {} } as ArtySessionValue
const overview = { targetOrganizationId: target, assessmentId: null, asOfUtc: '2026-10-05T12:00:00Z', automationCount: 1, runCount: 2, activeRunCount: 1, failedRunCount: 1, retryingRunCount: 0, connectionCount: 1, scheduleCount: 1, activeScheduleCount: 1, evidenceCount: 1, nextSchedule: { scheduleId: 'schedule-one', name: 'Actual recurrence', scheduledForUtc: '2026-10-06T12:00:00Z', timeZoneId: 'UTC' } }
const evidence = { items: [{ artifactId: 'artifact-one', artifactVersionId: 'evidence-three', name: 'Exact captured evidence', storageState: 'Quarantined', freshnessState: 'Fresh' }], totalCount: 1, skip: 0, take: 5 }
const runners = { items: [{ runnerInstanceId: 'runner-one', runnerType: 'Web', scopeType: 'Organization', isEnabled: true, workloadEnrolled: true, applicationVersion: 'test-build', protocolVersion: 1, maxConcurrentJobs: 2, lastHeartbeatAtUtc: '2026-10-05T11:00:00Z', concurrencyToken: 'token' }], totalCount: 1, skip: 0, take: 25 }
let root: Root | null = null; let host: HTMLDivElement | null = null
function tree(current: ArtySessionValue) { return <ThemeProvider theme={createArtyTheme('light')}><CssBaseline /><ArtySessionContext.Provider value={current}><MemoryRouter><ArtimationWorkspacePage /></MemoryRouter></ArtySessionContext.Provider></ThemeProvider> }
async function render(current = session) { Object.assign(globalThis, { IS_REACT_ACT_ENVIRONMENT: true }); host = document.createElement('div'); document.body.append(host); root = createRoot(host); await act(async () => root!.render(tree(current))) }
beforeEach(() => transport.get.mockImplementation(async (url: string) => ({ data: url.endsWith('/overview') ? overview : url.endsWith('/runners') ? runners : evidence })))
afterEach(async () => { try { if (host) await assertArtimationAccessibility(host) } finally { await act(async () => root?.unmount()); host?.remove(); root = null; host = null; vi.resetAllMocks(); await page.viewport(1440, 900) } })
it('shows actual run health, persisted Schedule, exact Evidence and recorded runner observations', async () => {
  await render(); await expect.element(page.getByText('Failed / timed-out runs', { exact: true })).toBeVisible(); await expect.element(page.getByText('Retrying runs', { exact: true })).toBeVisible()
  await expect.element(page.getByText('Actual recurrence', { exact: true })).toBeVisible(); await expect.element(page.getByText('Quarantined', { exact: true })).toBeVisible(); await expect.element(page.getByRole('heading', { name: 'Runner observations' })).toBeVisible()
  await expect.element(page.getByText('Secure browser · Enabled')).toBeVisible(); await expect.element(page.getByText(/Workload sign-in: Ready/)).toBeVisible()
  expect(document.querySelector('a[href="/compliance/artimation/schedules/schedule-one"]')).not.toBeNull(); expect(document.querySelector('a[href="/artifacts/artifact-one?tab=versions&versionId=evidence-three"]')).not.toBeNull(); expect(document.body.textContent).not.toContain('Healthy'); expect(document.body.textContent).not.toContain('test-build'); expect(document.body.textContent).not.toContain('runner-one')
})
it('suppresses protected metrics and independent API reads without their permissions', async () => {
  await render({ ...session, context: { ...session.context!, permissions: [P.artimationAutomationView, P.artifactView] } }); await expect.element(page.getByRole('heading', { name: 'Overview', exact: true })).toBeVisible()
  expect(document.body.textContent).not.toContain('Failed / timed-out'); expect(document.body.textContent).not.toContain('Connections'); expect(document.body.textContent).not.toContain('Evidence freshness'); expect(document.body.textContent).not.toContain('Runner observations'); const requests = transport.get.mock.calls.map(call => call[0]).filter((url): url is string => typeof url === 'string'); expect(requests.length).toBeGreaterThan(0); expect(requests.every(url => url.endsWith('/overview'))).toBe(true)
})
it('never queries runner administration for delegated actors despite a supplied permission', async () => {
  await render({ ...session, context: { ...session.context!, actorOrganizationId: 'provider', accessPath: 'ProviderDelegated', accessGrantId: 'grant' } }); await expect.element(page.getByRole('heading', { name: 'Overview', exact: true })).toBeVisible(); expect(document.body.textContent).not.toContain('Runner observations'); const requests = transport.get.mock.calls.map(call => call[0]).filter((url): url is string => typeof url === 'string'); expect(requests.length).toBeGreaterThan(0); expect(requests.some(url => url.endsWith('/runners'))).toBe(false)
})
it('keeps independent preview failures recoverable without losing verified Overview state', async () => {
  transport.get.mockImplementation(async (url: string) => { if (url.endsWith('/overview')) return { data: overview }; throw new Error('test-only preview outage') }); await render(); await expect.element(page.getByRole('heading', { name: 'Overview', exact: true })).toBeVisible(); await expect.element(page.getByRole('heading', { name: 'Evidence freshness' })).toBeVisible(); expect(document.querySelectorAll('[role="alert"]').length).toBe(2)
})
it('keeps operational cards and previews responsive across all five widths', async () => {
  await render(); await expect.element(page.getByRole('heading', { name: 'Runner observations' })).toBeVisible(); for (const width of [1366, 1920, 2560, 1024, 390]) { await act(async () => { await page.viewport(width, 941); await new Promise<void>(resolve => requestAnimationFrame(() => requestAnimationFrame(() => resolve()))) }); expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(width + 1) }
})