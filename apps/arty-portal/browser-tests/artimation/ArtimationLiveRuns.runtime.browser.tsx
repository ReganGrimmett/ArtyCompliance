import { act } from 'react'
import { createRoot, type Root } from 'react-dom/client'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { page } from 'vitest/browser'
import { MemoryRouter, Routes, Route } from 'react-router-dom'
import { ArtySessionContext, type ArtySessionValue } from '../../src/auth/ArtySessionContext'
import { artyPermissions as P } from '../../src/auth/permissions'
import { ArtimationRunDetailPage } from '../../src/features/artimation/ArtimationRunDetail'
const transport = vi.hoisted(() => ({ get: vi.fn(), post: vi.fn() }))
vi.mock('../../src/services/api/client', () => ({ apiClient: transport }))
// Isolate job polling; independent node/attempt observation polling has its own affected acceptance suite.
vi.mock('../../src/features/artimation/ArtimationRunOperationalStatePanel', () => ({ default: () => null }))
const target = '10000000-0000-0000-0000-000000000001'
const job = { id: 'job-id', executionId: 'execution-id', executionBindingId: 'binding-id', correlationId: 'correlation-id', targetOrganizationId: target, assessmentId: null, idempotencyKey: 'original-key', runnerType: 'Web', cloudEnvironment: 'Commercial', state: 'Failed', attemptCount: 1, maxAttempts: 3, retryBaseDelaySeconds: 10, timeoutSeconds: 600, cancellationRequested: false, concurrencyToken: 'server-token', createdAtUtc: '2026-10-05T00:00:00Z', queuedAtUtc: '2026-10-05T00:00:00Z', startedAtUtc: null, completedAtUtc: '2026-10-05T00:01:00Z', nextAttemptAtUtc: null }
let host: HTMLDivElement | null = null; let root: Root | null = null
function session(permissions = Object.values(P), owner = target): ArtySessionValue {
  return { account: null, context: { organizationId: owner, organizationName: 'Acceptance Target', targetOrganizationId: owner, targetOrganizationName: 'Acceptance Target', actorOrganizationId: owner, actorOrganizationName: 'Acceptance Actor', role: 'Member', accessPath: 'DirectMember', accessGrantId: null, designation: null, token: 'test-only', permissions }, workspaceSessionKey: `session-${owner}`, preferredWorkspaceKey: null, workspaces: [], initializing: false, busy: false, error: null, signIn: async () => {}, selectWorkspace: async () => {}, chooseWorkspace: () => {}, signOut: async () => {}, clearError: () => {} }
}
async function render(path: string, value = session()) {
  Object.assign(globalThis, { IS_REACT_ACT_ENVIRONMENT: true })
  if (!host) { host = document.createElement('div'); document.body.append(host); root = createRoot(host) }
  await act(async () => root!.render(<ArtySessionContext.Provider value={value}><MemoryRouter initialEntries={[path]}><Routes>
    <Route path="/runs/:runId" element={<ArtimationRunDetailPage />} />
  </Routes></MemoryRouter></ArtySessionContext.Provider>))
}
beforeEach(() => { transport.get.mockResolvedValue({ data: job }) })
afterEach(async () => { await act(async () => root?.unmount()); host?.remove(); host = null; root = null; vi.resetAllMocks() })

it('refreshes active state without manual input and stops after terminal settlement', async () => {
  transport.get.mockResolvedValueOnce({ data: { ...job, state: 'Running', completedAtUtc: null } })
    .mockResolvedValueOnce({ data: { ...job, state: 'Succeeded', concurrencyToken: 'settled-token' } })
  await render('/runs/job-id', session([P.artimationRunsView]))
  await expect.element(page.getByRole('heading', { name: 'Secure browser collection · In progress' })).toBeVisible()
  await act(async () => new Promise(done => setTimeout(done, 5300)))
  await expect.element(page.getByRole('heading', { name: 'Secure browser collection · Completed' })).toBeVisible()
  await expect.element(page.getByText(/Execution settled; automatic refresh stopped/)).toBeVisible()
  const count = transport.get.mock.calls.length
  await act(async () => new Promise(done => setTimeout(done, 5300)))
  expect(transport.get.mock.calls.length).toBe(count)
}, 20000)

it('does not overlap a slow live read and aborts it on a Target change', async () => {
  let resolve!: (value: unknown) => void; let signal: AbortSignal | undefined
  transport.get.mockResolvedValueOnce({ data: { ...job, state: 'Running', completedAtUtc: null } })
    .mockImplementationOnce((_url: string, options: { signal: AbortSignal }) => {
      signal = options.signal; return new Promise(done => { resolve = done })
    })
  await render('/runs/job-id', session([P.artimationRunsView]))
  await act(async () => new Promise(done => setTimeout(done, 5300)))
  expect(transport.get.mock.calls.length).toBe(2)
  await act(async () => new Promise(done => setTimeout(done, 5300)))
  expect(transport.get.mock.calls.length).toBe(2)
  await render('/runs/job-id', session([], 'other-target'))
  expect(signal?.aborted).toBe(true)
  await act(async () => resolve({ data: { ...job, state: 'Succeeded' } }))
  expect(document.body.textContent).not.toContain('Secure browser collection · Completed')
}, 20000)

it('retains last verified state on refresh failure and recovers without claiming success', async () => {
  transport.get.mockResolvedValueOnce({ data: { ...job, state: 'Running', completedAtUtc: null } })
    .mockRejectedValueOnce(new Error('unavailable'))
    .mockResolvedValueOnce({ data: { ...job, state: 'Succeeded', concurrencyToken: 'settled-token' } })
  await render('/runs/job-id')
  await act(async () => new Promise(done => setTimeout(done, 5300)))
  await expect.element(page.getByText(/Live updates unavailable/)).toBeVisible()
  await expect.element(page.getByRole('heading', { name: 'Secure browser collection · In progress' })).toBeVisible()
  await expect.element(page.getByRole('button', { name: 'Cancel run' })).toBeDisabled()
  await act(async () => new Promise(done => setTimeout(done, 5300)))
  await expect.element(page.getByRole('heading', { name: 'Secure browser collection · Completed' })).toBeVisible()
}, 20000)
