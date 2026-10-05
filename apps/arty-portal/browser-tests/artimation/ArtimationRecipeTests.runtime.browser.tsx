import { assertArtimationAccessibility } from './accessibility'
import { act } from 'react'
import { createRoot, type Root } from 'react-dom/client'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { page, userEvent } from 'vitest/browser'
import { ThemeProvider, CssBaseline } from '@mui/material'
import { createArtyTheme } from '../../src/app/theme'
import { ArtySessionContext, type ArtySessionValue } from '../../src/auth/ArtySessionContext'
import { artyPermissions as P } from '../../src/auth/permissions'
import ArtimationRecipeTestControls from '../../src/features/artimation/ArtimationRecipeTestControls'
import { artimationSessionStamp } from '../../src/features/artimation/artimationWorkspaceModel'
const api = vi.hoisted(() => ({ connections: vi.fn(), versions: vi.fn(), plan: vi.fn(), runs: vi.fn(), queue: vi.fn(), cancel: vi.fn() }))
vi.mock('../../src/services/api/artimationRecipeTests', () => ({ readTestConnections: api.connections, readTestConnectionVersions: api.versions,
  prepareRecipeTest: api.plan, readRecipeTests: api.runs, queueRecipeTest: api.queue, cancelRecipeTest: api.cancel }))
const target = '10000000-0000-0000-0000-000000000001'
let root: Root | null = null; let host: HTMLDivElement | null = null
function session(owner = target, permissions: string[] = Object.values(P)): ArtySessionValue {
  return { account: null, context: { organizationId: owner, organizationName: owner, targetOrganizationId: owner, targetOrganizationName: owner,
    actorOrganizationId: owner, actorOrganizationName: owner, role: 'Member', accessPath: 'DirectMember', accessGrantId: null, designation: null, token: 'test-only', permissions },
    workspaceSessionKey: `session-${owner}`, preferredWorkspaceKey: null, workspaces: [], initializing: false, busy: false, error: null,
    signIn: async () => {}, selectWorkspace: async () => {}, chooseWorkspace: () => {}, signOut: async () => {}, clearError: () => {} }
}
async function render(value = session(), ready = true, token = 'saved-token') {
  Object.assign(globalThis, { IS_REACT_ACT_ENVIRONMENT: true })
  if (!host) { host = document.createElement('div'); document.body.append(host); root = createRoot(host) }
  await act(async () => root!.render(<ThemeProvider theme={createArtyTheme('light')}><CssBaseline /><ArtySessionContext.Provider value={value}>
    <ArtimationRecipeTestControls key={artimationSessionStamp(value)} recipeId="recipe" token={token} serviceType="browser.service" ready={ready} retired={false}
      recipeJson={JSON.stringify({ graphVersion: 2, entryNodeId: 'root', nodes: [{ id: 'root', type: 'sequence' }, { id: 'a', type: 'action' }, { id: 'b', type: 'action' }] })} />
  </ArtySessionContext.Provider></ThemeProvider>))
}
async function choose(label: string, option: string) {
  await act(async () => userEvent.click(page.getByRole('combobox', { name: label, exact: true })))
  await act(async () => userEvent.click(page.getByRole('option', { name: option, exact: true })))
  await act(async () => new Promise<void>(resolve => window.setTimeout(resolve, 400)))
  await expect.poll(() => document.querySelector('.MuiPopover-root')).toBeNull()
}
async function selectConnection() { await choose('Test Connection', 'approved.web · browser.service'); await choose('Test Connection version', 'Version 3 · Commercial') }
beforeEach(() => {
  api.connections.mockResolvedValue({ skip: 0, take: 25, totalCount: 1, items: [{ id: 'connection', key: 'approved.web', targetOrganizationId: target, serviceType: 'browser.service', status: 'Active', currentPublishedVersionNumber: 3 }] })
  api.versions.mockResolvedValue({ connectionId: 'connection', skip: 0, take: 25, totalCount: 1, items: [{ connectionId: 'connection', connectionVersionId: 'version', targetOrganizationId: target, versionNumber: 3, cloudEnvironment: 'Commercial' }] })
  api.plan.mockImplementation(async (_target, recipeId, token, mode, nodeId) => ({ recipeId, draftConcurrencyToken: token, draftFingerprint: 'draft', scope: { mode, nodeId, nodeIds: nodeId ? [nodeId] : ['root', 'a', 'b'], fingerprint: 'scope' } }))
  api.runs.mockResolvedValue([]); api.queue.mockResolvedValue({ id: 'run', state: 'Queued' }); api.cancel.mockResolvedValue({})
})
afterEach(async () => { try { if (host) await assertArtimationAccessibility(host) } finally { await act(async () => root?.unmount()); host?.remove(); root = null; host = null; vi.resetAllMocks() } })
it('prepares all five saved scope modes and submits only exact selected Connection and saved token', async () => {
  await render(); await selectConnection()
  for (const [mode, label] of [['Step', 'Test Step'], ['Branch', 'Test Branch'], ['From', 'Run From Here'], ['Through', 'Run Through Here'], ['Run', 'Test Run']]) {
    await choose('Test mode', label)
    if (mode !== 'Run') await choose('Test starting or ending step', 'a · action')
    await act(async () => userEvent.click(page.getByRole('button', { name: 'Prepare saved test scope' })))
    await expect.element(page.getByRole('button', { name: `Queue ${label}`, exact: true })).toBeEnabled()
    await act(async () => userEvent.click(page.getByRole('button', { name: `Queue ${label}`, exact: true })))
    const body = api.queue.mock.lastCall![2]
    expect(body).toMatchObject({ expectedConcurrencyToken: 'saved-token', mode, nodeId: mode === 'Run' ? null : 'a', connectionId: 'connection', connectionVersionId: 'version', initialVariables: {}, timeoutSeconds: 120 })
    expect(body.requestId).toMatch(/^[a-f0-9-]{36}$/); expect(body).not.toHaveProperty('succeeded'); expect(body).not.toHaveProperty('actorOrganizationId')
    await expect.element(page.getByText('Test request accepted: Queued.')).toBeVisible()
  }
  expect(api.plan).toHaveBeenCalledTimes(5); expect(api.queue).toHaveBeenCalledTimes(5)
})
it('blocks unsaved drafts and invalidates a prepared plan when the saved token changes', async () => {
  await render(session(), false); await expect.element(page.getByRole('button', { name: 'Prepare saved test scope' })).toBeDisabled(); expect(api.plan).not.toHaveBeenCalled()
  await render(); await selectConnection(); await act(async () => userEvent.click(page.getByRole('button', { name: 'Prepare saved test scope' })))
  await expect.element(page.getByRole('button', { name: 'Queue Test Run' })).toBeEnabled()
  await render(session(), true, 'next-token'); await expect.element(page.getByRole('button', { name: 'Queue Test Run' })).toBeDisabled()
  expect(document.body.textContent).not.toContain('Prepared Test Run:')
})
it('reuses the original request after uncertain queue delivery and preserves malformed variable edits', async () => {
  await render(); await selectConnection(); await act(async () => userEvent.click(page.getByRole('button', { name: 'Prepare saved test scope' })))
  await act(async () => userEvent.fill(page.getByRole('textbox', { name: 'Test variable values' }), '{'))
  await expect.element(page.getByRole('button', { name: 'Queue Test Run' })).toBeDisabled()
  await act(async () => userEvent.fill(page.getByRole('textbox', { name: 'Test variable values' }), '{}'))
  api.queue.mockRejectedValueOnce(new Error('uncertain'))
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Queue Test Run' })))
  await expect.element(page.getByText(/The operation could not be verified/)).toBeVisible()
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Queue Test Run' })))
  expect(api.queue.mock.calls[0][2].requestId).toBe(api.queue.mock.calls[1][2].requestId)
})
it('shows persisted receipts and cancels only the original server run token', async () => {
  const run = { id: 'run', state: 'Running', mode: 'Step', nodeId: 'a', createdAtUtc: '2026-10-05T00:00:00Z', concurrencyToken: 'server-run-token', cancellationRequested: false }
  api.runs.mockResolvedValue([run]); await render()
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Cancel Recipe test' })))
  expect(api.cancel.mock.calls[0].slice(0, 3)).toEqual([target, 'recipe', run])
  api.runs.mockResolvedValue([{ ...run, state: 'Succeeded', completedAtUtc: '2026-10-05T00:01:00Z', completionFingerprint: 'verified-receipt' }])
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Refresh Recipe tests' })))
  await expect.element(page.getByText('Completion receipt: verified-receipt')).toBeVisible(); expect(document.body.textContent).not.toContain('Cancel Recipe test')
})
it('aborts queued responses and removes old test state on organization change', async () => {
  let finish!: (value: unknown) => void; api.queue.mockImplementation(() => new Promise(resolve => { finish = resolve }))
  await render(); await selectConnection(); await act(async () => userEvent.click(page.getByRole('button', { name: 'Prepare saved test scope' })))
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Queue Test Run' })))
  const signal = api.queue.mock.lastCall![3] as AbortSignal
  await render(session('other-target')); expect(signal.aborted).toBe(true)
  await act(async () => finish({ state: 'Succeeded' })); expect(document.body.textContent).not.toContain('Test request accepted: Succeeded')
})
it('does not request Connection selection without its granular permission', async () => {
  await render(session(target, [P.artimationAutomationView, P.artimationValidationTest]))
  await expect.element(page.getByText('Connection view permission is required to select an approved test Connection.')).toBeVisible()
  expect(api.connections).not.toHaveBeenCalled(); await expect.element(page.getByRole('button', { name: 'Queue Test Run' })).toBeDisabled()
})
it('preserves verified Recipe test state through background outage and stops after receipt settlement', async () => {
  const running = { id: 'run', state: 'Running', mode: 'Run', nodeId: null, createdAtUtc: '2026-10-05T00:00:00Z', concurrencyToken: 'run-token', cancellationRequested: false }
  api.runs.mockResolvedValueOnce([running]).mockRejectedValueOnce(new Error('temporary outage')).mockResolvedValue([{ ...running, state: 'Succeeded', completionFingerprint: 'persisted-receipt' }])
  await render(); await expect.element(page.getByText('Test Run · Running', { exact: true })).toBeVisible()
  await expect.element(page.getByText(/current workspace data could not be verified/)).toBeVisible({ timeout: 8000 })
  await expect.element(page.getByText('Test Run · Running', { exact: true })).toBeVisible()
  await expect.element(page.getByText('Completion receipt: persisted-receipt')).toBeVisible({ timeout: 8000 })
  const count = api.runs.mock.calls.length; await act(async () => new Promise(done => setTimeout(done, 5300))); expect(api.runs.mock.calls.length).toBe(count)
}, 25000)
it('does not overlap slow Recipe test reads and suppresses their old-target response', async () => {
  const running = { id: 'run', state: 'Running', mode: 'Step', nodeId: 'a', createdAtUtc: '2026-10-05T00:00:00Z', concurrencyToken: 'run-token', cancellationRequested: false }
  let finish!: (value: unknown) => void; let signal: AbortSignal | undefined
  api.runs.mockResolvedValue([]).mockResolvedValueOnce([running]).mockImplementationOnce((_target: string, _recipe: string, nextSignal: AbortSignal) => { signal = nextSignal; return new Promise(done => { finish = done }) })
  await render(); await expect.element(page.getByText('Test Step · Running', { exact: true })).toBeVisible()
  await act(async () => new Promise(done => setTimeout(done, 5300))); expect(api.runs.mock.calls.length).toBe(2)
  await act(async () => new Promise(done => setTimeout(done, 5300))); expect(api.runs.mock.calls.length).toBe(2)
  await render(session('other-target')); expect(signal?.aborted).toBe(true)
  await act(async () => finish([{ ...running, state: 'Succeeded', completionFingerprint: 'old-target-receipt' }]))
  expect(document.body.textContent).not.toContain('old-target-receipt'); expect(document.body.textContent).not.toContain('Test Step · Running')
}, 20000)