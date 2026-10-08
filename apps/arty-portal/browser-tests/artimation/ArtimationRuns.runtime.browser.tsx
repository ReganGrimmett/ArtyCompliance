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
import ArtimationRunsPage from '../../src/features/artimation/ArtimationRunsPage'
import { ArtimationRunDetailPage } from '../../src/features/artimation/ArtimationRunDetail'
import ArtimationCollectAction from '../../src/features/artimation/ArtimationCollectAction'
const transport = vi.hoisted(() => ({ get: vi.fn(), post: vi.fn() }))
vi.mock('../../src/services/api/client', () => ({ apiClient: transport }))
const target = '10000000-0000-0000-0000-000000000001'
const job = { id: 'job-id', executionId: 'execution-id', executionBindingId: 'binding-id', correlationId: 'correlation-id', targetOrganizationId: target, assessmentId: null, idempotencyKey: 'original-key', runnerType: 'Web', cloudEnvironment: 'Commercial', state: 'Failed', attemptCount: 1, maxAttempts: 3, retryBaseDelaySeconds: 10, timeoutSeconds: 600, cancellationRequested: false, concurrencyToken: 'server-token', createdAtUtc: '2026-10-05T00:00:00Z', queuedAtUtc: '2026-10-05T00:00:00Z', startedAtUtc: null, completedAtUtc: '2026-10-05T00:01:00Z', nextAttemptAtUtc: null }
const automation = { artifactDefinitionId: 'artifact-id', artifactDefinitionVersionId: 'artifact-version', name: 'Governed collection', versionNumber: 2, recipeVersionId: 'recipe-version', artifactFingerprint: 'artifact-seal' }
let host: HTMLDivElement | null = null; let root: Root | null = null; const admitted = vi.fn()
function session(permissions = Object.values(P), owner = target): ArtySessionValue {
  return { account: null, context: { organizationId: owner, organizationName: 'Target', targetOrganizationId: owner, targetOrganizationName: 'Target', actorOrganizationId: owner, actorOrganizationName: 'Actor', role: 'Member', accessPath: 'DirectMember', accessGrantId: null, designation: null, token: 'test-only', permissions }, workspaceSessionKey: `session-${owner}`, preferredWorkspaceKey: null, workspaces: [], initializing: false, busy: false, error: null, signIn: async () => {}, selectWorkspace: async () => {}, chooseWorkspace: () => {}, signOut: async () => {}, clearError: () => {} }
}
async function render(path: string, value = session()) {
  Object.assign(globalThis, { IS_REACT_ACT_ENVIRONMENT: true })
  if (!host) { host = document.createElement('div'); document.body.append(host); root = createRoot(host) }
  await act(async () => root!.render(<ThemeProvider theme={createArtyTheme('light')}><CssBaseline /><ArtySessionContext.Provider value={value}><MemoryRouter initialEntries={[path]}><Routes>
    <Route path="/runs" element={<ArtimationRunsPage />} /><Route path="/runs/:runId" element={<ArtimationRunDetailPage />} />
    <Route path="/assessment-collection" element={<ArtimationCollectAction definitionId="artifact-id" versionId="artifact-version" assessmentId="assessment-id" expectedTargetOrganizationId={target} label="Collect Now" />} />
    <Route path="/collection" element={<ArtimationCollectAction definitionId="artifact-id" versionId="artifact-version" label="Run Now" onAdmitted={admitted} />} />
  </Routes></MemoryRouter></ArtySessionContext.Provider></ThemeProvider>))
}
beforeEach(() => {
  transport.get.mockImplementation(async (url: string) => {
    if (url.endsWith('/assessments')) return { data: [] }
    if (url.endsWith('/artifact-automations')) return { data: { skip: 0, take: 25, totalCount: 1, items: [{ artifactId: 'origin-artifact', artifactName: 'Conditional Access Policy', targetOrganizationId: target, recipeId: 'recipe-id', recipeVersionId: 'recipe-version', state: 'Published', scheduleExpression: null }] } }
    if (url.endsWith('/artifacts/library/origin-artifact/automation-ui/collect')) return { data: { targetOrganizationId: target, item: { artifactId: 'origin-artifact', name: 'Conditional Access Policy', collectionMethod: 'Automatic', available: true, unavailableReason: null, latestEvidence: null }, assessments: [] } }
    if (url.endsWith('/jobs/job-id')) return { data: job }
    if (url.endsWith('/runs/job-id/operational-state')) return { data: { targetOrganizationId: target, jobId: job.id, state: job.state, asOfUtc: job.createdAtUtc, summary: { originArtifactId: null, artifactName: null, artifactDefinitionId: 'definition', artifactDefinitionVersionId: 'definition-version', recipeId: 'recipe', recipeVersionId: 'recipe-version', recipeName: null, recipeVersionNumber: null, runnerInstanceId: null, nodeCount: 0, runningNodeCount: 0, settledNodeCount: 0, evidenceState: null, outputCount: null, completedOutputCount: null }, nodes: { skip: 0, take: 100, totalCount: 0, items: [] }, attempts: { skip: 0, take: 25, totalCount: 0, items: [] }, provenance: null, transitions: null } }
    if (url.endsWith('/connections')) return { data: { totalCount: 1, items: [{ id: 'connection-id', targetOrganizationId: target, key: 'approved.connection', serviceType: 'portal', status: 'Active' }] } }
    if (url.endsWith('/connections/connection-id/versions')) return { data: { connectionId: 'connection-id', totalCount: 1, items: [{ connectionId: 'connection-id', connectionVersionId: 'connection-version', targetOrganizationId: target, versionNumber: 1, cloudEnvironment: 'Commercial' }] } }
    if (url.endsWith('/artifact-version')) return { data: automation }
    return { data: { skip: 0, take: 25, totalCount: 1, items: [job] } }
  })
  transport.post.mockImplementation(async (_url: string, body: { idempotencyKey: string }) => ({ data: { admissionId: 'receipt', wasReplay: false, job: { ...job, id: 'new-job', executionId: 'new-execution', state: 'Queued', idempotencyKey: body.idempotencyKey, assessmentId: 'assessmentId' in body ? body.assessmentId : null } } }))
})
afterEach(async () => { try { if (host) await assertArtimationAccessibility(host) } finally { await act(async () => root?.unmount()); host?.remove(); host = null; root = null; vi.resetAllMocks() } })
async function chooseConnection() {
  await expect.element(page.getByRole('combobox', { name: 'Collection Connection', exact: true })).toBeVisible()
  await act(async () => userEvent.click(page.getByRole('combobox', { name: 'Collection Connection', exact: true })))
  await act(async () => userEvent.click(page.getByRole('option', { name: /approved.connection/ })))
  await act(async () => new Promise(done => setTimeout(done, 400)))
  await act(async () => userEvent.click(page.getByRole('combobox', { name: 'Collection Connection version' })))
  await act(async () => userEvent.click(page.getByRole('option', { name: /Version 1/ })))
  await act(async () => new Promise(done => setTimeout(done, 400)))
}
it('renders persisted run counts and suppresses collection without granular permissions', async () => {
  await render('/runs', session([P.artimationRunsView]))
  await expect.element(page.getByRole('link', { name: 'Secure browser collection · Failed' })).toBeVisible()
  expect(document.body.textContent).toContain('1 runs')
  expect(document.body.textContent).not.toContain('+ Run Collection')
  expect(document.body.textContent).not.toContain('job-id')
})
it('runs a configured Artifact from the global Runs page without technical selectors', async () => {
  await render('/runs')
  await act(async () => userEvent.click(page.getByRole('button', { name: '+ Run Collection', exact: true })))
  await act(async () => userEvent.click(page.getByRole('combobox', { name: 'Artifact to collect' })))
  await act(async () => userEvent.click(page.getByRole('option', { name: /Conditional Access Policy/ })))
  await act(async () => new Promise(done => setTimeout(done, 400)))
  expect(document.body.textContent).not.toContain('Artifact automation version')
  expect(document.body.textContent).not.toContain('Recipe version')
  expect(document.body.textContent).not.toContain('Collection Connection')
  expect(document.body.textContent).not.toContain('Runtime variables (JSON)')
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Confirm collection' })))
  await expect.element(page.getByText(/Initial admission state: Queued/)).toBeVisible()
  const call = transport.post.mock.calls.find(([url]) => String(url).endsWith('/artifacts/library/origin-artifact/automation-ui/collect'))
  expect(call?.[1]).toEqual({ idempotencyKey: expect.any(String), assessmentId: null })
})
it('uses exact server tokens and a new execution receipt for retry', async () => {
  await render('/runs/job-id')
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Retry', exact: true })))
  expect(transport.post).not.toHaveBeenCalled()
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Confirm', exact: true })))
  await act(async () => new Promise(done => setTimeout(done, 400)))
  await expect.element(page.getByText(/New collection status: Waiting to start/)).toBeVisible()
  expect(transport.post.mock.calls[0][0]).toContain('/jobs/job-id/retry')
  expect(transport.post.mock.calls[0][1]).toEqual({ expectedConcurrencyToken: 'server-token', idempotencyKey: expect.any(String) })
  await expect.element(page.getByRole('link', { name: 'View new run' })).toHaveAttribute('href', '/compliance/artimation/runs/new-job')
})
it('recovers an unknown continuation using the identical request body', async () => {
  transport.post.mockRejectedValueOnce(new Error('delivery unknown'))
  await render('/runs/job-id')
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Re-run', exact: true })))
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Confirm', exact: true })))
  await act(async () => new Promise(done => setTimeout(done, 400)))
  await expect.element(page.getByText(/ARTY could not verify the result/)).toBeVisible()
  const original = transport.post.mock.calls[0][1]
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Confirm', exact: true })))
  await act(async () => new Promise(done => setTimeout(done, 400)))
  expect(transport.post.mock.calls[1][1]).toEqual(original)
  await expect.element(page.getByText(/New collection status: Waiting to start/)).toBeVisible()
})
it('keeps cancellation requested distinct from final cancellation', async () => {
  transport.get.mockImplementation(async () => ({ data: { ...job, state: 'Running', cancellationRequested: true, completedAtUtc: null } }))
  transport.get.mockImplementationOnce(async () => ({ data: { ...job, state: 'Running', completedAtUtc: null } }))
  transport.post.mockResolvedValueOnce({ data: { ...job, state: 'Running', cancellationRequested: true } })
  await render('/runs/job-id')
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Cancel run' })))
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Confirm', exact: true })))
  await act(async () => new Promise(done => setTimeout(done, 400)))
  expect(transport.post).toHaveBeenCalledWith(expect.stringContaining('/cancel'), { expectedConcurrencyToken: 'server-token' }, expect.objectContaining({ signal: expect.any(AbortSignal) }))
  await expect.element(page.getByText(/Cancellation requested. Current status remains In progress/)).toBeVisible()
  expect(document.body.textContent).not.toContain('run · Cancelled')
})
it('keeps exact execution identifiers in the authorized Technical details section', async () => {
  await render('/runs/job-id')
  await expect.element(page.getByText('Execution: execution-id', { exact: true })).not.toBeVisible()
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Technical details', exact: true })))
  await expect.element(page.getByText('Execution: execution-id', { exact: true })).toBeVisible()
  await expect.element(page.getByText('Correlation: correlation-id', { exact: true })).toBeVisible()

  await render('/runs/job-id', session([P.artimationRunsView]))
  expect(document.body.textContent).not.toContain('Technical details')
  expect(document.body.textContent).not.toContain('execution-id')
})
it('queues exact Artifact and Connection versions without reporting collection success', async () => {
  await render('/collection')
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Run Now' })))
  await chooseConnection()
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Queue collection' })))
  await expect.element(page.getByText(/Admission does not establish successful collection/)).toBeVisible()
  expect(admitted).toHaveBeenCalledOnce()
  expect(transport.post.mock.calls[0][1]).toEqual({ artifactDefinitionId: 'artifact-id', artifactDefinitionVersionId: 'artifact-version', connectionId: 'connection-id', connectionVersionId: 'connection-version', assessmentId: null, idempotencyKey: expect.any(String), initialVariablesJson: '{}' })
})
it('pins an unknown manual admission and retries only its original key and selectors', async () => {
  transport.post.mockRejectedValueOnce(new Error('unknown'))
  await render('/collection')
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Run Now' })))
  await chooseConnection()
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Queue collection' })))
  await expect.element(page.getByRole('textbox', { name: 'Runtime variables (JSON)' })).toBeDisabled()
  const original = transport.post.mock.calls[0][1]
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Retry original admission' })))
  expect(transport.post.mock.calls[1][1]).toEqual(original)
})
it('aborts pending continuation and hides late receipts after a Target switch', async () => {
  let resolve!: (value: unknown) => void; let signal: AbortSignal | undefined
  transport.post.mockImplementationOnce((_url: string, _body: unknown, options: { signal: AbortSignal }) => { signal = options.signal; return new Promise(done => { resolve = done }) })
  await render('/runs/job-id')
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Retry', exact: true })))
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Confirm', exact: true })))
  await act(async () => new Promise(done => setTimeout(done, 400)))
  const key = transport.post.mock.calls[0][1].idempotencyKey
  await render('/runs/job-id', session([], 'other-target'))
  await act(async () => resolve({ data: { admissionId: 'late', job: { ...job, id: 'new-job', executionId: 'new-execution', idempotencyKey: key } } }))
  expect(signal?.aborted).toBe(true)
  expect(document.body.textContent).not.toContain('View new run')
})
it('blocks stale run detail and does not expose forbidden retry actions', async () => {
  transport.get.mockResolvedValueOnce({ data: { ...job, targetOrganizationId: 'foreign-target' } })
  await render('/runs/job-id', session([P.artimationRunsView]))
  await expect.element(page.getByText(/current workspace data could not be verified/)).toBeVisible()
  expect(document.body.textContent).not.toContain('Retry this run')
  expect(transport.post).not.toHaveBeenCalled()
})
it('queues the original Assessment context and rejects a mismatched Target toolbar', async () => {
  await render('/assessment-collection')
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Collect Now' })))
  await chooseConnection()
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Queue collection' })))
  await expect.element(page.getByText(/Persisted run state: Queued/)).toBeVisible()
  expect(transport.post.mock.calls[0][1].assessmentId).toBe('assessment-id')
  await render('/assessment-collection', session(Object.values(P), 'foreign-target'))
  expect(document.body.textContent).not.toContain('Collect Now')
})
