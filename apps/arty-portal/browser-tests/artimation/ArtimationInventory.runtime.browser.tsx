import { act } from 'react'
import { createRoot, type Root } from 'react-dom/client'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { page } from 'vitest/browser'
import { CssBaseline, ThemeProvider } from '@mui/material'
import { MemoryRouter } from 'react-router-dom'
import { createArtyTheme } from '../../src/app/theme'
import { ArtySessionContext, type ArtySessionValue } from '../../src/auth/ArtySessionContext'
import { artyPermissions as P } from '../../src/auth/permissions'
import ArtimationAutomationWorkspacePage from '../../src/features/artimation/ArtimationAutomationWorkspacePage'
import { assertArtimationAccessibility } from './accessibility'
const transport = vi.hoisted(() => ({ get: vi.fn() }))
vi.mock('../../src/services/api/client', () => ({ apiClient: transport }))
const target = '10000000-0000-0000-0000-000000000001'; const artifactId = '20000000-0000-0000-0000-000000000001'
const session = { context: { organizationId: target, organizationName: 'Target', targetOrganizationId: target, targetOrganizationName: 'Target', actorOrganizationId: target, actorOrganizationName: 'Target', role: 'Owner', accessPath: 'DirectMember', accessGrantId: null, designation: null, token: 'test-only', permissions: Object.values(P) }, account: null, workspaces: [], workspaceSessionKey: 'inventory', preferredWorkspaceKey: null, initializing: false, busy: false, error: null, signIn: async () => {}, selectWorkspace: async () => {}, chooseWorkspace: () => {}, signOut: async () => {}, clearError: () => {} } as ArtySessionValue
const item = { artifactId, artifactName: 'Existing Artifact', targetOrganizationId: target, recipeId: 'recipe', recipeVersionId: 'version', recipeName: 'Bound immutable Recipe', recipeVersionNumber: 2, state: 'Published binding', scheduleExpression: 'LEGACY SCHEDULE TEXT', scheduleCount: 1, activeScheduleCount: 0, nextSchedule: null, activeRunCount: 1, latestRun: { id: 'job-one', state: 'Running', runnerType: 'Web', attemptCount: 2, queuedAtUtc: '2026-10-05T12:00:00Z', startedAtUtc: null, completedAtUtc: null, cancellationRequested: false }, latestEvidence: { artifactId, artifactVersionId: 'evidence-three', versionNumber: 3, storageState: 'Quarantined', lifecycleState: 'Draft', collectedAtUtc: '2026-10-05T11:00:00Z' }, evidenceFreshnessState: 'Fresh' }
let root: Root | null = null; let host: HTMLDivElement | null = null
function tree(current: ArtySessionValue) { return <ThemeProvider theme={createArtyTheme('light')}><CssBaseline /><ArtySessionContext.Provider value={current}><MemoryRouter><ArtimationAutomationWorkspacePage /></MemoryRouter></ArtySessionContext.Provider></ThemeProvider> }
async function render(current = session) { Object.assign(globalThis, { IS_REACT_ACT_ENVIRONMENT: true }); host = document.createElement('div'); document.body.append(host); root = createRoot(host); await act(async () => root!.render(tree(current))) }
beforeEach(() => transport.get.mockResolvedValue({ data: { items: [item], totalCount: 1, skip: 0, take: 25 } }))
afterEach(async () => { try { if (host) await assertArtimationAccessibility(host) } finally { await act(async () => root?.unmount()); host?.remove(); root = null; host = null; vi.resetAllMocks(); await page.viewport(1440, 900) } })
it('shows verified Recipe, Schedule, run and evidence summaries with canonical exact-context links', async () => {
  await render(); await expect.element(page.getByText('Bound immutable Recipe', { exact: true })).toBeVisible()
  await expect.element(page.getByText('0 active / 1 configured')).toBeVisible(); await expect.element(page.getByText('Fresh · Quarantined')).toBeVisible()
  expect(document.querySelector('a[href="/artifacts/' + artifactId + '?tab=automation"]')).not.toBeNull()
  expect(document.querySelector('a[href="/compliance/artimation/runs/job-one"]')).not.toBeNull()
  expect(document.querySelector('a[href="/artifacts/' + artifactId + '?tab=versions&versionId=evidence-three"]')).not.toBeNull()
  expect(document.body.textContent).not.toContain('LEGACY SCHEDULE TEXT'); expect(document.body.textContent).not.toContain('Create Recipe')
})
it('permission-aware inventory hides protected run/evidence summaries even if transport supplies them', async () => {
  await render({ ...session, context: { ...session.context!, permissions: [P.artimationAutomationView, P.artifactView] } })
  await expect.element(page.getByText('Bound immutable Recipe', { exact: true })).toBeVisible()
  await expect.element(page.getByRole('columnheader', { name: 'Latest run' })).not.toBeInTheDocument()
  await expect.element(page.getByRole('columnheader', { name: 'Evidence freshness' })).not.toBeInTheDocument()
  expect(document.body.textContent).not.toContain('Quarantined'); expect(document.body.textContent).not.toContain('Running'); expect(document.body.textContent).not.toContain('Active')
})
it('verified empty runtime does not claim a successful or active collection', async () => {
  transport.get.mockResolvedValue({ data: { items: [{ ...item, scheduleCount: 0, activeRunCount: 0, latestRun: null, latestEvidence: null }], totalCount: 1, skip: 0, take: 25 } })
  await render(); await expect.element(page.getByText('Not scheduled', { exact: true })).toBeVisible(); await expect.element(page.getByText('Not run yet', { exact: true })).toBeVisible(); expect(document.body.textContent).not.toContain('Active'); expect(document.body.textContent).not.toContain('Succeeded')
})
it('aborts and suppresses late old-Target inventory responses', async () => {
  let complete!: (data: unknown) => void; let signal: AbortSignal | null = null
  transport.get.mockImplementation(async (url: string, options: { signal: AbortSignal }) => url.includes(`/organizations/${target}/`) ? new Promise(resolve => { signal = options.signal; complete = resolve }) : { data: { items: [], totalCount: 0, skip: 0, take: 25 } })
  await render(); await act(async () => root!.render(tree({ ...session, workspaceSessionKey: 'other', context: { ...session.context!, targetOrganizationId: 'other-target' } })))
  await act(async () => complete({ data: { items: [item], totalCount: 1, skip: 0, take: 25 } }))
  await expect.element(page.getByRole('heading', { name: 'No Artifact automations configured' })).toBeVisible(); expect(signal!.aborted).toBe(true); expect(document.body.textContent).not.toContain('Existing Artifact')
})
it('keeps the rich inventory in its own horizontal scroll area at all five representative widths', async () => {
  await render(); await expect.element(page.getByText('Bound immutable Recipe', { exact: true })).toBeVisible()
  for (const width of [1366, 1920, 2560, 1024, 390]) { await act(async () => { await page.viewport(width, 941); await new Promise<void>(resolve => requestAnimationFrame(() => requestAnimationFrame(() => resolve()))) }); expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(width + 1) }
})