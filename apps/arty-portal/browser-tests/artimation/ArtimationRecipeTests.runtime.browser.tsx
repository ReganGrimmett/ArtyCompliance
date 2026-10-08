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
const api = vi.hoisted(() => ({ connections: vi.fn(), versions: vi.fn(), plan: vi.fn(), runs: vi.fn(), queue: vi.fn(), artifactQueue: vi.fn(), cancel: vi.fn(), download: vi.fn() }))
vi.mock('../../src/services/api/artimationRecipeTests', () => ({ readTestConnections: api.connections, readTestConnectionVersions: api.versions,
  prepareRecipeTest: api.plan, readRecipeTests: api.runs, queueRecipeTest: api.queue, queueArtifactRecipeTest: api.artifactQueue, cancelRecipeTest: api.cancel, downloadRecipeTestOutput: api.download }))
const target = '10000000-0000-0000-0000-000000000001'
let root: Root | null = null; let host: HTMLDivElement | null = null
function session(owner = target, permissions: string[] = Object.values(P)): ArtySessionValue {
  return { account: null, context: { organizationId: owner, organizationName: owner, targetOrganizationId: owner, targetOrganizationName: owner,
    actorOrganizationId: owner, actorOrganizationName: owner, role: 'Member', accessPath: 'DirectMember', accessGrantId: null, designation: null, token: 'test-only', permissions },
    workspaceSessionKey: `session-${owner}`, preferredWorkspaceKey: null, workspaces: [], initializing: false, busy: false, error: null,
    signIn: async () => {}, selectWorkspace: async () => {}, chooseWorkspace: () => {}, signOut: async () => {}, clearError: () => {} }
}
async function render(value = session(), ready = true, token = 'saved-token', artifactId?: string) {
  Object.assign(globalThis, { IS_REACT_ACT_ENVIRONMENT: true })
  if (!host) { host = document.createElement('div'); document.body.append(host); root = createRoot(host) }
  await act(async () => root!.render(<ThemeProvider theme={createArtyTheme('light')}><CssBaseline /><ArtySessionContext.Provider value={value}>
    <ArtimationRecipeTestControls key={artimationSessionStamp(value)} artifactId={artifactId} recipeId="recipe" token={token} serviceType="browser.service" ready={ready} retired={false}
      recipeJson={JSON.stringify({ graphVersion: 2, entryNodeId: 'root', nodes: [{ id: 'root', type: 'sequence', children: ['a', 'b'] },
        { id: 'a', type: 'action', actionType: 'browser.authenticate-microsoft', target: 'Microsoft 365' },
        { id: 'b', type: 'action', actionType: 'browser.screenshot', target: 'Conditional Access policies' }] })} />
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
it('shows the exact failed step and governed failure code without rendering inputs', async () => {
  const failed = { id: 'run', state: 'Failed', mode: 'Run', nodeId: null, createdAtUtc: '2026-10-05T00:00:00Z',
    concurrencyToken: 'server-run-token', cancellationRequested: false, failureCode: 'action.failed',
    failedNodeId: 'capture-mfa-evidence', failedActionType: 'browser.screenshot', failedActionVersion: 3,
    failedActionCode: 'browser.output_validation_failed' }
  api.runs.mockResolvedValue([failed]); await render()
  await expect.element(page.getByText('Failed step: capture-mfa-evidence · browser.screenshot@3 · browser.output_validation_failed', { exact: true })).toBeVisible()
  expect(document.body.textContent).not.toContain('contextSelectors'); expect(document.body.textContent).not.toContain('InputsJson')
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

it('previews retained test capture and provides a Downloads action without an Artifact collection mutation', async () => {
  api.runs.mockResolvedValue([{ id: 'run', state: 'Succeeded', mode: 'Run', createdAtUtc: '2026-10-05T00:00:00Z',
    concurrencyToken: 'token', outputs: [{ id: 'output', fileName: 'test-capture.png', nodeId: 'capture', bytes: 3,
      contentType: 'image/png', capturedAtUtc: '2026-10-05T00:00:00Z' }] }])
  api.download.mockResolvedValue(new Blob([Uint8Array.from(atob('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVQIHWP4z8DwHwAFgAI/ScLbtAAAAABJRU5ErkJggg=='), c => c.charCodeAt(0))], { type: 'image/png' }))
  await render()
  await expect.element(page.getByRole('button', { name: 'Download test output', exact: true })).toBeVisible()
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Preview test output', exact: true })))
  await expect.element(page.getByRole('dialog')).toBeVisible()
  await expect.element(page.getByRole('img', { name: 'Test capture: test-capture.png' })).toBeVisible()
  expect(api.download.mock.calls[0].slice(0,3)).toEqual([target, 'recipe', 'run'])
  expect(api.queue).not.toHaveBeenCalled()
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Close preview' })))
})
it('aborts an in-flight test-output transfer on organization switch and suppresses old preview bytes', async () => {
  let finish!: (value: Blob) => void
  api.runs.mockResolvedValue([{ id: 'run', state: 'Succeeded', mode: 'Run', createdAtUtc: '2026-10-05T00:00:00Z',
    concurrencyToken: 'token', outputs: [{ id: 'output', fileName: 'old-target.png', nodeId: 'capture', bytes: 3,
      contentType: 'image/png', capturedAtUtc: '2026-10-05T00:00:00Z' }] }])
  api.download.mockImplementation(() => new Promise(resolve => { finish = resolve }))
  await render()
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Preview test output', exact: true })))
  const pending = api.download.mock.lastCall![4] as AbortSignal
  api.runs.mockResolvedValue([])
  await render(session('other-target'))
  expect(pending.aborted).toBe(true)
  await act(async () => finish(new Blob([new Uint8Array([1,2,3])], { type: 'image/png' })))
  expect(document.body.textContent).not.toContain('old-target.png')
  expect(document.querySelector('[role="dialog"]')).toBeNull()
})
it('starts Artifact tests immediately without preparation, Connection selectors or Connection view permission', async () => {
  api.artifactQueue.mockResolvedValue({ id: 'run', state: 'Queued' })
  await render(session(target, [P.artimationAutomationView, P.artimationValidationTest, P.artifactView]), true, 'saved-token', 'artifact')
  await expect.element(page.getByRole('button', { name: 'Test Run', exact: true })).toBeEnabled()
  expect(document.body.textContent).not.toContain('Prepare saved test scope')
  expect(document.body.textContent).not.toContain('Test Connection')
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Test Run', exact: true })))
  expect(api.artifactQueue.mock.lastCall!.slice(0, 2)).toEqual([target, 'artifact'])
  expect(api.artifactQueue.mock.lastCall![2]).toMatchObject({ mode: 'Run', timeoutSeconds: 600 })
  expect(api.artifactQueue.mock.lastCall![2]).not.toHaveProperty('expectedConcurrencyToken')
  expect(api.artifactQueue.mock.lastCall![2]).not.toHaveProperty('connectionId')
  expect(api.connections).not.toHaveBeenCalled(); expect(api.plan).not.toHaveBeenCalled()
  await expect.element(page.getByText('Test request accepted: Queued.')).toBeVisible()
})
it('keeps Artifact test scope, progress, failures and receipts human-readable', async () => {
  api.runs.mockResolvedValue([{
    id: 'active', state: 'Running', mode: 'Step', nodeId: 'a', createdAtUtc: new Date().toISOString(), startedAtUtc: new Date().toISOString(),
    failureCode: 'runner.internal_code', failedNodeId: 'b', failedActionType: 'browser.screenshot', failedActionVersion: 3,
    failedActionCode: 'browser.output_validation_failed', completionFingerprint: 'private-fingerprint',
    progress: { admittedActions: 2, completedActions: 1, activeSteps: [{ nodeId: 'a', actionType: 'browser.authenticate-microsoft', actionVersion: 1, startedAtUtc: new Date().toISOString() }] }
  }])
  await render(session(target, [P.artimationAutomationView, P.artimationValidationTest, P.artifactView]), true, 'saved-token', 'artifact')
  await choose('Test mode', 'Test Step')
  await choose('Test starting or ending step', '1. Interactive Sign-In: Microsoft 365')
  await expect.element(page.getByText(/Requested .* · Interactive Sign-In: Microsoft 365/)).toBeVisible()
  await expect.element(page.getByText(/Current step: Interactive Sign-In: Microsoft 365/)).toBeVisible()
  await expect.element(page.getByText('Failed step: Screenshot: Conditional Access policies', { exact: true })).toBeVisible()
  await expect.element(page.getByText('Completion receipt verified.', { exact: true })).toBeVisible()
  expect(document.body.textContent).not.toContain('runner.internal_code')
  expect(document.body.textContent).not.toContain('browser.output_validation_failed')
  expect(document.body.textContent).not.toContain('private-fingerprint')
  expect(document.body.textContent).not.toContain('a · action')
})
it('shows queued waits and persisted active action progress without pretending to stream Chromium', async () => {
  api.runs.mockResolvedValue([
    { id: 'queued', state: 'Queued', createdAtUtc: new Date().toISOString(), mode: 'Run' },
    { id: 'active', state: 'Running', createdAtUtc: new Date().toISOString(), mode: 'Run', startedAtUtc: new Date().toISOString(),
      progress: { admittedActions: 4, completedActions: 3, activeSteps: [{ nodeId: 'microsoft-sign-in', actionType: 'browser.authenticate-microsoft', actionVersion: 1, startedAtUtc: new Date().toISOString() }] } },
    { id: 'uncertain', state: 'InDoubt', createdAtUtc: new Date().toISOString(), mode: 'Run', failedNodeId: 'capture-evidence' },
  ])
  await render()
  await expect.element(page.getByText(/Waiting for an available authorized runner/)).toBeVisible()
  await expect.element(page.getByText('3 completed / 4 admitted actions')).toBeVisible()
  await expect.element(page.getByText(/Current step: microsoft-sign-in/)).toBeVisible()
  await expect.element(page.getByText(/Chromium runs on the runner computer/)).toBeVisible()
  await expect.element(page.getByText(/Unverified captures are withheld/)).toBeVisible()
})
