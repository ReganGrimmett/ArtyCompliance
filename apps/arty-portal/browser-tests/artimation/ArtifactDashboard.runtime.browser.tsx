import { act } from 'react'
import { createRoot, type Root } from 'react-dom/client'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { page, userEvent } from 'vitest/browser'
import { CssBaseline, ThemeProvider } from '@mui/material'
import { MemoryRouter } from 'react-router-dom'
import { createArtyTheme } from '../../src/app/theme'
import { ArtySessionContext, type ArtySessionValue } from '../../src/auth/ArtySessionContext'
import { artyPermissions as P } from '../../src/auth/permissions'
import type { OrganizationArtifactDetail } from '../../src/services/api/organizationArtifacts'
import type { ArtifactAutomationRuntime } from '../../src/services/api/artifactAutomationExperience'
import ArtifactAutomationRunHistory from '../../src/features/artimation/ArtifactAutomationRunHistory'
import ArtifactAutomationDashboard from '../../src/features/artimation/ArtifactAutomationDashboard'
import { assertArtimationAccessibility } from './accessibility'
const transport = vi.hoisted(() => ({ get: vi.fn(), post: vi.fn() }))
vi.mock('../../src/services/api/client', () => ({ apiClient: transport }))
const target = '10000000-0000-0000-0000-000000000001'; const artifactId = '20000000-0000-0000-0000-000000000001'
const permissions = [P.artifactView, P.artimationAutomationView, P.artimationRunsView, P.artimationEvidenceView, P.artimationValidationTest]
const session: ArtySessionValue = { context: { organizationId: target, organizationName: 'Target', targetOrganizationId: target, targetOrganizationName: 'Target', actorOrganizationId: target, actorOrganizationName: 'Target', role: 'Owner', accessPath: 'DirectMember', accessGrantId: null, designation: null, token: 'test-only', permissions }, account: null, workspaces: [], workspaceSessionKey: 'artifact-dashboard', preferredWorkspaceKey: null, initializing: false, busy: false, error: null, signIn: async () => {}, selectWorkspace: async () => {}, chooseWorkspace: () => {}, signOut: async () => {}, clearError: () => {} }
const detail = { artifact: { artifactId, ownerOrganizationId: target, artifactDefinitionId: 'definition', artifactDefinitionVersionId: 'definition-version', isArchived: false }, configuration: { artimationVersionId: 'published-version' } } as unknown as OrganizationArtifactDetail
const empty: ArtifactAutomationRuntime = { targetOrganizationId: target, artifactId, activeRunCount: 0, activeScheduleCount: 0, nextSchedule: null, lastSuccessfulRun: null, latestEvidence: null, runs: { skip: 0, take: 25, totalCount: 0, items: [] } }
const successful = { id: 'successful-job', executionId: 'server-success-execution', state: 'Succeeded', runnerType: 'Web', attemptCount: 1, queuedAtUtc: '2026-10-05T10:00:00Z', startedAtUtc: '2026-10-05T10:00:01Z', completedAtUtc: '2026-10-05T10:00:07Z', cancellationRequested: false, artifactDefinitionVersionId: 'definition-version', recipeVersionId: 'recipe-version', connectionId: 'connection', connectionVersionId: 'connection-version', evidenceState: 'Quarantined', outputCount: 1, completedOutputCount: 1 }
const collected = { artifactId, jobId: 'successful-job', artifactVersionId: 'exact-evidence-version', versionNumber: 3, storageState: 'Quarantined', lifecycleState: 'Draft', collectedAtUtc: '2026-10-05T10:00:08Z', observedAtUtc: '2026-10-05T10:00:05Z', freshUntilUtc: null, expiresAtUtc: null }
let root: Root | null = null; let host: HTMLDivElement | null = null; const configure = vi.fn(); const scheduleSettings = vi.fn()
function tree(current = session) { return <ThemeProvider theme={createArtyTheme('light')}><CssBaseline /><ArtySessionContext.Provider value={current}><MemoryRouter><ArtifactAutomationRunHistory artifactId={artifactId} dashboard={runtime => <ArtifactAutomationDashboard detail={detail} runtime={runtime} schedules={{ data: { totalCount: 0, items: [] }, error: false, loading: false }} editable={false} configure={configure} connections={() => {}} scheduleSettings={scheduleSettings} />} /></MemoryRouter></ArtySessionContext.Provider></ThemeProvider> }
async function render(current = session) { Object.assign(globalThis, { IS_REACT_ACT_ENVIRONMENT: true }); host = document.createElement('div'); document.body.append(host); root = createRoot(host); await act(async () => root!.render(tree(current))) }
beforeEach(() => { vi.clearAllMocks(); transport.get.mockResolvedValue({ data: empty }); transport.post.mockResolvedValue({ data: { id: 'test-run', targetOrganizationId: target, recipeId: 'recipe', snapshotId: 'snapshot', concurrencyToken: 'token', mode: 'Run', nodeId: null } }) })
afterEach(async () => { try { await assertArtimationAccessibility(document.body) } finally { await act(async () => root?.unmount()); host?.remove(); host = null; root = null; vi.resetAllMocks(); await page.viewport(1440, 900) } })
it('shows the published status-card hierarchy without fabricating active runs, connection health or evidence freshness', async () => {
  await render(); await expect.element(page.getByRole('heading', { name: 'Automation Active' })).toBeVisible()
  await expect.element(page.getByText('No pending dispatch occurrence')).toBeVisible()
  await expect.element(page.getByText('No collection version yet')).toBeVisible()
  expect(document.body.textContent).toContain('no collection is currently running'); expect(document.body.textContent).not.toContain('Up to date')
  expect(document.body.textContent).not.toContain('Connected'); expect(transport.get).toHaveBeenCalledTimes(1)
  expect(document.body.textContent).toContain('Last Successful Run'); expect(document.body.textContent).toContain('Recipe Binding')
})
it('renders server aggregate success and next dispatch independently of the history page and links quarantined output to its exact Artifact version', async () => {
  transport.get.mockResolvedValue({ data: { ...empty, activeRunCount: 2, activeScheduleCount: 1, lastSuccessfulRun: successful, latestEvidence: collected, nextSchedule: { scheduleId: 'daily', name: 'Canonical daily Schedule', scheduledForUtc: '2026-10-06T00:00:00Z', timeZoneId: 'UTC' } } })
  await render(); await expect.element(page.getByRole('heading', { name: 'Automation Active' })).toBeVisible()
  await expect.element(page.getByText('Technical success', { exact: true })).toBeVisible(); await expect.element(page.getByText('Quarantined · Draft')).toBeVisible()
  await expect.element(page.getByText('Canonical daily Schedule · UTC')).toBeVisible()
  expect(document.querySelector('a[href="/artifacts/' + artifactId + '?tab=versions&versionId=exact-evidence-version"]')).not.toBeNull()
  expect(document.body.textContent).toContain('server-success-execution'); expect(document.body.textContent).not.toContain('Up to date')
})
it('fits all five responsive widths while preserving the published dashboard actions', async () => {
  transport.get.mockResolvedValue({ data: { ...empty, latestEvidence: collected } }); await render()
  await expect.element(page.getByRole('heading', { name: 'Automation Active' })).toBeVisible()
  for (const width of [1366, 1920, 2560, 1024, 390]) { await act(async () => { await page.viewport(width, 900); await new Promise<void>(resolve => requestAnimationFrame(() => requestAnimationFrame(() => resolve()))) }); expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(width + 1) }
})
it('does not reveal evidence summary when the dedicated viewing permission is absent', async () => {
  transport.get.mockResolvedValue({ data: { ...empty, latestEvidence: collected } }); await render({ ...session, context: { ...session.context!, permissions: permissions.filter(x => x !== P.artimationEvidenceView) } })
  await expect.element(page.getByText('Evidence permission required')).toBeVisible(); expect(document.body.textContent).not.toContain('Quarantined · Draft')
  expect(document.body.textContent).not.toContain('View evidence version')
})
it('starts an authorized test directly, keeps configuration contextual and hides unauthorized collection', async () => {
  await render(); await act(async () => userEvent.click(page.getByRole('button', { name: 'Test Run', exact: true })))
  expect(configure).toHaveBeenLastCalledWith(2)
  expect(transport.post.mock.calls[0][0]).toBe('/api/organizations/' + target + '/artifacts/library/' + artifactId + '/automation-ui/test-runs')
  expect(transport.post.mock.calls[0][1]).not.toHaveProperty('connectionId')
  await act(async () => userEvent.click(page.getByRole('button', { name: 'View Configuration', exact: true }))); expect(configure).toHaveBeenLastCalledWith(0)
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Manage Schedule', exact: true }))); expect(scheduleSettings).toHaveBeenCalledOnce()
  await expect.element(page.getByRole('button', { name: 'Run Now', exact: true })).not.toBeInTheDocument()
})
it('rejects a same-Target foreign evidence summary without exposing its version or an active banner', async () => {
  transport.get.mockResolvedValue({ data: { ...empty, activeRunCount: 1, latestEvidence: { ...collected, artifactId: 'foreign-artifact' } } }); await render()
  await expect.element(page.getByRole('heading', { name: 'Automation state unavailable' })).toBeVisible()
  expect(document.body.textContent).not.toContain('Automation Active'); expect(document.body.textContent).not.toContain('Quarantined · Draft')
})
it('performs no runtime request without run-viewing permission and suppresses late old-Target summaries', async () => {
  await render({ ...session, context: { ...session.context!, permissions: [] } }); expect(transport.get).not.toHaveBeenCalled()
  let settle!: (value: unknown) => void; transport.get.mockImplementation(() => new Promise(done => { settle = done }))
  await act(async () => root!.render(tree())); const signal = transport.get.mock.calls[0][1].signal
  await act(async () => root!.render(tree({ ...session, workspaceSessionKey: 'foreign-target', context: { ...session.context!, targetOrganizationId: 'foreign-target' } })))
  await act(async () => settle({ data: { ...empty, activeRunCount: 1, latestEvidence: collected } }))
  expect(signal.aborted).toBe(true); expect(document.body.textContent).not.toContain('Quarantined · Draft'); expect(document.body.textContent).not.toContain('Automation Active')
})
it('does not claim active automation or admit a new collection for an archived Artifact', async () => {
  detail.artifact.isArchived = true
  try {
    transport.get.mockResolvedValue({ data: { ...empty, activeScheduleCount: 1 } })
    await render({ ...session, context: { ...session.context!, permissions: Object.values(P) } })
    await expect.element(page.getByRole('heading', { name: 'Archived Automation' })).toBeVisible()
    await expect.element(page.getByRole('button', { name: 'Run Now', exact: true })).toBeDisabled()
    expect(document.body.textContent).not.toContain('Automation Active')
  } finally { detail.artifact.isArchived = false }
})
it('allows authorized Run Now without Run History permission and still verifies collection on click', async () => {
  const current = { ...session, context: { ...session.context!, permissions: [P.artifactView, P.artimationAutomationView, P.artimationCollect, P.artimationConnectionView] } }
  transport.get.mockResolvedValue({ data: { targetOrganizationId: target, item: { artifactId, name: 'Configured Artifact', collectionMethod: 'Automatic', available: true, unavailableReason: null, latestEvidence: null }, assessments: [] } })
  await render(current); expect(transport.get).not.toHaveBeenCalled()
  await expect.element(page.getByRole('button', { name: 'Run Now', exact: true })).toBeEnabled()
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Run Now', exact: true })))
  await expect.element(page.getByRole('button', { name: 'Confirm collection', exact: true })).toBeEnabled()
  expect(transport.get.mock.calls[0][0]).toContain('/automation-ui/collect')
  expect(document.body.textContent).not.toContain('Test Connection')
})