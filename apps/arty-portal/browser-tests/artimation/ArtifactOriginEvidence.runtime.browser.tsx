import { act } from 'react'
import { createRoot, type Root } from 'react-dom/client'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { page, userEvent } from 'vitest/browser'
import { CssBaseline, ThemeProvider } from '@mui/material'
import { MemoryRouter } from 'react-router-dom'
import { createArtyTheme } from '../../src/app/theme'
import { ArtySessionContext, type ArtySessionValue } from '../../src/auth/ArtySessionContext'
import { artyPermissions as P } from '../../src/auth/permissions'
import ArtifactAutomationRunHistory from '../../src/features/artimation/ArtifactAutomationRunHistory'
import { assertArtimationAccessibility } from './accessibility'
import ArtifactVersionHistoryWorkspace from '../../src/features/artifacts/components/workspace/ArtifactVersionHistoryWorkspace'
import type { OrganizationArtifactLibraryItem } from '../../src/services/api/organizationArtifacts'
const transport = vi.hoisted(() => ({ get: vi.fn(), post: vi.fn() }))
vi.mock('../../src/services/api/client', () => ({ apiClient: transport }))
const target = '10000000-0000-0000-0000-000000000001'; const artifactId = '20000000-0000-0000-0000-000000000001'
const job = { id: 'job-id', originArtifactId: artifactId, executionId: 'execution-id', executionBindingId: 'binding-id', correlationId: 'correlation-id', targetOrganizationId: target,
  assessmentId: null, idempotencyKey: 'original-key', runnerType: 'Web', cloudEnvironment: 'Commercial', state: 'Succeeded', attemptCount: 1, maxAttempts: 3,
  retryBaseDelaySeconds: 10, timeoutSeconds: 600, cancellationRequested: false, concurrencyToken: 'server-token', createdAtUtc: '2026-10-05T00:00:00Z',
  queuedAtUtc: '2026-10-05T00:00:00Z', startedAtUtc: '2026-10-05T00:00:01Z', completedAtUtc: '2026-10-05T00:01:00Z', nextAttemptAtUtc: null }
const runtime = { targetOrganizationId: target, artifactId, activeRunCount: 0, runs: { skip: 0, take: 25, totalCount: 1, items: [{ ...job,
  artifactDefinitionVersionId: 'definition-version', recipeVersionId: 'recipe-version', connectionId: 'connection', connectionVersionId: 'connection-version',
  evidenceState: 'Quarantined', outputCount: 1, completedOutputCount: 1 }] } }
const evidence = { targetOrganizationId: target, jobId: job.id, assessmentId: null, originArtifactId: artifactId, materializationId: 'materialization-id',
  state: 'Quarantined', outputCount: 1, completedOutputCount: 1, completedAtUtc: job.completedAtUtc, outputs: [{ outputId: 'output-id', outputKey: 'capture', kind: 'Screenshot',
    isPrimary: true, artifactId, artifactVersionId: 'version-id', completedAtUtc: job.completedAtUtc }] }
let root: Root | null = null; let host: HTMLDivElement | null = null
function session(permissions = Object.values(P), owner = target): ArtySessionValue {
  return { account: null, context: { organizationId: owner, organizationName: 'Acceptance Target', targetOrganizationId: owner, targetOrganizationName: 'Acceptance Target',
    actorOrganizationId: owner, actorOrganizationName: 'Acceptance Actor', role: 'Member', accessPath: 'DirectMember', accessGrantId: null, designation: null, token: 'test-only', permissions },
    workspaceSessionKey: `session-${owner}`, preferredWorkspaceKey: null, workspaces: [], initializing: false, busy: false, error: null, signIn: async () => {},
    selectWorkspace: async () => {}, chooseWorkspace: () => {}, signOut: async () => {}, clearError: () => {} }
}
async function render(current = session()) {
  Object.assign(globalThis, { IS_REACT_ACT_ENVIRONMENT: true })
  if (!host) { host = document.createElement('div'); document.body.append(host); root = createRoot(host) }
  await act(async () => root!.render(<ThemeProvider theme={createArtyTheme('light')}><CssBaseline /><ArtySessionContext.Provider value={current}><MemoryRouter>
    <ArtifactAutomationRunHistory artifactId={artifactId} /></MemoryRouter></ArtySessionContext.Provider></ThemeProvider>))
}
async function open() { await render(); await act(async () => userEvent.click(page.getByRole('button', { name: 'View execution execution-id' }))) }
beforeEach(() => {
  transport.get.mockImplementation(async (url: string) => ({ data: url.endsWith('/runtime') ? runtime : url.includes('/evidence/jobs/') ? evidence : job }))
})
afterEach(async () => {
  try { await assertArtimationAccessibility(document.body) }
  finally { await act(async () => root?.unmount()); host?.remove(); root = null; host = null; vi.resetAllMocks(); await page.viewport(1366, 900) }
})
it('opens contextual run and exact quarantined evidence-version results without leaving the Artifact', async () => {
  await open()
  await expect.element(page.getByRole('dialog', { name: 'Artifact collection run' })).toBeVisible()
  await expect.element(page.getByText('Evidence processing complete · 1 of 1 outputs completed')).toBeVisible()
  await expect.element(page.getByRole('link', { name: 'View evidence version version-id' })).toHaveAttribute('href', `/artifacts/${artifactId}?tab=versions&versionId=version-id`)
  await expect.element(page.getByRole('link', { name: 'Open originating Artifact Automation' })).toHaveAttribute('href', `/artifacts/${artifactId}?tab=automation`)
  expect(document.body.textContent).not.toContain('Evidence accepted')
  for (const width of [1366, 1920, 2560, 900, 390]) {
    await act(async () => { await page.viewport(width, 900); await new Promise<void>(resolve => requestAnimationFrame(() => requestAnimationFrame(() => resolve()))) })
    expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(width + 1)
  }
})
it('rejects a different immutable run origin before exposing contextual actions', async () => {
  transport.get.mockImplementation(async (url: string) => ({ data: url.endsWith('/runtime') ? runtime : { ...job, originArtifactId: 'foreign-artifact' } }))
  await open()
  await expect.element(page.getByText(/current workspace data could not be verified/)).toBeVisible()
  expect(document.body.textContent).not.toContain('Secure browser collection · Completed')
  expect(transport.get.mock.calls.some(([url]) => String(url).includes('/evidence/jobs/'))).toBe(false)
})
it('rejects same-Target evidence with a different originating Artifact', async () => {
  transport.get.mockImplementation(async (url: string) => ({ data: url.endsWith('/runtime') ? runtime : url.includes('/evidence/jobs/') ?
    { ...evidence, originArtifactId: 'foreign-artifact', outputs: [{ ...evidence.outputs[0], artifactId: 'foreign-artifact' }] } : job }))
  await open()
  await expect.element(page.getByText(/ARTY could not verify collected evidence/)).toBeVisible()
  expect(document.querySelector('a[aria-label="View evidence version version-id"]')).toBeNull()
})
it('keeps evidence hidden and performs no evidence read without its dedicated permission', async () => {
  await render(session([P.artimationRunsView, P.artifactView])); await act(async () => userEvent.click(page.getByRole('button', { name: 'View execution execution-id' })))
  await expect.element(page.getByRole('heading', { name: 'Secure browser collection · Completed' })).toBeVisible()
  await expect.element(page.getByRole('heading', { name: 'Evidence', exact: true })).not.toBeInTheDocument()
  expect(transport.get.mock.calls.some(([url]) => String(url).includes('/evidence/jobs/'))).toBe(false)
})
it('polls a verified no-materialization response until actual output conversion completes', async () => {
  let reads = 0
  transport.get.mockImplementation(async (url: string) => ({ data: url.endsWith('/runtime') ? runtime : url.includes('/evidence/jobs/') ? ++reads === 1 ? null : evidence : job }))
  await open()
  await expect.element(page.getByText(/No collected evidence is recorded/)).toBeVisible()
  expect(document.body.textContent).not.toContain('Evidence processing complete · 1 of 1')
  await act(async () => new Promise(done => setTimeout(done, 5300)))
  await expect.element(page.getByText('Evidence processing complete · 1 of 1 outputs completed')).toBeVisible()
  expect(reads).toBe(2)
}, 15000)
it('aborts and suppresses old-Target evidence after organization switch', async () => {
  let settle!: (value: unknown) => void; let signal: AbortSignal | undefined
  transport.get.mockImplementation(async (url: string, options: { signal: AbortSignal }) => {
    if (url.includes('/evidence/jobs/')) { signal = options.signal; return new Promise(done => { settle = done }) }
    return { data: url.endsWith('/runtime') ? runtime : job }
  })
  await open(); await expect.element(page.getByRole('heading', { name: 'Secure browser collection · Completed' })).toBeVisible()
  await render(session([], 'foreign-target')); expect(signal?.aborted).toBe(true)
  await act(async () => settle({ data: evidence }))
  expect(document.body.textContent).not.toContain('View Artifact version')
  expect(document.body.textContent).not.toContain('Quarantined · 1 of 1')
})
it('retains governed retry in the Artifact context using the exact server token', async () => {
  transport.get.mockImplementation(async (url: string) => ({ data: url.endsWith('/runtime') ? runtime : url.endsWith('/jobs/new-job') ? { ...job, id: 'new-job', executionId: 'new-execution', state: 'Queued', completedAtUtc: null } : { ...job, state: 'Failed' } }))
  transport.post.mockImplementation(async (_url: string, body: { idempotencyKey: string }) => ({ data: { admissionId: 'receipt', wasReplay: false,
    job: { ...job, id: 'new-job', executionId: 'new-execution', idempotencyKey: body.idempotencyKey, state: 'Queued' } } }))
  await open(); await act(async () => userEvent.click(page.getByRole('button', { name: 'Retry', exact: true }).first()))
  expect(transport.post).not.toHaveBeenCalled()
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Confirm', exact: true })))
  await expect.element(page.getByRole('heading', { name: 'Secure browser collection · Waiting to start' })).toBeVisible()
  expect(transport.post.mock.calls[0][1]).toEqual({ expectedConcurrencyToken: 'server-token', idempotencyKey: expect.any(String) })
})
const version = { versionId: 'version-id', artifactId, versionNumber: 2, lifecycleState: 'Draft', storageState: 'Quarantined', fileName: 'capture.png',
  fileSizeBytes: 100, sha256Hash: 'a'.repeat(64), createdAtUtc: job.completedAtUtc, finalizedAtUtc: null }
async function renderVersions(focus: string) {
  Object.assign(globalThis, { IS_REACT_ACT_ENVIRONMENT: true })
  host = document.createElement('div'); document.body.append(host); root = createRoot(host)
  await act(async () => root!.render(<ThemeProvider theme={createArtyTheme('light')}><CssBaseline /><MemoryRouter><ArtifactVersionHistoryWorkspace
    organizationId={target} artifact={{ artifactId, name: 'Evidence Artifact', currentVersionId: 'newer-version' } as OrganizationArtifactLibraryItem}
    publication={null} focusedEvidenceVersionId={focus} /></MemoryRouter></ThemeProvider>))
}
it('focuses the exact server-returned historical evidence version rather than the latest Artifact version', async () => {
  transport.get.mockImplementation(async (url: string) => ({ data: url.endsWith('/revisions') ? [] : [version] }))
  await renderVersions('version-id')
  await expect.element(page.getByText('Selected collection evidence: v2 · Quarantined')).toBeVisible()
  expect(document.getElementById('artifact-evidence-version-id')?.classList.contains('Mui-selected')).toBe(true)
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Show collection version' })))
})
it('reports an unavailable selected version without inventing a current version', async () => {
  transport.get.mockImplementation(async (url: string) => ({ data: url.endsWith('/revisions') ? [] : [version] }))
  await renderVersions('missing-version')
  await expect.element(page.getByText('The requested evidence version could not be verified for this Artifact.')).toBeVisible()
  expect(document.querySelector('.MuiTableRow-root.Mui-selected')).toBeNull()
})
it('does not expose a foreign Artifact evidence row returned to a scoped version read', async () => {
  transport.get.mockImplementation(async (url: string) => ({ data: url.endsWith('/revisions') ? [] : [{ ...version, artifactId: 'foreign' }] }))
  await renderVersions('version-id')
  await expect.element(page.getByText('Unexpected Artifact evidence version scope.')).toBeVisible()
  expect(document.getElementById('artifact-evidence-version-id')).toBeNull()
})
it('clears old-organization version state and suppresses its late response on a scope switch', async () => {
  let settle!: (value: unknown) => void; let signal: AbortSignal | undefined
  transport.get.mockImplementation(async (url: string, options: { signal: AbortSignal }) => {
    if (url.includes(target) && url.endsWith('/versions')) { signal = options.signal; return new Promise(done => { settle = done }) }
    return { data: [] }
  })
  await renderVersions('version-id'); await act(async () => new Promise(done => setTimeout(done, 200)))
  await act(async () => root!.render(<ThemeProvider theme={createArtyTheme('light')}><CssBaseline /><MemoryRouter><ArtifactVersionHistoryWorkspace
    organizationId="other-target" artifact={{ artifactId: 'other-artifact', name: 'Other Artifact' } as OrganizationArtifactLibraryItem}
    publication={null} focusedEvidenceVersionId="version-id" /></MemoryRouter></ThemeProvider>))
  expect(signal?.aborted).toBe(true)
  await act(async () => settle({ data: [{ ...version, fileName: 'old-target-private-capture.png' }] }))
  await expect.element(page.getByText('The requested evidence version could not be verified for this Artifact.')).toBeVisible()
  expect(document.body.textContent).not.toContain('old-target-private-capture.png')
})
