import { act } from 'react'
import { createRoot, type Root } from 'react-dom/client'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { page, userEvent } from 'vitest/browser'
import { CssBaseline, ThemeProvider } from '@mui/material'
import { MemoryRouter, useLocation } from 'react-router-dom'
import { createArtyTheme } from '../../src/app/theme'
import { ArtySessionContext, type ArtySessionValue } from '../../src/auth/ArtySessionContext'
import { artyPermissions as P } from '../../src/auth/permissions'
import { ArtifactScheduleConfiguration } from '../../src/features/artimation/ArtimationSchedulesPage'
import { ArtifactConnectionConfiguration } from '../../src/features/artimation/ArtimationConnectionsPage'
import { assertArtimationAccessibility } from './accessibility'
const transport = vi.hoisted(() => ({ get: vi.fn(), post: vi.fn() }))
vi.mock('../../src/services/api/client', () => ({ apiClient: transport }))
const target = '10000000-0000-0000-0000-000000000001'
const recurrence = { anchorUtc: '2026-10-06T00:00:00Z', timeZoneId: 'UTC', recurrenceRule: 'FREQ=DAILY', endsAtUtc: null, misfirePolicy: 'CoalesceLatest', maximumCatchUpOccurrences: 1, overlapPolicy: 'SkipWhileActive', maximumConcurrentRuns: 1, misfireGraceSeconds: 300 }
const version = { id: 'schedule-version', scheduleId: 'schedule-id', versionNumber: 1, name: 'Artifact daily collection', fingerprint: 'seal', artifactDefinitionId: 'definition-id', artifactDefinitionVersionId: 'definition-version', artimationDefinitionId: 'recipe-id', artimationVersionId: 'recipe-version', connectionId: 'connection-id', connectionVersionId: 'connection-version', assessmentId: null, recurrence }
const schedule = { originArtifactId: 'origin-artifact', id: 'schedule-id', targetOrganizationId: target, key: 'artifact.daily', status: 'Active', concurrencyToken: 'schedule-token', currentVersionNumber: 1, version }
const connection = { id: 'connection-id', targetOrganizationId: target, key: 'Approved reusable Connection', serviceType: 'browser.portal', status: 'Active', concurrencyToken: 'connection-token', currentPublishedVersionNumber: 1 }
let schedules = [schedule]; let root: Root | null = null; let host: HTMLDivElement | null = null
function session(permissions = Object.values(P), owner = target): ArtySessionValue {
  return { account: null, context: { organizationId: owner, organizationName: 'Target', targetOrganizationId: owner, targetOrganizationName: 'Target', actorOrganizationId: owner, actorOrganizationName: 'Actor', role: 'Member', accessPath: 'DirectMember', accessGrantId: null, designation: null, token: 'test-only', permissions }, workspaceSessionKey: `session-${owner}`, preferredWorkspaceKey: null, workspaces: [], initializing: false, busy: false, error: null, signIn: async () => {}, selectWorkspace: async () => {}, chooseWorkspace: () => {}, signOut: async () => {}, clearError: () => {} }
}
export function Location() { return <div data-testid="context-location">{useLocation().pathname}</div> }
async function render(mode: 'schedules' | 'connections', current = session()) {
  Object.assign(globalThis, { IS_REACT_ACT_ENVIRONMENT: true })
  if (!host) { host = document.createElement('div'); document.body.append(host); root = createRoot(host) }
  await act(async () => root!.render(<ThemeProvider theme={createArtyTheme('light')}><CssBaseline /><ArtySessionContext.Provider value={current}><MemoryRouter initialEntries={['/artifacts/origin-artifact']}><Location />
    {mode === 'schedules' ? <ArtifactScheduleConfiguration artifactId="origin-artifact" definitionId="definition-id" versionId="definition-version" /> : <ArtifactConnectionConfiguration />}
  </MemoryRouter></ArtySessionContext.Provider></ThemeProvider>))
}
beforeEach(() => {
  schedules = [schedule]
  transport.get.mockImplementation(async (url: string) => {
    if (url.endsWith('/schedules/capabilities')) return { data: { targetOrganizationId: target, defaults: recurrence, misfirePolicies: ['CoalesceLatest'], overlapPolicies: ['SkipWhileActive'], maximumPreviewOccurrences: 10, maximumCatchUpOccurrences: 100, maximumConcurrentRuns: 8, maximumMisfireGraceSeconds: 86400 } }
    if (url.endsWith('/connections/capabilities')) return { data: { targetOrganizationId: target, cloudEnvironments: ['Commercial'], statuses: ['Active'], publicAuthenticationMode: 'None' } }
    if (url.endsWith('/automations/definition-id/versions/definition-version')) return { data: { artifactDefinitionId: 'definition-id', artifactDefinitionVersionId: 'definition-version', recipeVersionId: 'recipe-version', artifactFingerprint: 'seal', name: 'Exact Artifact automation', versionNumber: 1 } }
    if (url.endsWith('/schedules/schedule-id/versions')) return { data: { scheduleId: 'schedule-id', artifactId: 'origin-artifact', totalCount: 1, items: [version] } }
    if (url.endsWith('/schedules/new-schedule/versions')) return { data: { scheduleId: 'new-schedule', artifactId: 'origin-artifact', totalCount: 1, items: [schedules.find(item => item.id === 'new-schedule')!.version] } }
    if (url.endsWith('/schedules')) return { data: { artifactId: 'origin-artifact', skip: 0, take: 25, totalCount: schedules.length, items: schedules } }
    if (url.includes('/schedules/')) return { data: schedules.find(item => url.endsWith('/' + item.id)) }
    if (url.endsWith('/connections/connection-id/versions')) return { data: { connectionId: 'connection-id', totalCount: 1, items: [{ connectionId: 'connection-id', connectionVersionId: 'connection-version', targetOrganizationId: target, versionNumber: 1, cloudEnvironment: 'Commercial', authenticationMode: 'None', approvedHosts: ['example.com'], approvedScopes: [], approvedFileRoots: [], approvedRegistryRoots: [], fingerprint: 'seal' }] } }
    if (url.endsWith('/connections/connection-id')) return { data: connection }
    if (url.endsWith('/connections')) return { data: { items: [connection], totalCount: 1 } }
    if (url.endsWith('/assessments')) return { data: [] }
    throw new Error('Unexpected scoped API route')
  })
  transport.post.mockImplementation(async (url: string, body: { draft?: { recurrence: typeof recurrence } }) => {
    if (url.endsWith('/preview')) return { data: { fingerprint: 'preview', connectivityStatus: 'ConnectivityNotTested', occurrencesUtc: ['2026-10-06T00:00:00Z'], recurrence: body.draft!.recurrence } }
    if (url.endsWith('/pause')) { schedules = schedules.map(item => ({ ...item, status: 'Paused', concurrencyToken: 'paused-token' })); return { data: schedules[0] } }
    if (url.endsWith('/connections')) return { data: connection }
    const created = { ...schedule, id: 'new-schedule', key: 'new.artifact', version: { ...version, scheduleId: 'new-schedule', name: 'New Artifact Schedule' } }; schedules.push(created); return { data: created }
  })
})
afterEach(async () => { try { await assertArtimationAccessibility(document.body) } finally { await act(async () => root?.unmount()); host?.remove(); root = null; host = null; vi.resetAllMocks() } })
const readPermissions = [P.artimationAutomationView, P.artifactView]
it('reads exact server-scoped Artifact Schedules and opens their immutable history without global navigation', async () => {
  await render('schedules', session(readPermissions))
  await expect.element(page.getByText('Artifact daily collection · Active')).toBeVisible()
  expect(transport.get.mock.calls[0][1].params.artifactId).toBe('origin-artifact')
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Open Artifact Schedule' })))
  await expect.element(page.getByText('Schedule history')).toBeVisible()
  expect(document.body.textContent).not.toContain('Configure Artifact Schedule')
  expect(document.body.textContent).not.toContain('Back to Schedules')
  expect(document.querySelector('[data-testid="context-location"]')?.textContent).toBe('/artifacts/origin-artifact')
  expect(transport.get.mock.calls.filter(([url]) => String(url).includes('/schedules')).every(([, options]) => options.params?.artifactId === 'origin-artifact' || !options.params)).toBe(true)
})
it('creates a Schedule with the exact pinned automation and returns to its contextual persisted detail', async () => {
  await render('schedules'); await act(async () => userEvent.click(page.getByRole('button', { name: 'Configure Artifact Schedule' })))
  await expect.element(page.getByText('Collection workflow: Exact Artifact automation')).toBeVisible()
  await expect.element(page.getByText(/saved collection setup automatically/)).toBeVisible()
  expect(document.body.textContent).not.toContain('Schedule Connection')
  expect(document.body.textContent).not.toContain('Schedule Connection version')
  expect(document.body.textContent).not.toContain('Return to Schedule inventory')
  await act(async () => userEvent.fill(page.getByRole('textbox', { name: 'Schedule name' }), 'New Artifact Schedule'))
  expect(document.body.textContent).not.toContain('Schedule key')
  expect(document.body.textContent).not.toContain('Schedule runtime variables')
  expect(document.body.textContent).not.toContain('Recurrence rule')
  expect(document.body.textContent).not.toContain('Misfire policy')
  expect(document.body.textContent).not.toContain('Maximum catch-up')
  expect(document.body.textContent).not.toContain('Overlap policy')
  expect(document.body.textContent).not.toContain('Maximum concurrent')
  expect(document.body.textContent).not.toContain('Misfire grace')
  await expect.element(page.getByRole('combobox', { name: 'Run frequency' })).toBeVisible()
  await expect.element(page.getByRole('textbox', { name: 'First run' })).toBeVisible()
  await expect.element(page.getByRole('combobox', { name: 'Time zone' })).toBeVisible()
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Preview Schedule', exact: true })))
  await expect.element(page.getByText(/Upcoming collection times/)).toBeVisible()
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Save schedule', exact: true })))
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Confirm', exact: true })))
  await expect.element(page.getByRole('heading', { name: 'New Artifact Schedule · Active' })).toBeVisible()
  expect(document.querySelector('[data-testid="context-location"]')?.textContent).toBe('/artifacts/origin-artifact')
  expect(transport.get.mock.calls.some(([url]) => String(url).endsWith('/automations'))).toBe(false)
  const create = transport.post.mock.calls.find(([url]) => String(url).endsWith('/schedules'))?.[1]
  expect(create.key).toBe('')
  expect(create.draft.selection).toMatchObject({ artifactDefinitionId: 'definition-id', artifactDefinitionVersionId: 'definition-version', artifactId: 'origin-artifact', connectionId: null, connectionVersionId: null, initialVariablesJson: '{}' })
  expect(create.draft.recurrence).toMatchObject({ recurrenceRule: 'FREQ=DAILY', misfirePolicy: 'CoalesceLatest', maximumCatchUpOccurrences: 1, overlapPolicy: 'SkipWhileActive', maximumConcurrentRuns: 1, misfireGraceSeconds: 300 })
})
it('pauses the actual scoped Schedule with its exact server token and refreshes contextual state', async () => {
  await render('schedules'); await act(async () => userEvent.click(page.getByRole('button', { name: 'Open Artifact Schedule' })))
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Pause Schedule', exact: true })))
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Confirm', exact: true })))
  await expect.element(page.getByRole('heading', { name: 'Artifact daily collection · Paused' })).toBeVisible()
  expect(transport.post.mock.calls[0][1]).toEqual({ expectedConcurrencyToken: 'schedule-token' })
})
it('performs no contextual Schedule reads without Artifact viewing authority', async () => {
  await render('schedules', session([P.artimationAutomationView]))
  await expect.element(page.getByText(/Artifact and Automation viewing permissions/)).toBeVisible()
  expect(transport.get).not.toHaveBeenCalled()
})
it('aborts a late scoped Schedule response after organization switch', async () => {
  let finish!: (value: unknown) => void; let signal!: AbortSignal
  transport.get.mockImplementation((_url: string, options: { signal: AbortSignal }) => { signal = options.signal; return new Promise(done => { finish = done }) })
  await render('schedules'); await render('schedules', session([], 'foreign-target')); expect(signal.aborted).toBe(true)
  await act(async () => finish({ data: { items: [schedule], totalCount: 1 } }))
  expect(document.body.textContent).not.toContain('Artifact daily collection')
})
it('opens a reusable governed Authentication Source and exact immutable versions inside the Artifact context', async () => {
  await render('connections', session([P.artimationConnectionView]))
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Approved reusable Connection', exact: true })))
  await expect.element(page.getByText('Immutable version history')).toBeVisible()
  await expect.element(page.getByRole('heading', { name: 'Version 1', exact: true })).toBeVisible()
  expect(document.body.textContent).not.toContain('Back to Authentication Sources')
  expect(document.body.textContent).not.toContain('Publish and activate')
  expect(document.querySelector('[data-testid="context-location"]')?.textContent).toBe('/artifacts/origin-artifact')
})
it('creates a governed Authentication Source without navigating away from the Artifact', async () => {
  await render('connections', session([P.artimationConnectionView, P.artimationConnectionCreate]))
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Create Authentication Source', exact: true })))
  await act(async () => userEvent.fill(page.getByRole('textbox', { name: 'Source name' }), 'approved.reusable'))
  await act(async () => userEvent.fill(page.getByRole('textbox', { name: 'Service type' }), 'browser.portal'))
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Create', exact: true })))
  await expect.element(page.getByText('Immutable version history')).toBeVisible()
  expect(document.querySelector('[data-testid="context-location"]')?.textContent).toBe('/artifacts/origin-artifact')
  expect(transport.post.mock.calls[0][1]).toEqual({ key: 'approved.reusable', serviceType: 'browser.portal' })
})
