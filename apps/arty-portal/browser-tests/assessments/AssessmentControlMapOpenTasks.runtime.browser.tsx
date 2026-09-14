import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { page, userEvent } from 'vitest/browser'
import { useLayoutEffect } from 'react'
import { flushSync } from 'react-dom'
import { createRoot, type Root } from 'react-dom/client'
import { createTheme, ThemeProvider } from '@mui/material'
import { artyPermissions } from '../../src/auth/permissions'
import type { AssessmentExecutionWorkspace } from '../../src/services/api/assessmentExecution'
import AssessmentControlMapWorkspaceBoundary from '../../src/features/assessments/controlMap/AssessmentControlMapWorkspaceBoundary'
import { useAssessmentControlMapBridge } from '../../src/features/assessments/controlMap/AssessmentControlMapBridgeContext'
import { assessmentControlMapSelection } from '../../src/features/assessments/controlMap/assessmentControlMapNavigation'
import { testExecution, testProjection } from '../../src/features/assessments/controlMap/assessmentControlMapTestFixtures'
import type { AssessmentRequirementSelection } from '../../src/features/assessments/requirements/models/assessmentRequirementsExperienceModel'

const services = vi.hoisted(() => ({
  session: vi.fn(), workspace: vi.fn(), requests: vi.fn(), configuration: vi.fn(), statements: vi.fn(),
}))
vi.mock('../../src/auth/ArtySessionContext', () => ({ useArtySession: services.session }))
vi.mock('../../src/features/assessments/components/workspace/useAssessmentWorkspace', () => ({
  useAssessmentWorkspace: services.workspace,
}))
vi.mock('../../src/services/api/artifactEvidenceRequests', () => ({ listArtifactEvidenceRequests: services.requests }))
vi.mock('../../src/services/api/assessmentConfiguration', () => ({ getAssessmentConfiguration: services.configuration }))
vi.mock('../../src/services/api/assessmentObjective', () => ({ getAssessmentObjectiveOperationalWorkspace: services.statements }))

const theme = createTheme()
// Synthetic advertised permission: the production DTO obtains its key from ArtyPermissions.Work.View.
const taskPermission = 'fixture.canonical.task.read'
const selected = vi.fn<(value: AssessmentRequirementSelection) => void>()
const guard = vi.fn<() => Promise<boolean>>()
let root: Root | null = null
let host: HTMLDivElement | null = null
let execution: AssessmentExecutionWorkspace
let selection: AssessmentRequirementSelection
let session: { targetOrganizationId: string; actorOrganizationId: string; permissions: string[] }
let savedUrl = ''
let savedHistory: unknown
let bodyOverflow = ''
let bodyPadding = ''

function required<T extends Element>(selector: string): T {
  const value = document.querySelector<T>(selector)
  if (!value) throw new Error(`Expected live element: ${selector}`)
  return value
}
const button = (name: string | RegExp) => page.getByRole('button', { name, exact: typeof name === 'string' })
const dialog = () => page.getByRole('dialog', { name: 'Control Map', exact: true })
const node = (id: string, view = 'swimlane') =>
  required<HTMLElement | SVGGElement>(`[data-testid="assessment-control-map-${view}-canvas"] [data-node-id="${id}"]`)

function knownExecution(): AssessmentExecutionWorkspace {
  const value = testExecution()
  return { ...value, canViewOpenWorkItems: true, openWorkItemViewPermission: taskPermission,
    nodes: value.nodes.map(item => ({ ...item,
      openWorkItemCount: item.assessmentFrameworkNodeId === 'objective-c' ? 1 : 0 })) }
}
function setCounts(counts: Record<string, number | null | undefined>) {
  execution = { ...execution, nodes: execution.nodes.map(item =>
    Object.hasOwn(counts, item.assessmentFrameworkNodeId)
      ? { ...item, openWorkItemCount: counts[item.assessmentFrameworkNodeId] }
      : item) }
}
function statement(id: string) {
  const objective = execution.nodes.find(item => item.assessmentFrameworkNodeId === id)
  const control = execution.nodes.find(item => item.assessmentFrameworkNodeId === objective?.parentAssessmentNodeId)
  if (!objective || !control) throw new Error('Invalid statement fixture')
  return { assessmentId: execution.assessmentId, assessmentFrameworkNodeId: id,
    objectiveCode: objective.code, controlCode: control.code, capabilities: { canView: true },
    controlStatement: `Canonical ${control.code} requirement.\nSecond requirement paragraph.`,
    objectiveStatement: `Canonical ${objective.code} objective.\nSecond objective paragraph.` }
}
export function OpenTaskRequirementsFixture() {
  const bridge = useAssessmentControlMapBridge()
  useLayoutEffect(() => bridge?.registerRequirements({ read: () => selection, select: selected }), [bridge])
  useLayoutEffect(() => bridge?.registerLeaveGuard('objective-a', guard), [bridge])
  return <input aria-label="Retained task filter fixture draft" defaultValue="Unsaved fixture draft" />
}
function paint() {
  flushSync(() => root?.render(<ThemeProvider theme={theme}>
    <AssessmentControlMapWorkspaceBoundary><OpenTaskRequirementsFixture /></AssessmentControlMapWorkspaceBoundary>
  </ThemeProvider>))
}
function mount() {
  selection = assessmentControlMapSelection(testProjection(), null)
  host = document.createElement('div')
  document.body.appendChild(host)
  root = createRoot(host)
  paint()
}
async function open() {
  await button('Open Assessment Control Map').click()
  await expect.element(dialog()).toBeVisible()
  await expect.element(button('Both')).toBeEnabled()
  await button('Swimlane').click()
  await expect.element(page.getByTestId('assessment-control-map-swimlane')).toBeVisible()
}
async function filters() { await button(/^Filters/).click() }
async function choose(label: string, name: string) {
  await page.getByRole('combobox', { name: label, exact: true }).click()
  await page.getByRole('option', { name, exact: true }).click()
}
async function taskFilter(value: 'Has open tasks' | 'No open tasks' | 'Any') {
  await filters()
  await choose('Open tasks', value)
  await button('Close filters').click()
}
beforeEach(async () => {
  vi.resetAllMocks()
  await page.viewport(1440, 900)
  savedUrl = window.location.href
  savedHistory = window.history.state
  bodyOverflow = document.body.style.overflow
  bodyPadding = document.body.style.paddingRight
  execution = knownExecution()
  session = { targetOrganizationId: 'org-1', actorOrganizationId: 'provider-1',
    permissions: [artyPermissions.assessmentView, taskPermission] }
  guard.mockResolvedValue(true)
  selected.mockImplementation(value => { selection = value })
  services.session.mockImplementation(() => ({ context: session }))
  services.workspace.mockImplementation(() => ({
    organizationId: 'org-1', assessmentId: 'assessment-1', execution,
    workspace: { assessmentId: 'assessment-1' }, section: 'requirements', openSection: vi.fn(),
    permissionContext: { canViewWorkspace: true, canEditWorkspace: false, allowedSections: ['requirements'] },
  }))
  services.requests.mockResolvedValue({ items: [], totalCount: 0, page: 1, pageSize: 100 })
  services.configuration.mockResolvedValue({ organizationId: 'org-1', assessmentId: 'assessment-1', assessors: [] })
  services.statements.mockImplementation(async (_org: string, _assessment: string, id: string) => statement(id))
})
afterEach(async () => {
  flushSync(() => root?.unmount())
  root = null
  host?.remove()
  host = null
  window.history.replaceState(savedHistory, '', savedUrl)
  document.body.style.overflow = bodyOverflow
  document.body.style.paddingRight = bodyPadding
  vi.restoreAllMocks()
  await page.viewport(1440, 900)
})

describe('Control Map server-backed open-task filtering in Chromium', () => {
  it('distinguishes a completed-only Control total from an actual open task', async () => {
    mount(); await open(); await taskFilter('Has open tasks')
    await expect.poll(() => node('control-311').dataset.muted).toBe('true')
    expect(node('control-331').dataset.muted).toBe('false')
    expect(selected).not.toHaveBeenCalled()
    expect(guard).not.toHaveBeenCalled()
  })
  it('matches No open tasks from known zero rather than unknown data', async () => {
    mount(); await open(); await taskFilter('No open tasks')
    await expect.poll(() => node('control-311').dataset.muted).toBe('false')
    expect(node('control-331').dataset.muted).toBe('true')
  })
  it('keeps a genuinely empty open-task snapshot enabled and produces no Has matches', async () => {
    setCounts({ 'objective-c': 0 })
    mount(); await open(); await taskFilter('Has open tasks')
    expect(node('control-311').dataset.muted).toBe('true')
    expect(node('control-331').dataset.muted).toBe('true')
    await taskFilter('No open tasks')
    expect(node('control-311').dataset.muted).toBe('false')
    expect(node('control-331').dataset.muted).toBe('false')
  })
  it('disables the open-task choice for a legacy API payload', async () => {
    execution = testExecution()
    mount(); await open(); await filters()
    await expect.element(page.getByRole('combobox', { name: 'Open tasks', exact: true })).toHaveAttribute('aria-disabled', 'true')
    await expect.element(page.getByText(/Open-task data is unavailable in this execution snapshot/)).toBeVisible()
  })
  it('does not trust a retained backend capability without the live task-view permission', async () => {
    session.permissions = [artyPermissions.assessmentView]
    mount(); await open(); await filters()
    await expect.element(page.getByRole('combobox', { name: 'Open tasks', exact: true })).toHaveAttribute('aria-disabled', 'true')
  })
  it('does not enable negative filtering when even one count is absent', async () => {
    setCounts({ 'objective-a': undefined })
    mount(); await open(); await filters()
    await expect.element(page.getByRole('combobox', { name: 'Open tasks', exact: true })).toHaveAttribute('aria-disabled', 'true')
    await expect.element(page.getByText(/Unknown is not zero/)).toBeVisible()
  })
  it('discards the open session on permission revocation and disables stale task data on reopening', async () => {
    mount(); await open(); await taskFilter('Has open tasks')
    session = { ...session, permissions: [artyPermissions.assessmentView] }
    paint()
    await expect.element(dialog()).not.toBeInTheDocument()
    await open(); await filters()
    await expect.element(page.getByRole('combobox', { name: 'Open tasks', exact: true })).toHaveAttribute('aria-disabled', 'true')
    expect(selected).not.toHaveBeenCalled()
  })
  it('refreshes task matches from the next execution snapshot without replacing a pinned preview', async () => {
    mount(); await open()
    await userEvent.click(node('control-331'))
    await expect.element(page.getByTestId('control-map-requirement-text')).toHaveTextContent('Second requirement paragraph.')
    const preview = required('[data-preview-control-id]')
    await taskFilter('Has open tasks')
    setCounts({ 'objective-c': 0 })
    paint()
    await expect.poll(() => node('control-331').dataset.muted).toBe('true')
    expect(required('[data-preview-control-id]')).toBe(preview)
    expect(selected).not.toHaveBeenCalled()
  })
  it('combines task presence and an assessor filter on the same Objective', async () => {
    mount(); await open(); await filters()
    await choose('Open tasks', 'Has open tasks')
    await page.getByRole('combobox', { name: 'Assigned assessor', exact: true }).click()
    await page.getByRole('option', { name: 'Assessor assessor-1', exact: true }).click()
    await userEvent.keyboard('{Escape}')
    await button('Close filters').click()
    expect(node('control-311').dataset.muted).toBe('true')
    expect(node('control-331').dataset.muted).toBe('true')
  })
  it('retains open-task filtering through Half Bubble, Orbital and Swimlane switches', async () => {
    mount(); await open(); await taskFilter('Has open tasks')
    await button('Half Bubble').click()
    await expect.poll(() => node('control-311', 'half-bubble').dataset.muted).toBe('true')
    expect(node('control-331', 'half-bubble').dataset.muted).toBe('false')
    await button('Orbital').click()
    await button(/^\d+\s+Families$/).click()
    await expect.poll(() => node('family-ac', 'orbital').dataset.muted).toBe('true')
    expect(node('family-au', 'orbital').dataset.muted).toBe('false')
    await button('Swimlane').click()
    await button(/^\d+\s+Controls$/).click()
    expect(node('control-311').dataset.muted).toBe('true')
    expect(node('control-331').dataset.muted).toBe('false')
  })
  it('matches a direct Control task without inventing Objective links', async () => {
    setCounts({ 'objective-c': 0, 'control-311': 1 })
    mount(); await open(); await taskFilter('Has open tasks')
    expect(node('control-311').dataset.muted).toBe('false')
    expect(node('control-331').dataset.muted).toBe('true')
    await button(/^\d+\s+Sub Objectives$/).click()
    expect(node('objective-a').dataset.muted).toBe('true')
    expect(node('objective-b').dataset.muted).toBe('true')
  })
  it('changes only analytical filters without requesting task records or navigating', async () => {
    mount(); await open()
    const url = window.location.href
    const requestCount = services.requests.mock.calls.length
    const statementCount = services.statements.mock.calls.length
    await taskFilter('Has open tasks')
    await taskFilter('No open tasks')
    await taskFilter('Any')
    expect(services.requests.mock.calls.length).toBe(requestCount)
    expect(services.statements.mock.calls.length).toBe(statementCount)
    expect(window.location.href).toBe(url)
    expect(guard).not.toHaveBeenCalled()
    expect(selected).not.toHaveBeenCalled()
  })
  it('keeps an active unavailable filter fail closed and permits clearing it', async () => {
    mount(); await open(); await taskFilter('Has open tasks')
    execution = { ...execution, canViewOpenWorkItems: false }
    paint()
    await expect.element(page.getByTestId('control-map-open-tasks-unavailable')).toBeVisible()
    expect(node('control-311').dataset.muted).toBe('true')
    expect(node('control-331').dataset.muted).toBe('true')
    await filters(); await button('Clear filters').click(); await button('Close filters').click()
    await expect.element(page.getByTestId('control-map-open-tasks-unavailable')).not.toBeInTheDocument()
    expect(node('control-311').dataset.muted).toBe('false')
    expect(node('control-331').dataset.muted).toBe('false')
  })
  it('enables the optional filter when a complete authorized snapshot replaces a legacy one', async () => {
    execution = testExecution()
    mount(); await open(); await filters()
    await expect.element(page.getByRole('combobox', { name: 'Open tasks', exact: true })).toHaveAttribute('aria-disabled', 'true')
    execution = knownExecution()
    paint()
    await expect.element(page.getByRole('combobox', { name: 'Open tasks', exact: true })).not.toHaveAttribute('aria-disabled', 'true')
    await choose('Open tasks', 'Has open tasks'); await button('Close filters').click()
    expect(node('control-311').dataset.muted).toBe('true')
    expect(node('control-331').dataset.muted).toBe('false')
  })
})
