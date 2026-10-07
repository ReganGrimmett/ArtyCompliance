import { assertArtimationAccessibility } from './accessibility'
import { act } from 'react'
import { createRoot, type Root } from 'react-dom/client'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { page, userEvent } from 'vitest/browser'
import { CssBaseline, ThemeProvider } from '@mui/material'
import { MemoryRouter } from 'react-router-dom'
import { createArtyTheme } from '../../src/app/theme'
import { ArtySessionContext, type ArtySessionValue } from '../../src/auth/ArtySessionContext'
import { artyPermissions as P } from '../../src/auth/permissions'
import ArtimationRunnersPage, { ArtimationSettingsPage } from '../../src/features/artimation/ArtimationOperationsPage'
const transport = vi.hoisted(() => ({ get: vi.fn() }))
vi.mock('../../src/services/api/client', () => ({ apiClient: transport }))
const operationalPermissions = Object.values(P).filter(permission => ![P.deploymentView, P.deploymentManage, P.storageManage].includes(permission as typeof P.deploymentView))
const target = '10000000-0000-0000-0000-000000000001'
const settings = { targetOrganizationId: target, protocolVersion: 7, scheduleSweepIntervalSeconds: 37, scheduleCandidateTimeoutSeconds: 19, hasConfiguredApplicabilityPolicy: false, requireTechnologyAssociations: null, requireServiceAgreementAssociations: null, applicabilityConcurrencyToken: null, actions: [{ actionType: 'Web.Test', version: 1, label: 'Approved action', category: 'Browser', riskClassification: 'ReadOnly', supportedRunnerTypes: ['Web'], enabledForPublication: false, availabilityReason: 'Server policy', requiredPermission: P.artimationAutomationEdit }] }
const runner = { runnerInstanceId: 'registered-runner', runnerType: 'Web', scopeType: 'Organization', isEnabled: true, workloadEnrolled: false, applicationVersion: '1.2.3', protocolVersion: 7, maxConcurrentJobs: 3, lastHeartbeatAtUtc: '2026-10-05T01:00:00Z', concurrencyToken: 'nonce' }
const governance = { requireArtifactQaApproval: false, holdArtimationEvidenceForSecurityClearance: false, defaultRetentionDays: 365, isPersisted: true, concurrencyToken: 'governance-token', updatedAtUtc: '2026-10-05T01:00:00Z' }
let host: HTMLDivElement | null = null; let root: Root | null = null
function session(permissions = operationalPermissions, owner = target, delegated = false): ArtySessionValue {
  return { account: null, context: { organizationId: owner, organizationName: 'Target', targetOrganizationId: owner, targetOrganizationName: 'Target', actorOrganizationId: delegated ? 'provider' : owner, actorOrganizationName: 'Actor', role: 'Member', accessPath: delegated ? 'ProviderDelegated' : 'DirectMember', accessGrantId: delegated ? 'grant' : null, designation: null, token: 'test-only', permissions }, workspaceSessionKey: `session-${owner}`, preferredWorkspaceKey: null, workspaces: [], initializing: false, busy: false, error: null, signIn: async () => {}, selectWorkspace: async () => {}, chooseWorkspace: () => {}, signOut: async () => {}, clearError: () => {} }
}
async function render(kind: 'runners' | 'settings', value = session()) {
  Object.assign(globalThis, { IS_REACT_ACT_ENVIRONMENT: true })
  if (!host) { host = document.createElement('div'); document.body.append(host); root = createRoot(host) }
  await act(async () => root!.render(<ThemeProvider theme={createArtyTheme('light')}><CssBaseline /><ArtySessionContext.Provider value={value}><MemoryRouter>{kind === 'runners' ? <ArtimationRunnersPage /> : <ArtimationSettingsPage />}</MemoryRouter></ArtySessionContext.Provider></ThemeProvider>))
}
beforeEach(() => { transport.get.mockClear(); transport.get.mockImplementation(async (url: string) => ({ data: url.includes('/evidence-governance/') ? governance : url.endsWith('/settings') ? settings : { skip: 0, take: 25, totalCount: 26, items: [runner] } })); })
afterEach(async () => { try { if (host) await assertArtimationAccessibility(host) } finally { await act(async () => root?.unmount()); host?.remove(); root = null; host = null; vi.resetAllMocks() } })
it('shows persisted Runner metadata, applies filters and pages without invented online state', async () => {
  await render('runners')
  await expect.element(page.getByRole('heading', { name: 'Secure browser' })).toBeVisible()
  await expect.element(page.getByText('Workload sign-in: Setup required')).toBeVisible()
  await expect.element(page.getByText('Concurrent collection limit: 3')).toBeVisible()
  expect(document.body.textContent).not.toContain('Online')
  const technical = page.getByRole('button', { name: 'Technical runner details' })
  await expect.element(technical).toBeVisible()
  await expect.element(page.getByText('Runner identifier: registered-runner')).not.toBeVisible()
  await act(async () => userEvent.click(technical))
  await expect.element(page.getByText('Runner identifier: registered-runner')).toBeVisible()
  await act(async () => userEvent.click(page.getByRole('combobox', { name: 'Collection method' })))
  await act(async () => userEvent.click(page.getByRole('option', { name: 'Secure browser' })))
  await expect.poll(() => transport.get.mock.calls.at(-1)?.[1].params.runnerType).toBe('Web')
  await act(async () => new Promise(done => setTimeout(done, 400)))
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Next Runners' })))
  await expect.poll(() => transport.get.mock.calls.at(-1)?.[1].params.skip).toBe(25)
})
it('blocks delegated and missing-permission Runner reads', async () => {
  await render('runners', session(operationalPermissions, target, true))
  expect(transport.get).not.toHaveBeenCalled()
  await render('runners', session([P.artimationAutomationView]))
  expect(transport.get).not.toHaveBeenCalled()
})
it('shows human-readable effective Settings with audit-only technical details', async () => {
  await render('settings')
  await expect.element(page.getByText('Scope policy: Uses standard Artifact applicability')).toBeVisible()
  await expect.element(page.getByText('Technology match: Not configured')).toBeVisible()
  await expect.element(page.getByText('Collection method: Secure browser')).toBeVisible()
  await expect.element(page.getByText('Workflow publishing: Unavailable · Server policy')).toBeVisible()
  const runtime = page.getByRole('button', { name: 'Technical runtime details' })
  await expect.element(page.getByText('Schedule check interval: 37 seconds')).not.toBeVisible()
  await act(async () => userEvent.click(runtime))
  await expect.element(page.getByText('Schedule check interval: 37 seconds')).toBeVisible()
  const action = page.getByRole('button', { name: 'Technical action details' })
  await act(async () => userEvent.click(action))
  await expect.element(page.getByText('Required permission: ' + P.artimationAutomationEdit)).toBeVisible()
})
it('withholds Runner and Settings identifiers from non-audit administrators', async () => {
  const withoutAudit = operationalPermissions.filter(permission => permission !== P.artimationAuditView)
  await render('runners', session(withoutAudit))
  await expect.element(page.getByRole('heading', { name: 'Secure browser' })).toBeVisible()
  expect(document.body.textContent).not.toContain('Technical runner details')
  expect(document.body.textContent).not.toContain('registered-runner')
  await render('settings', session(withoutAudit))
  await expect.element(page.getByText('Collection method: Secure browser')).toBeVisible()
  expect(document.body.textContent).not.toContain('Technical runtime details')
  expect(document.body.textContent).not.toContain('Technical action details')
  expect(document.body.textContent).not.toContain(P.artimationAutomationEdit)
})
it('requires both Settings permissions and hides a foreign Target response', async () => {
  await render('settings', session([P.artimationAutomationEdit]))
  expect(transport.get).not.toHaveBeenCalled()
  transport.get.mockImplementation(async (url: string) => ({ data: url.includes('/evidence-governance/') ? governance : { ...settings, targetOrganizationId: 'foreign' } }))
  await render('settings')
  await expect.element(page.getByText('The current workspace data could not be verified.')).toBeVisible()
  expect(document.body.textContent).not.toContain('37 seconds')
})
it('aborts Settings on permission loss and suppresses late success', async () => {
  let release!: (data: unknown) => void
  transport.get.mockImplementation((url: string) => url.includes('/evidence-governance/')
    ? Promise.resolve({ data: governance })
    : new Promise(resolve => { release = resolve }))
  await render('settings')
  await expect.poll(() => transport.get.mock.calls.filter(([url]) => url.endsWith('/artimation/settings')).length).toBe(1)
  const call = transport.get.mock.calls.find(([url]) => url.endsWith('/artimation/settings'))
  const signal = call?.[1].signal as AbortSignal
  await render('settings', session([P.artimationAutomationView]))
  expect(signal.aborted).toBe(true)
  await act(async () => release({ data: settings }))
  expect(document.body.textContent).not.toContain('37 seconds')
})
it('aborts Runner reads on Target switch and never renders abandoned metadata', async () => {
  let release!: (data: unknown) => void
  transport.get.mockImplementationOnce(() => new Promise(resolve => { release = resolve }))
  await render('runners')
  await expect.poll(() => transport.get.mock.calls.length).toBe(1)
  const signal = transport.get.mock.calls[0][1].signal as AbortSignal
  transport.get.mockResolvedValue({ data: { skip: 0, take: 25, totalCount: 0, items: [] } })
  await render('runners', session(operationalPermissions, 'other-target'))
  expect(signal.aborted).toBe(true)
  await act(async () => release({ data: { totalCount: 1, items: [runner] } }))
  await expect.element(page.getByText('No Runners match the current organization and filters.')).toBeVisible()
  expect(document.body.textContent).not.toContain('registered-runner')
})