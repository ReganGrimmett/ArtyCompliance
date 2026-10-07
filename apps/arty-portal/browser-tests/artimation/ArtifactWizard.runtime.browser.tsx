import { act, useState } from 'react'
import { createRoot, type Root } from 'react-dom/client'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { page, userEvent } from 'vitest/browser'
import { CssBaseline, ThemeProvider } from '@mui/material'
import { MemoryRouter } from 'react-router-dom'
import { createArtyTheme } from '../../src/app/theme'
import { ArtySessionContext, type ArtySessionValue } from '../../src/auth/ArtySessionContext'
import { artyPermissions as P } from '../../src/auth/permissions'
import type { OrganizationArtifactDetail } from '../../src/services/api/organizationArtifacts'
import type { RecipeDetail, RecipeDraft } from '../../src/services/api/artimationAuthoring'
import ArtifactRecipeWizard from '../../src/features/artimation/ArtifactRecipeWizard'
import ArtifactRecipeReviewReceipts from '../../src/features/artimation/ArtifactRecipeReviewReceipts'
import { assertArtimationAccessibility } from './accessibility'
const transport = vi.hoisted(() => ({ get: vi.fn() }))
vi.mock('../../src/services/api/client', () => ({ apiClient: transport }))
const target = '10000000-0000-0000-0000-000000000001'
const artifactId = '20000000-0000-0000-0000-000000000001'
const recipeId = '30000000-0000-0000-0000-000000000001'
const session = { context: { organizationId: target, organizationName: 'Target', targetOrganizationId: target, targetOrganizationName: 'Target', actorOrganizationId: target, actorOrganizationName: 'Target', role: 'Owner', accessPath: 'DirectMember', accessGrantId: null, designation: null, token: 'test-only', permissions: Object.values(P) }, account: null, workspaces: [], workspaceSessionKey: 'wizard', preferredWorkspaceKey: null, initializing: false, busy: false, error: null, signIn: async () => {}, selectWorkspace: async () => {}, chooseWorkspace: () => {}, signOut: async () => {}, clearError: () => {} } as ArtySessionValue
const detail = { artifact: { artifactId, ownerOrganizationId: target, name: 'Existing Artifact', artifactType: 'Windows', collectionMethod: 'Automatic', isArchived: false, isDeleted: false, concurrencyToken: 'artifact-token', objectiveMappingCount: 2, assessmentUseCount: 1 }, configuration: { scheduleExpression: 'LEGACY TEXT MUST NOT BE SHOWN', expectedFileExtensions: [] }, applicability: [], objectiveMappings: [] } as unknown as OrganizationArtifactDetail
const draft: RecipeDraft = { name: 'Owned Recipe', description: 'Collection goal', runnerType: 'Web', serviceType: 'browser.test', schemaVersion: 2, recipeJson: JSON.stringify({ graphVersion: 2, entryNodeId: 'root', nodes: [{ id: 'root', type: 'sequence', children: ['wait'] }, { id: 'wait', type: 'action', actionType: 'browser.wait', actionVersion: 3, target: 'Require multifactor authentication', failureBehavior: 'Stop' }] }), supportedCloudEnvironments: ['Commercial'], destinationHosts: ['example.com'] }
const recipe = { recipe: { name: draft.name, state: { id: recipeId, key: 'owned', ownerOrganizationId: target, sourceType: 'Organization', status: 'Draft', concurrencyToken: 'recipe-token' } }, draft } as RecipeDetail
const capabilities = { schemaVersion: 2, maximumNodes: 10, failureBehaviors: ['Stop'], nodes: [{ type: 'sequence', ports: [{ name: 'children', kind: 'list' }] }, { type: 'action', ports: [] }], actions: [{ actionType: 'browser.wait', version: 3, label: 'Wait For', category: 'Browser', requiredPermission: null, supportedRunnerTypes: ['Web'], serviceTypePrefixes: ['browser.'], isAuthorable: true, isPrimaryAuthoring: true, enabledForPublication: true, inputs: [{ name: 'target', valueType: 'string', required: true, displayLabel: 'What should ARTY wait for?', helpText: 'Enter visible words or a control name.' }], outputs: [] }] }
const testRun = { id: 'test-one', recipeId, targetOrganizationId: target, snapshotId: 'snapshot-one', concurrencyToken: 'test-token', mode: 'Run', state: 'Running', createdAtUtc: '2026-10-05T12:00:00Z', completedAtUtc: null, failureCode: null, cancellationRequested: false }
const save = vi.fn<(value: RecipeDraft) => Promise<boolean>>().mockResolvedValue(true)
export function Wizard({ initialStep = 3, editable = true }: { initialStep?: number; editable?: boolean }) {
  const [value, setValue] = useState(draft); const [step, setStep] = useState(initialStep)
  return <ArtifactRecipeWizard context={{ detail, step, changeStep: setStep, exit: () => {} }} detail={recipe} draft={value} editable={editable} busy={false} change={(field, next) => setValue(previous => ({ ...previous, [field]: next }))} setGraphInputsValid={() => {}} token="recipe-token" saved saving={false} valid={false} graphValid error={null} notice={null} save={() => save(value)} validate={() => {}} publish={() => {}} reload={() => {}} />
}
let root: Root | null = null; let host: HTMLDivElement | null = null
function tree(current: ArtySessionValue, content: React.ReactNode) { return <ThemeProvider theme={createArtyTheme('light')}><CssBaseline /><ArtySessionContext.Provider value={current}><MemoryRouter>{content}</MemoryRouter></ArtySessionContext.Provider></ThemeProvider> }
async function render(content: React.ReactNode = <Wizard />, current = session) { Object.assign(globalThis, { IS_REACT_ACT_ENVIRONMENT: true }); host = document.createElement('div'); document.body.append(host); root = createRoot(host); await act(async () => root!.render(tree(current, content))) }
beforeEach(() => {
  save.mockClear(); save.mockResolvedValue(true)
  transport.get.mockImplementation(async (url: string) => {
    if (url.endsWith('/schedules')) return { data: { artifactId, items: [], totalCount: 0, skip: 0, take: 25 } }
    if (url.endsWith('/test-runs')) return { data: [] }
    if (url.endsWith('/capabilities')) return { data: capabilities }
    throw new Error(`Unexpected request: ${url}`)
  })
})
afterEach(async () => { try { await act(async () => new Promise<void>(resolve => window.setTimeout(resolve, 250))); if (host) await assertArtimationAccessibility(host) } finally { await act(async () => root?.unmount()); host?.remove(); host = null; root = null; vi.resetAllMocks(); await page.viewport(1440, 900) } })
it('review reads canonical Artifact Schedules and persisted test receipts instead of legacy configuration text', async () => {
  const previous = transport.get.getMockImplementation()!
  transport.get.mockImplementation(async (url: string, options: { params?: { artifactId?: string } }) => {
    if (url.endsWith('/schedules')) { expect(options.params?.artifactId).toBe(artifactId); return { data: { artifactId, totalCount: 1, skip: 0, take: 25, items: [{ id: 'schedule-one', targetOrganizationId: target, originArtifactId: artifactId, concurrencyToken: 'schedule-token', status: 'Paused', version: { scheduleId: 'schedule-one', name: 'Daily collection', recurrence: { recurrenceRule: 'FREQ=DAILY', timeZoneId: 'America/New_York' } } }] } } }
    if (url.endsWith('/test-runs')) return { data: [testRun, { ...testRun, id: 'older', createdAtUtc: '2026-10-04T12:00:00Z', state: 'Succeeded' }] }
    return previous(url, options)
  })
  await render(); await expect.element(page.getByText('Daily collection · Paused')).toBeVisible(); await expect.element(page.getByText('Test Run · Running')).toBeVisible(); await expect.element(page.getByText('Daily collection · America/New_York')).toBeVisible()
  expect(document.body.textContent).not.toContain('LEGACY TEXT'); expect(document.body.textContent).not.toContain('FREQ=DAILY'); expect(document.body.textContent).not.toContain('Succeeded'); expect(document.body.textContent).not.toContain('Automation Active')
  await expect.element(page.getByText('1. Wait For')).toBeVisible()
})
it('empty receipts remain explicit and do not claim successful execution or configured recurrence', async () => {
  await render(); await expect.element(page.getByText('Not scheduled (manual execution only)')).toBeVisible(); await expect.element(page.getByText('Not run yet', { exact: true })).toBeVisible(); expect(document.body.textContent).not.toContain('LEGACY TEXT')
})
it('denies unauthorized summary reads instead of querying protected endpoints', async () => {
  await render(<ArtifactRecipeReviewReceipts artifactId={artifactId} recipeId={recipeId} onEdit={() => {}} />, { ...session, context: { ...session.context!, permissions: [] } })
  await expect.element(page.getByText('Schedule viewing permission required')).toBeVisible(); expect(transport.get).not.toHaveBeenCalled()
})
it('rejects a Schedule from another Artifact and a test from another Target without showing foreign values', async () => {
  transport.get.mockImplementation(async (url: string) => url.endsWith('/schedules') ? { data: { artifactId: 'other-artifact', items: [], totalCount: 1 } } : { data: [{ ...testRun, targetOrganizationId: 'other-target', failureCode: 'FOREIGN SECRET' }] })
  await render(<ArtifactRecipeReviewReceipts artifactId={artifactId} recipeId={recipeId} onEdit={() => {}} />)
  await expect.element(page.getByText('Schedule status unavailable. Reload before relying on this summary.')).toBeVisible(); await expect.element(page.getByText('Test result unavailable. Reload before relying on this summary.')).toBeVisible(); expect(document.body.textContent).not.toContain('FOREIGN SECRET')
})
it('suppresses old Target receipts immediately when the active organization changes', async () => {
  const previous = transport.get.getMockImplementation()!
  transport.get.mockImplementation(async (url: string, options: unknown) => url.includes(`/organizations/${target}/`) && url.endsWith('/test-runs') ? { data: [testRun] } : previous(url, options))
  const content = <ArtifactRecipeReviewReceipts artifactId={artifactId} recipeId={recipeId} onEdit={() => {}} />
  await render(content); await expect.element(page.getByText('Test Run · Running')).toBeVisible()
  await act(async () => root!.render(tree({ ...session, workspaceSessionKey: 'other', context: { ...session.context!, targetOrganizationId: 'other-target' } }, content)))
  await expect.element(page.getByText('Test Run · Running')).not.toBeInTheDocument()
})
it('compact inspector exposes human-readable intent and Save Step checkpoints it without technical fields', async () => {
  await render(<Wizard initialStep={1} />); await expect.element(page.getByRole('region', { name: 'Workflow canvas' })).toBeVisible(); await act(async () => userEvent.click(page.getByRole('button', { name: 'Edit Wait For', exact: true })))
  await expect.element(page.getByRole('textbox', { name: 'Advanced step configuration' })).not.toBeInTheDocument()
  await expect.element(page.getByRole('button', { name: 'Test Step', exact: true })).toBeVisible()
  await act(async () => userEvent.fill(page.getByRole('textbox', { name: 'What should ARTY wait for? (required)' }), 'Grant controls'))
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Save Step', exact: true })))
  expect(save).toHaveBeenCalledTimes(1); expect(JSON.parse(save.mock.calls[0][0].recipeJson).nodes[1].target).toBe('Grant controls')
  expect(document.body.textContent).not.toContain('selector'); expect(document.body.textContent).not.toContain('node ID')
})
it('read-only inspector exposes inspection and test entry but prevents graph edits and checkpoint writes', async () => {
  await render(<Wizard initialStep={1} editable={false} />); await act(async () => userEvent.click(page.getByRole('button', { name: 'Edit Wait For', exact: true })))
  await expect.element(page.getByRole('textbox', { name: 'What should ARTY wait for? (required)' })).toBeDisabled(); await expect.element(page.getByRole('button', { name: 'Save Step', exact: true })).toBeDisabled(); expect(save).not.toHaveBeenCalled()
})
it('Details and Builder keep their panel hierarchy without overflow at all representative widths', async () => {
  await render(<Wizard initialStep={0} />); await assertArtimationAccessibility(host!)
  for (const width of [1366, 1920, 2560, 1024, 390]) { await act(async () => { await page.viewport(width, 941); await new Promise<void>(resolve => requestAnimationFrame(() => requestAnimationFrame(() => resolve()))) }); expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(width + 1) }
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Continue to Builder' }))); await expect.element(page.getByRole('heading', { name: 'Available Steps' })).toBeVisible()
  for (const width of [1366, 1920, 2560, 1024, 390]) { await act(async () => { await page.viewport(width, 941); await new Promise<void>(resolve => requestAnimationFrame(() => requestAnimationFrame(() => resolve()))) }); expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(width + 1) }
})
it('keeps technical execution settings server governed in the normal Artifact Details experience', async () => {
  await render(<Wizard initialStep={0} />)
  await expect.element(page.getByText('Web application', { exact: true })).toBeVisible()
  await expect.element(page.getByText('Microsoft commercial cloud', { exact: true })).toBeVisible()
  await expect.element(page.getByText('Managed by ARTY', { exact: true })).toBeVisible()
  await expect.element(page.getByText('Uses ARTY’s secure collection service', { exact: true })).toBeVisible()
  await expect.element(page.getByRole('textbox', { name: 'Source Platform' })).not.toBeInTheDocument()
  await expect.element(page.getByRole('textbox', { name: 'Supported cloud environments' })).not.toBeInTheDocument()
  await expect.element(page.getByRole('textbox', { name: 'Destination hosts' })).not.toBeInTheDocument()
  expect(document.body.textContent).not.toContain('browser.test')
  expect(document.body.textContent).not.toContain('example.com')
  expect(document.body.textContent).not.toContain('Playwright')
  expect(document.body.textContent).not.toContain('PowerShell')

  await act(async () => userEvent.fill(page.getByRole('textbox', { name: 'Automation Name' }), 'Updated automation'))
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Save Draft', exact: true })))
  expect(save.mock.lastCall![0]).toMatchObject({ name: 'Updated automation', serviceType: 'browser.test', supportedCloudEnvironments: ['Commercial'], destinationHosts: ['example.com'] })
})
it('blocks Save Step while the selected typed JSON input is incomplete', async () => {
  transport.get.mockImplementation(async () => ({ data: { ...capabilities, actions: [{ ...capabilities.actions[0], inputs: [{ name: 'payload', valueType: 'json', required: true }] }] } }))
  await render(<Wizard initialStep={1} />); await act(async () => userEvent.click(page.getByRole('button', { name: 'Edit Wait For', exact: true })))
  await act(async () => userEvent.fill(page.getByRole('textbox', { name: 'payload (required)' }), '{'))
  await expect.element(page.getByRole('button', { name: 'Save Step', exact: true })).toBeDisabled(); expect(save).not.toHaveBeenCalled()
  await act(async () => userEvent.fill(page.getByRole('textbox', { name: 'payload (required)' }), '{}'))
  await expect.element(page.getByRole('button', { name: 'Save Step', exact: true })).toBeEnabled()
})
it('compact validation keeps all scoped test modes and reveals governed test inputs without fabricating results', async () => {
  await render(<Wizard initialStep={2} />, { ...session, context: { ...session.context!, permissions: session.context!.permissions.filter(permission => permission !== P.artimationConnectionView) } })
  await expect.element(page.getByRole('heading', { name: 'Validation Settings', exact: true })).toBeVisible()
  await expect.element(page.getByRole('textbox', { name: 'Test variable values' })).not.toBeInTheDocument()
  await act(async () => userEvent.click(page.getByRole('combobox', { name: 'Test mode' })))
  for (const name of ['Test Step', 'Test Branch', 'Run From Here', 'Run Through Here', 'Test Run']) await expect.element(page.getByRole('option', { name, exact: true })).toBeVisible()

  await act(async () => userEvent.click(page.getByRole('option', { name: 'Test Step', exact: true })))
  await expect.poll(() => document.querySelector('.MuiPopover-root')).toBeNull()
  await act(async () => userEvent.click(page.getByRole('combobox', { name: 'Test starting or ending step', exact: true })))
  await expect.element(page.getByRole('option', { name: '1. Wait For: Require multifactor authentication', exact: true })).toBeVisible()
  expect(document.body.textContent).not.toContain('wait · action')
  await act(async () => userEvent.click(page.getByRole('option', { name: '1. Wait For: Require multifactor authentication', exact: true })))
  await expect.poll(() => document.querySelector('.MuiPopover-root')).toBeNull()
  await act(async () => userEvent.click(page.getByRole('combobox', { name: 'Test mode' })))
  await act(async () => userEvent.click(page.getByRole('option', { name: 'Test Run', exact: true })))
  await act(async () => new Promise<void>(resolve => window.setTimeout(resolve, 300)))
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Advanced test inputs', exact: true })))
  await expect.element(page.getByRole('textbox', { name: 'Test variable values' })).toHaveValue('{}')
  await expect.element(page.getByRole('button', { name: 'Test Run', exact: true })).toBeEnabled()
  await expect.element(page.getByText('No workflow tests have been requested.')).toBeVisible()
})
it('closes the contextual selected-step test dialog and returns to its saved inspector', async () => {
  await render(<Wizard initialStep={1} />, { ...session, context: { ...session.context!, permissions: session.context!.permissions.filter(permission => permission !== P.artimationConnectionView) } })
  await expect.element(page.getByRole('region', { name: 'Workflow canvas' })).toBeVisible()
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Edit Wait For', exact: true })))
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Test Step', exact: true })))
  await expect.element(page.getByRole('dialog', { name: 'Test selected Artifact workflow step' })).toBeVisible()
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Close step test', exact: true })))
  await expect.element(page.getByRole('dialog')).not.toBeInTheDocument()
  await expect.element(page.getByRole('button', { name: 'Save Step', exact: true })).toBeVisible()
})
