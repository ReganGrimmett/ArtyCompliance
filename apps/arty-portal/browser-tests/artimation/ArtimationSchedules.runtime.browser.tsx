import { assertArtimationAccessibility } from './accessibility'
import { act } from 'react'
import { createRoot, type Root } from 'react-dom/client'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { page, userEvent } from 'vitest/browser'
import { CssBaseline, ThemeProvider } from '@mui/material'
import { MemoryRouter, Routes, Route } from 'react-router-dom'
import { createArtyTheme } from '../../src/app/theme'
import { ArtySessionContext, type ArtySessionValue } from '../../src/auth/ArtySessionContext'
import { artyPermissions as P } from '../../src/auth/permissions'
import ArtimationSchedulesPage, { ArtimationScheduleDetailPage } from '../../src/features/artimation/ArtimationSchedulesPage'
const transport = vi.hoisted(() => ({ get: vi.fn(), post: vi.fn() }))
vi.mock('../../src/services/api/client', () => ({ apiClient: transport }))
const target = '10000000-0000-0000-0000-000000000001'
const recurrence = { anchorUtc: '2026-10-06T00:00:17.123456Z', timeZoneId: 'UTC', recurrenceRule: 'FREQ=DAILY;INTERVAL=1', endsAtUtc: null, misfirePolicy: 'CoalesceLatest', maximumCatchUpOccurrences: 1, overlapPolicy: 'SkipWhileActive', maximumConcurrentRuns: 1, misfireGraceSeconds: 300 }
const version = { id: 'version-id', scheduleId: 'schedule-id', versionNumber: 1, name: 'Daily collection', fingerprint: 'original-seal', artifactDefinitionId: 'artifact-id', artifactDefinitionVersionId: 'artifact-version', artimationDefinitionId: 'recipe-id', artimationVersionId: 'recipe-version', connectionId: 'connection-id', connectionVersionId: 'connection-version', assessmentId: null, runnerType: 'Web', recurrence }
const schedule = { id: 'schedule-id', targetOrganizationId: target, key: 'daily.collection', status: 'Active', concurrencyToken: 'server-token', currentVersionNumber: 1, version }
let host: HTMLDivElement | null = null; let root: Root | null = null
function session(permissions = Object.values(P), owner = target): ArtySessionValue {
  return { account: null, context: { organizationId: owner, organizationName: 'Target', targetOrganizationId: owner, targetOrganizationName: 'Target', actorOrganizationId: owner, actorOrganizationName: 'Actor', role: 'Member', accessPath: 'DirectMember', accessGrantId: null, designation: null, token: 'test-only', permissions }, workspaceSessionKey: `session-${owner}`, preferredWorkspaceKey: null, workspaces: [], initializing: false, busy: false, error: null, signIn: async () => {}, selectWorkspace: async () => {}, chooseWorkspace: () => {}, signOut: async () => {}, clearError: () => {} }
}
async function render(path: string, value = session()) {
  Object.assign(globalThis, { IS_REACT_ACT_ENVIRONMENT: true })
  if (!host) { host = document.createElement('div'); document.body.append(host); root = createRoot(host) }
  await act(async () => root!.render(<ThemeProvider theme={createArtyTheme('light')}><CssBaseline /><ArtySessionContext.Provider value={value}><MemoryRouter initialEntries={[path]}><Routes>
    <Route path="/schedules" element={<ArtimationSchedulesPage />} /><Route path="/schedules/new" element={<ArtimationScheduleDetailPage />} /><Route path="/schedules/:scheduleId" element={<ArtimationScheduleDetailPage />} />
  <Route path="/compliance/artimation/schedules/:scheduleId" element={<ArtimationScheduleDetailPage />} /></Routes></MemoryRouter></ArtySessionContext.Provider></ThemeProvider>))
}
beforeEach(() => {
  transport.get.mockImplementation(async (url: string) => {
    if (url.endsWith('/capabilities')) return { data: { targetOrganizationId: target, defaults: { ...recurrence, recurrenceRule: null }, misfirePolicies: ['SkipMissed', 'CoalesceLatest', 'CatchUpBounded'], overlapPolicies: ['SkipWhileActive', 'AllowBounded'], maximumPreviewOccurrences: 100, maximumCatchUpOccurrences: 100, maximumConcurrentRuns: 8, maximumMisfireGraceSeconds: 86400 } }
    if (url.endsWith('/assessments')) return { data: [{ id: 'assessment-id', name: 'Assessment A', status: 'Active', isFinalized: false }] }
    if (url.endsWith('/automations')) return { data: { totalCount: 1, items: [{ artifactDefinitionId: 'artifact-id', artifactDefinitionVersionId: 'artifact-version', name: 'Governed automation', versionNumber: 2 }] } }
    if (url.endsWith('/connections')) return { data: { totalCount: 1, items: [{ id: 'connection-id', targetOrganizationId: target, key: 'approved.connection', serviceType: 'portal', status: 'Active' }] } }
    if (url.endsWith('/connections/connection-id/versions')) return { data: { connectionId: 'connection-id', totalCount: 1, items: [{ connectionId: 'connection-id', connectionVersionId: 'connection-version', targetOrganizationId: target, versionNumber: 1, cloudEnvironment: 'Commercial' }] } }
    if (url.endsWith('/schedule-id/versions')) return { data: { scheduleId: 'schedule-id', totalCount: 1, items: [version] } }
    if (url.endsWith('/schedule-id')) return { data: schedule }
    return { data: { skip: 0, take: 25, totalCount: 1, items: [schedule] } }
  })
  transport.post.mockImplementation(async (url: string, body: { draft?: { recurrence: typeof recurrence } }) => ({ data: url.endsWith('/preview') ? { fingerprint: 'preview-seal', recurrence: body.draft!.recurrence, connectivityStatus: 'ConnectivityNotTested', occurrencesUtc: ['2026-10-06T00:00:00Z'] } : schedule }))
})
afterEach(async () => { try { if (host) await assertArtimationAccessibility(host) } finally { await act(async () => root?.unmount()); host?.remove(); host = null; root = null; vi.resetAllMocks() } })
async function selectOption(label: string, option: RegExp) {
  await act(async () => userEvent.click(page.getByRole('combobox', { name: label, exact: true })))
  await act(async () => userEvent.click(page.getByRole('option', { name: option })))
  await act(async () => new Promise(done => setTimeout(done, 400)))
}
async function fillNew() {
  await act(async () => userEvent.fill(page.getByRole('textbox', { name: 'Schedule key' }), 'new.collection'))
  await act(async () => userEvent.fill(page.getByRole('textbox', { name: 'Schedule name' }), 'New collection'))
  await selectOption('Artifact automation version', /Governed automation/)
  await selectOption('Schedule Connection', /approved.connection/)
  await selectOption('Schedule Connection version', /Version 1/)
}
it('renders persisted inventory and hides creation without collection/manage permissions', async () => {
  await render('/schedules', session([P.artimationAutomationView]))
  await expect.element(page.getByRole('link', { name: 'Daily collection' })).toBeVisible()
  expect(document.body.textContent).toContain('Daily collection · UTC')
  expect(document.body.textContent).toContain('Collection method: Secure browser')
  expect(document.body.textContent).toContain('1 Schedules')
  expect(document.body.textContent).not.toContain('daily.collection')
  expect(document.body.textContent).not.toContain('recipe-version')
  expect(document.body.textContent).not.toContain('Create Schedule')
})
it('keeps exact immutable schedule identifiers in permission-controlled technical details', async () => {
  await render('/schedules/schedule-id', session([P.artimationAutomationView, P.artimationAuditView]))
  await expect.element(page.getByText('Daily collection · UTC')).toBeVisible()
  await expect.element(page.getByText('Collection scope: Organization-wide collection')).toBeVisible()
  const technical = page.getByRole('button', { name: 'Technical schedule details' })
  await expect.element(technical).toBeVisible()
  await expect.element(page.getByText('Recipe version: recipe-version')).not.toBeVisible()
  await act(async () => userEvent.click(technical))
  await expect.element(page.getByText('Recipe version: recipe-version')).toBeVisible()
  await expect.element(page.getByText('Fingerprint: original-seal')).toBeVisible()
})
it('does not render technical schedule identifiers without audit permission', async () => {
  await render('/schedules/schedule-id', session([P.artimationAutomationView]))
  await expect.element(page.getByText('Daily collection · UTC')).toBeVisible()
  expect(document.body.textContent).not.toContain('Technical schedule details')
  expect(document.body.textContent).not.toContain('recipe-version')
  expect(document.body.textContent).not.toContain('original-seal')
})
it('requires current server preview before creating exact selected immutable configuration', async () => {
  await render('/schedules/new'); await fillNew()
  await expect.element(page.getByRole('button', { name: 'Create validated Schedule' })).toBeDisabled()
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Preview Schedule' })))
  await expect.element(page.getByText(/Server recurrence preview/)).toBeVisible()
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Create validated Schedule' })))
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Confirm', exact: true })))
  await act(async () => new Promise(done => setTimeout(done, 400)))
  const body = transport.post.mock.calls.find(([url]) => url.endsWith('/schedules'))?.[1]
  expect(body.key).toBe('new.collection'); expect(body.draft.selection.artifactDefinitionVersionId).toBe('artifact-version'); expect(body.draft.selection.connectionVersionId).toBe('connection-version')
  expect(body).not.toHaveProperty('actorOrganizationId')
})
it('invalidates the preview when recurrence changes', async () => {
  await render('/schedules/new'); await fillNew()
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Preview Schedule' })))
  await expect.element(page.getByRole('button', { name: 'Create validated Schedule' })).toBeEnabled()
  await act(async () => userEvent.fill(page.getByRole('textbox', { name: 'Recurrence rule (optional)' }), 'FREQ=WEEKLY;INTERVAL=1;BYDAY=MO'))
  await expect.element(page.getByRole('button', { name: 'Create validated Schedule' })).toBeDisabled()
})
it('publishes against the server token while preserving the original precise UTC anchor', async () => {
  await render('/schedules/schedule-id')
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Preview Schedule' })))
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Publish Schedule version' })))
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Confirm', exact: true })))
  await act(async () => new Promise(done => setTimeout(done, 400)))
  const call = transport.post.mock.calls.find(([url]) => url.endsWith('/schedule-id/versions'))
  expect(call?.[1].expectedConcurrencyToken).toBe('server-token')
  expect(call?.[1].draft.recurrence.anchorUtc).toBe(recurrence.anchorUtc)
})
it('confirms lifecycle changes with exact concurrency and retains version history', async () => {
  await render('/schedules/schedule-id', session([P.artimationAutomationView, P.artimationSchedulePause]))
  await expect.element(page.getByText('Version 1 · Daily collection')).toBeVisible()
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Pause Schedule' })))
  expect(transport.post).not.toHaveBeenCalled()
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Confirm', exact: true })))
  await act(async () => new Promise(done => setTimeout(done, 400)))
  expect(transport.post.mock.calls[0][1]).toEqual({ expectedConcurrencyToken: 'server-token' })
})
it('rejects a late Target response after workspace switch', async () => {
  let resolve!: (value: unknown) => void; let signal: AbortSignal | undefined
  transport.get.mockImplementationOnce((_url: string, options: { signal: AbortSignal }) => { signal = options.signal; return new Promise(done => { resolve = done }) })
  await render('/schedules')
  await render('/schedules', session([P.artimationAutomationView], 'foreign-target'))
  await act(async () => resolve({ data: { totalCount: 1, items: [schedule] } }))
  expect(signal?.aborted).toBe(true)
  expect(document.body.textContent).not.toContain('Daily collection')
})
it('aborts an in-flight preview when permission is revoked and suppresses its receipt', async () => {
  let resolve!: (value: unknown) => void; let signal: AbortSignal | undefined
  transport.post.mockImplementationOnce((_url: string, _body: unknown, options: { signal: AbortSignal }) => { signal = options.signal; return new Promise(done => { resolve = done }) })
  await render('/schedules/new'); await fillNew()
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Preview Schedule' })))
  await render('/schedules/new', session([]))
  await act(async () => resolve({ data: { fingerprint: 'late-seal', recurrence, occurrencesUtc: [] } }))
  expect(signal?.aborted).toBe(true)
  expect(document.body.textContent).not.toContain('Server recurrence preview')
})