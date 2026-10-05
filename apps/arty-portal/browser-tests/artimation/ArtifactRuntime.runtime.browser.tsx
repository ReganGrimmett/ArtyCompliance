import { act } from 'react'
import { createRoot, type Root } from 'react-dom/client'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { page } from 'vitest/browser'
import { CssBaseline, ThemeProvider } from '@mui/material'
import { MemoryRouter } from 'react-router-dom'
import { createArtyTheme } from '../../src/app/theme'
import { ArtySessionContext, type ArtySessionValue } from '../../src/auth/ArtySessionContext'
import { artyPermissions as P } from '../../src/auth/permissions'
import ArtifactAutomationRunHistory from '../../src/features/artimation/ArtifactAutomationRunHistory'
import type { ArtifactAutomationRuntime } from '../../src/services/api/artifactAutomationExperience'
import axe from 'axe-core'
const transport = vi.hoisted(() => ({ get: vi.fn() }))
vi.mock('../../src/services/api/client', () => ({ apiClient: transport }))
const target = '10000000-0000-0000-0000-000000000001'; const artifactId = '20000000-0000-0000-0000-000000000001'
const session: ArtySessionValue = { context: { organizationId: target, organizationName: 'Target', targetOrganizationId: target, targetOrganizationName: 'Target', actorOrganizationId: target, actorOrganizationName: 'Target', role: 'Owner', accessPath: 'DirectMember', accessGrantId: null, designation: null, token: 'test-only', permissions: [P.artimationRunsView, P.artimationEvidenceView] }, account: null, workspaces: [], workspaceSessionKey: 'artifact-runtime', preferredWorkspaceKey: null, initializing: false, busy: false, error: null, signIn: async () => {}, selectWorkspace: async () => {}, chooseWorkspace: () => {}, signOut: async () => {}, clearError: () => {} }
const empty: ArtifactAutomationRuntime = { targetOrganizationId: target, artifactId, activeRunCount: 0, runs: { skip: 0, take: 25, totalCount: 0, items: [] } }
const run = { id: 'run-one', executionId: 'execution-one', state: 'Succeeded', runnerType: 'Web', attemptCount: 1, queuedAtUtc: '2026-10-05T10:00:00Z', startedAtUtc: '2026-10-05T10:00:01Z', completedAtUtc: '2026-10-05T10:00:07Z', cancellationRequested: false, artifactDefinitionVersionId: 'definition-version', recipeVersionId: 'recipe-version', connectionId: 'connection', connectionVersionId: 'connection-version', evidenceState: null, outputCount: 0, completedOutputCount: 0 }
let root: Root | null = null; let host: HTMLDivElement | null = null
function tree(current = session) { return <ThemeProvider theme={createArtyTheme('light')}><CssBaseline /><ArtySessionContext.Provider value={current}><MemoryRouter><ArtifactAutomationRunHistory artifactId={artifactId} /></MemoryRouter></ArtySessionContext.Provider></ThemeProvider> }
async function render(current = session) { Object.assign(globalThis, { IS_REACT_ACT_ENVIRONMENT: true }); host = document.createElement('div'); document.body.append(host); root = createRoot(host); await act(async () => root!.render(tree(current))) }
beforeEach(() => { vi.clearAllMocks(); transport.get.mockResolvedValue({ data: empty }) })
afterEach(async () => { if (host) { const report = await axe.run(host); expect(report.violations).toEqual([]) } await act(async () => root?.unmount()); host?.remove(); host = null; root = null; vi.resetAllMocks(); await page.viewport(1440, 900) })
it('reads only the scoped Artifact runtime endpoint and shows honest no-execution state', async () => {
  await render(); await expect.element(page.getByText('No executions have been recorded for this Artifact. Publishing a binding does not start collection.')).toBeVisible()
  expect(transport.get.mock.calls[0][0]).toBe(`/api/organizations/${target}/artifacts/library/${artifactId}/automation-ui/runtime`)
  expect(transport.get.mock.calls[0][1].params).toEqual({ skip: 0, take: 25 }); expect(document.body.textContent).not.toContain('Automation Active')
})
it('shows actual technical success separately from absent evidence and fits narrow layouts', async () => {
  transport.get.mockResolvedValue({ data: { ...empty, runs: { ...empty.runs, totalCount: 1, items: [run] } } }); await render()
  await expect.element(page.getByRole('table', { name: 'Artifact automation recent runs' })).toBeVisible()
  await expect.element(page.getByText('No materialization recorded')).toBeVisible(); await expect.element(page.getByText('6s', { exact: true })).toBeVisible()
  await expect.element(page.getByRole('button', { name: 'View execution execution-one' })).toBeVisible()
  for (const width of [1366, 1920, 2560, 900, 390]) { await act(async () => { await page.viewport(width, 900); await new Promise<void>(resolve => requestAnimationFrame(() => requestAnimationFrame(() => resolve()))) }); expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(width + 1) }
})
it('performs no history request without Run viewing permission', async () => {
  await render({ ...session, context: { ...session.context!, permissions: [] } }); await expect.element(page.getByText('Run viewing permission is required to inspect this Artifact’s execution history.')).toBeVisible(); expect(transport.get).not.toHaveBeenCalled()
})
it('rejects foreign Artifact receipts without leaking their execution data', async () => {
  transport.get.mockResolvedValue({ data: { ...empty, artifactId: 'foreign', runs: { ...empty.runs, totalCount: 1, items: [run] } } }); await render()
  await expect.element(page.getByRole('button', { name: 'Retry' })).toBeVisible(); expect(document.body.textContent).not.toContain('execution-one')
})
it('suppresses late old-Target receipts immediately on organization switch', async () => {
  let settle: (value: unknown) => void = () => {}; transport.get.mockImplementationOnce(() => new Promise(resolve => { settle = resolve })); await render()
  const next = { ...session, workspaceSessionKey: 'next-target', context: { ...session.context!, targetOrganizationId: 'another-target' } }
  await act(async () => root!.render(tree(next)))
  await act(async () => settle({ data: { ...empty, runs: { ...empty.runs, totalCount: 1, items: [run] } } }))
  expect(transport.get.mock.calls[0][1].signal.aborted).toBe(true); expect(document.body.textContent).not.toContain('execution-one')
})
it('does not claim missing evidence when the dedicated evidence permission is unavailable', async () => {
  transport.get.mockResolvedValue({ data: { ...empty, runs: { ...empty.runs, totalCount: 1, items: [run] } } })
  await render({ ...session, context: { ...session.context!, permissions: [P.artimationRunsView] } })
  await expect.element(page.getByText('Evidence viewing permission required')).toBeVisible(); expect(document.body.textContent).not.toContain('No materialization recorded')
})