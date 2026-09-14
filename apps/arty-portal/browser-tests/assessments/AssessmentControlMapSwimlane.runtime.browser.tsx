import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { page, userEvent } from 'vitest/browser'
import { useLayoutEffect } from 'react'
import { flushSync } from 'react-dom'
import { createRoot, type Root } from 'react-dom/client'
import { createTheme, ThemeProvider } from '@mui/material'
import { artyPermissions } from '../../src/auth/permissions'
import AssessmentControlMapWorkspaceBoundary from '../../src/features/assessments/controlMap/AssessmentControlMapWorkspaceBoundary'
import { useAssessmentControlMapBridge } from '../../src/features/assessments/controlMap/AssessmentControlMapBridgeContext'
import { assessmentControlMapSelection } from '../../src/features/assessments/controlMap/assessmentControlMapNavigation'
import { testExecution, testProjection } from '../../src/features/assessments/controlMap/assessmentControlMapTestFixtures'
import { largeControlMapExecution } from '../../src/features/assessments/controlMap/assessmentControlMapScaleFixtures'
import { manySwimlaneFamilies } from '../../src/features/assessments/controlMap/assessmentControlMapSwimlaneFixtures'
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
const selected = vi.fn<(value: AssessmentRequirementSelection) => void>()
const guard = vi.fn<() => Promise<boolean>>()
let root: Root | null = null
let host: HTMLDivElement | null = null
let execution = testExecution()
let selection: AssessmentRequirementSelection
let session: { targetOrganizationId: string; actorOrganizationId: string; permissions: string[] }
let savedUrl = ''
let savedHistory: unknown
let bodyOverflow = ''
let bodyPadding = ''
let release: (() => void) | null = null

function required<T extends Element>(selector: string): T {
  const value = document.querySelector<T>(selector)
  if (!value) throw new Error(`Expected element: ${selector}`)
  return value
}
const button = (name: string | RegExp) => page.getByRole('button', { name, exact: typeof name === 'string' })
const dialog = () => page.getByRole('dialog', { name: 'Control Map', exact: true })
const canvas = () => required<HTMLDivElement>('[data-testid="assessment-control-map-swimlane-canvas"]')
const lane = (id: string) => required<HTMLElement>(`[data-swimlane-family-id="${id}"]`)
const node = (id: string) => required<HTMLButtonElement>(`[data-swimlane-node="${id}"]`)
const rail = (id: string) => required<HTMLElement>(`[data-swimlane-rail="${id}"]`)
const familyButton = (id: string) => required<HTMLButtonElement>(`[data-swimlane-family-button="${id}"]`)
async function frames(count = 4) {
  for (let i = 0; i < count; i++) await new Promise<void>(resolve => requestAnimationFrame(() => resolve()))
}
async function preview(id: string) {
  await expect.poll(() => document.querySelector('[data-preview-control-id]')?.getAttribute('data-preview-control-id')).toBe(id)
  await expect.element(page.getByTestId('control-map-requirement-text')).toHaveTextContent('Second requirement paragraph.')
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
export function SwimlaneRequirementsFixture() {
  const bridge = useAssessmentControlMapBridge()
  useLayoutEffect(() => bridge?.registerRequirements({ read: () => selection, select: selected }), [bridge])
  useLayoutEffect(() => bridge?.registerLeaveGuard('objective-a', guard), [bridge])
  return <input aria-label="Retained Swimlane fixture draft" defaultValue="Unsaved fixture draft" />
}
function paint() {
  flushSync(() => root?.render(<ThemeProvider theme={theme}>
    <AssessmentControlMapWorkspaceBoundary><SwimlaneRequirementsFixture /></AssessmentControlMapWorkspaceBoundary>
  </ThemeProvider>))
}
function mount(objective = false) {
  selection = assessmentControlMapSelection(testProjection(), objective ? 'objective-a' : null)
  host = document.createElement('div'); document.body.appendChild(host)
  root = createRoot(host); paint()
}
function emptyEvidence() { services.requests.mockResolvedValue({ items: [], totalCount: 0, page: 1, pageSize: 100 }) }
async function open(waitForEvidence = true) {
  await button('Open Assessment Control Map').click()
  await expect.element(dialog()).toBeVisible()
  if (waitForEvidence) await expect.element(button('Both')).toBeEnabled()
  await button('Swimlane').click()
  await expect.element(page.getByTestId('assessment-control-map-swimlane')).toBeVisible()
  await frames()
}
async function choose(label: string, name: string) {
  await page.getByRole('combobox', { name: label, exact: true }).click()
  await page.getByRole('option', { name, exact: true }).click()
}
beforeEach(async () => {
  vi.resetAllMocks()
  await page.viewport(1440, 900)
  savedUrl = window.location.href; savedHistory = window.history.state
  bodyOverflow = document.body.style.overflow; bodyPadding = document.body.style.paddingRight
  execution = testExecution()
  session = { targetOrganizationId: 'org-1', actorOrganizationId: 'provider-1', permissions: [artyPermissions.assessmentView] }
  guard.mockResolvedValue(true)
  selected.mockImplementation(value => { selection = value })
  services.session.mockImplementation(() => ({ context: session }))
  services.workspace.mockImplementation(() => ({
    organizationId: 'org-1', assessmentId: 'assessment-1', execution,
    workspace: { assessmentId: 'assessment-1' }, section: 'requirements', openSection: vi.fn(),
    permissionContext: { canViewWorkspace: true, canEditWorkspace: false, allowedSections: ['requirements'] },
  }))
  services.requests.mockResolvedValue({
    items: [{ id: 'request-1', requestNumber: 'ER-1', assessmentId: 'assessment-1', targetOrganizationId: 'org-1',
      requirementNodeId: 'control-311', title: 'Fixture evidence', evidenceNeeded: 'Fixture evidence',
      status: 'Under Review', priority: 'Normal', concurrencyToken: 'token', resolvedAtUtc: null }],
    totalCount: 1, page: 1, pageSize: 100,
  })
  services.configuration.mockResolvedValue({ organizationId: 'org-1', assessmentId: 'assessment-1', assessors: [] })
  services.statements.mockImplementation(async (_org: string, _assessment: string, id: string) => statement(id))
})
afterEach(async () => {
  flushSync(() => root?.unmount()); root = null
  release?.(); release = null
  await Promise.resolve()
  host?.remove(); host = null
  window.history.replaceState(savedHistory, '', savedUrl)
  document.body.style.overflow = bodyOverflow; document.body.style.paddingRight = bodyPadding
  vi.restoreAllMocks()
  await page.viewport(1440, 900)
})

describe('Swimlane real Chromium shared-workspace integration', () => {
  it('opens the third visualization without changing route or replacing the mounted draft', async () => {
    mount()
    const draft = required('[aria-label="Retained Swimlane fixture draft"]')
    const url = window.location.href
    await open()
    expect(required('[aria-label="Retained Swimlane fixture draft"]')).toBe(draft)
    expect(window.location.href).toBe(url)
    expect(selected).not.toHaveBeenCalled()
    expect(guard).not.toHaveBeenCalled()
    await expect.element(button('Swimlane')).toHaveAttribute('aria-pressed', 'true')
  })
  it('opens all 14 Family lanes and 110 Controls in canonical sequence', async () => {
    execution = largeControlMapExecution(); emptyEvidence(); mount(); await open()
    expect(canvas().querySelectorAll('[data-swimlane-family-id]')).toHaveLength(14)
    expect(canvas().querySelectorAll('[data-node-kind="control"]')).toHaveLength(110)
    const labels = Array.from(rail('large-family-0').querySelectorAll('[data-swimlane-label]'), item => item.textContent)
    expect(labels).toEqual(Array.from({ length: 22 }, (_, i) => `3.1.${i + 1}`))
    expect(new Set(Array.from(canvas().querySelectorAll<HTMLElement>('[data-swimlane-node]'),
      item => item.dataset.swimlaneNode)).size).toBe(110)
  })
  it('focuses a Family while leaving contextual lanes mounted in canonical order', async () => {
    mount(); await open()
    await userEvent.click(familyButton('family-ac'))
    expect(lane('family-ac').dataset.focused).toBe('true')
    expect(lane('family-au').dataset.muted).toBe('true')
    expect(canvas().querySelectorAll('[data-node-kind="control"]')).toHaveLength(2)
    await button('All Controls').click()
    expect(lane('family-au').dataset.muted).toBe('false')
  })
  it('renders a Families summary and returns directly to its Control lane', async () => {
    mount(); await open(); await button(/^\d+\s+Families$/).click()
    expect(canvas().querySelectorAll('[data-swimlane-summary]')).toHaveLength(2)
    expect(canvas().querySelectorAll('[data-swimlane-node]')).toHaveLength(0)
    expect(required('[data-swimlane-summary="family-ac"]').textContent).toContain('1 outstanding Evidence Requests')
    await userEvent.click(familyButton('family-ac'))
    expect(canvas().querySelectorAll('[data-node-kind="control"]')).toHaveLength(2)
  })
  it('shows all Objectives grouped by their canonical Controls at Sub Objectives level', async () => {
    mount(); await open(); await button(/^\d+\s+Sub Objectives$/).click()
    expect(canvas().querySelectorAll('[data-swimlane-control-group]')).toHaveLength(2)
    expect(canvas().querySelectorAll('[data-node-kind="objective"]')).toHaveLength(3)
    expect(node('objective-a').getAttribute('aria-label')).toContain('Identify authorized users')
  })
  it('opens the same full-text preview from hover and keyboard focus', async () => {
    mount(); await open()
    await userEvent.hover(node('control-311')); await preview('control-311')
    node('control-331').focus()
    await preview('control-331')
    expect(selected).not.toHaveBeenCalled()
    expect(guard).not.toHaveBeenCalled()
  })
  it('pins a selected Control while subsequent hover cannot replace its preview', async () => {
    mount(); await open()
    await userEvent.click(node('control-311')); await preview('control-311')
    await userEvent.hover(node('control-331')); await frames()
    expect(required('[data-preview-control-id]').getAttribute('data-preview-control-id')).toBe('control-311')
    expect(required('[data-preview-control-id]').getAttribute('data-preview-pinned')).toBe('true')
    expect(guard).not.toHaveBeenCalled()
  })
  it('retains all canonical statement paragraphs and every Objective in the preview', async () => {
    mount(); await open(); await userEvent.click(node('control-311')); await preview('control-311')
    expect(required('[data-objective-statement="objective-a"]').textContent).toContain('Second objective paragraph.')
    expect(required('[data-objective-statement="objective-b"]').textContent).toContain('Second objective paragraph.')
    expect(required('[data-testid="control-map-requirement-text"]').textContent).toContain('\n')
  })
  it('awaits the real registered save guard before explicit Objective navigation', async () => {
    guard.mockImplementation(() => new Promise<boolean>(resolve => { release = () => resolve(true) }))
    mount(true); await open(); await userEvent.click(node('control-311')); await preview('control-311')
    await page.getByRole('button', { name: /\[b\].*Limit permitted transactions/ }).click()
    await expect.poll(() => guard.mock.calls.length).toBe(1)
    expect(selected).not.toHaveBeenCalled()
    await expect.element(dialog()).toBeVisible()
    release?.()
    await expect.poll(() => selected.mock.calls.length).toBe(1)
    expect(selection.objectiveId).toBe('objective-b')
    await expect.element(dialog()).not.toBeInTheDocument()
  })
  it('keeps the draft and dialog when the save guard refuses navigation', async () => {
    guard.mockResolvedValue(false)
    mount(true); await open(); await userEvent.click(node('control-311')); await preview('control-311')
    await button('Go to Objectives').click()
    await expect.poll(() => guard.mock.calls.length).toBe(1)
    await expect.element(dialog()).toBeVisible()
    expect(selected).not.toHaveBeenCalled()
    expect(required<HTMLInputElement>('[aria-label="Retained Swimlane fixture draft"]').value).toBe('Unsaved fixture draft')
  })
  it('navigates from an Objective rail node only through the canonical bridge', async () => {
    mount(); await open(); await button(/^\d+\s+Sub Objectives$/).click()
    await userEvent.click(node('objective-b'))
    await expect.poll(() => selected.mock.calls.length).toBe(1)
    expect(selection.objectiveId).toBe('objective-b')
  })
  it('retains the mounted preview, search, mode and selection when switching styles', async () => {
    mount(); await open(); await userEvent.click(node('control-311')); await preview('control-311')
    const original = required('[data-preview-control-id]')
    await page.getByRole('textbox', { name: 'Search Control Map' }).fill('authorized')
    await button('Both').click()
    await button('Orbital').click()
    expect(required('[data-preview-control-id]')).toBe(original)
    await button('Swimlane').click()
    expect(required('[data-preview-control-id]')).toBe(original)
    await expect.element(button('Both')).toHaveAttribute('aria-pressed', 'true')
    await expect.element(page.getByRole('textbox', { name: 'Search Control Map' })).toHaveValue('authorized')
    expect(selected).not.toHaveBeenCalled()
  })
  it('keeps a deliberate Families level when closing and reopening the same session', async () => {
    mount(); await open(); await button(/^\d+\s+Families$/).click()
    await button('Close Control Map').click()
    await expect.element(dialog()).not.toBeInTheDocument()
    await button('Open Assessment Control Map').click()
    await expect.element(page.getByTestId('assessment-control-map-swimlane')).toBeVisible()
    expect(canvas().querySelectorAll('[data-swimlane-summary]')).toHaveLength(2)
  })
  it('keeps all nodes and lane order while search mutes nonmatching branches', async () => {
    mount(); await open()
    const before = Array.from(canvas().querySelectorAll<HTMLElement>('[data-swimlane-family-id]'), item => item.dataset.swimlaneFamilyId)
    await page.getByRole('textbox', { name: 'Search Control Map' }).fill('audit records')
    expect(node('control-311').dataset.muted).toBe('true')
    expect(node('control-331').dataset.muted).toBe('false')
    expect(Array.from(canvas().querySelectorAll<HTMLElement>('[data-swimlane-family-id]'), item => item.dataset.swimlaneFamilyId)).toEqual(before)
  })
  it('applies the shared Family filter without removing contextual lane rows', async () => {
    mount(); await open(); await button(/^Filters/).click()
    await choose('Family', 'AC Access Control'); await userEvent.keyboard('{Escape}')
    await button('Close filters').click()
    expect(lane('family-au').dataset.muted).toBe('true')
    expect(canvas().querySelectorAll('[data-swimlane-family-id]')).toHaveLength(2)
  })
  it('counts real request identities sharing one status label', async () => {
    const record = { id: 'r1', requestNumber: 'ER-1', assessmentId: 'assessment-1', targetOrganizationId: 'org-1',
      requirementNodeId: 'control-311', title: 'Fixture', evidenceNeeded: 'Fixture', status: 'Under Review',
      priority: 'Normal', concurrencyToken: 'x', resolvedAtUtc: null }
    services.requests.mockResolvedValue({ items: [record, { ...record, id: 'r2' }], totalCount: 2, page: 1, pageSize: 100 })
    mount(); await open(); await button(/^\d+\s+Families$/).click()
    expect(required('[data-swimlane-summary="family-ac"]').textContent).toContain('2 outstanding Evidence Requests')
  })
  it('keeps unavailable Evidence unknown rather than presenting an empty result', async () => {
    services.requests.mockRejectedValue(new Error('Denied'))
    mount(); await open(false)
    await expect.element(button('Both')).toBeDisabled()
    await expect.element(button('Evidence')).toBeDisabled()
    expect(required('[data-testid="assessment-control-map-swimlane-matrix"]').textContent).toContain('Evidence Requests unavailable')
    expect(canvas().querySelectorAll('[data-node-kind="control"]')).toHaveLength(2)
  })
  it('rejects foreign Evidence metadata without rendering its status', async () => {
    services.requests.mockResolvedValue({ items: [{ id: 'foreign', assessmentId: 'assessment-1',
      targetOrganizationId: 'other-org', status: 'Secret foreign status' }], totalCount: 1, page: 1, pageSize: 100 })
    mount(); await open(false)
    await expect.element(button('Evidence')).toBeDisabled()
    expect(document.body.textContent).not.toContain('Secret foreign status')
  })
  it('renders Both mode as canonical status fill plus Evidence pattern', async () => {
    mount(); await open()
    const fill = node('control-311').querySelector('[data-node-surface]')!.getAttribute('fill')
    await button('Both').click()
    expect(node('control-311').querySelector('[data-node-surface]')!.getAttribute('fill')).toBe(fill)
    expect(node('control-311').querySelector('[data-evidence-pattern]')).not.toBeNull()
    await expect.element(page.getByTestId('swimlane-color-legend')).toHaveTextContent('Pattern: outstanding Evidence Request status.')
  })
  it('distinguishes current Assessment location from status and map selection', async () => {
    mount(true); await open()
    expect(node('control-311').querySelector('[data-swimlane-current-ring]')).not.toBeNull()
    await userEvent.click(node('control-311'))
    expect(node('control-311').querySelector('[data-swimlane-selection-ring]')).not.toBeNull()
    expect(node('control-311').getAttribute('aria-current')).toBe('location')
  })
  it('keeps Family identity fixed while its long Control rail scrolls horizontally', async () => {
    execution = largeControlMapExecution(); emptyEvidence(); mount(); await open()
    const identity = required('[data-swimlane-family-id="large-family-0"] [data-swimlane-family-identity]')
    const before = identity.getBoundingClientRect()
    const target = rail('large-family-0')
    expect(target.scrollWidth).toBeGreaterThan(target.clientWidth)
    target.scrollLeft = 500; await frames()
    expect(identity.getBoundingClientRect().left).toBeCloseTo(before.left, 1)
    expect(canvas().scrollLeft).toBe(0)
  })
  it('jumps to a Family using only the lane scroll region without changing Assessment selection', async () => {
    execution = largeControlMapExecution(); emptyEvidence(); mount(); await open()
    const pageScroll = window.scrollY
    await choose('Jump to Family', 'D14 Synthetic Domain 14')
    await expect.poll(() => canvas().scrollTop).toBeGreaterThan(0)
    expect(window.scrollY).toBe(pageScroll)
    expect(selected).not.toHaveBeenCalled()
    expect(lane('large-family-13').dataset.focused).toBe('false')
  })
  it('supports horizontal keyboard navigation, Home, End and vertical Family navigation', async () => {
    execution = largeControlMapExecution(); emptyEvidence(); mount(); await open()
    node('large-control-0').focus()
    await userEvent.keyboard('{ArrowRight}')
    expect(document.activeElement).toBe(node('large-control-1'))
    await userEvent.keyboard('{End}')
    expect(document.activeElement).toBe(node('large-control-21'))
    expect(rail('large-family-0').scrollLeft).toBeGreaterThan(0)
    await userEvent.keyboard('{ArrowDown}')
    await expect.poll(() => document.activeElement?.getAttribute('data-swimlane-family-button')).toBe('large-family-1')
    expect(selected).not.toHaveBeenCalled()
  })
  it('expands Objective nodes in one lane without switching every other lane', async () => {
    mount(); await open(); await button('Actions for Family AC').click()
    await page.getByRole('menuitem', { name: 'Expand lane Objectives' }).click()
    expect(lane('family-ac').querySelectorAll('[data-node-kind="objective"]')).toHaveLength(2)
    expect(lane('family-au').querySelectorAll('[data-node-kind="control"]')).toHaveLength(1)
    await button('Actions for Family AC').click()
    await page.getByRole('menuitem', { name: 'Collapse lane Objectives' }).click()
    expect(lane('family-ac').querySelectorAll('[data-node-kind="control"]')).toHaveLength(1)
  })
  it('windows large Family lists and exposes their complete structural size', async () => {
    execution = manySwimlaneFamilies(120); emptyEvidence(); mount(); await open()
    const rendered = canvas().querySelectorAll('[data-swimlane-family-id]')
    expect(rendered.length).toBeLessThan(30)
    expect(rendered[0]!.getAttribute('aria-setsize')).toBe('120')
    await choose('Jump to Family', 'F120 Synthetic Family 120')
    await expect.poll(() => canvas().querySelector('[data-swimlane-family-id="swim-family-119"]')).not.toBeNull()
    expect(canvas().querySelectorAll('[data-swimlane-family-id]').length).toBeLessThan(30)
  })
  it('keeps keyboard access to initially unmounted Family rows', async () => {
    execution = manySwimlaneFamilies(120); emptyEvidence(); mount(); await open()
    familyButton('swim-family-0').focus()
    await userEvent.keyboard('{Control>}{End}{/Control}')
    await expect.poll(() => document.activeElement?.getAttribute('data-swimlane-family-button')).toBe('swim-family-119')
    await userEvent.keyboard('{ArrowUp}')
    await expect.poll(() => document.activeElement?.getAttribute('data-swimlane-family-button')).toBe('swim-family-118')
  })
  it('docks the requirement preview beside readable lanes at split-window width', async () => {
    await page.viewport(870, 942)
    execution = largeControlMapExecution(); emptyEvidence(); mount(); await open()
    await userEvent.click(node('large-control-0')); await preview('large-control-0'); await frames()
    const grid = required<HTMLElement>('[data-testid="control-map-diagram-grid"]')
    const aside = required('aside[aria-label="Control and Objective preview"]').getBoundingClientRect()
    const left = canvas().getBoundingClientRect()
    expect(grid.getAttribute('data-preview-layout')).toBe('docked')
    expect(left.right).toBeLessThanOrEqual(aside.left + 1)
    expect(aside.right).toBeLessThanOrEqual(window.innerWidth)
    expect(Number.parseFloat(getComputedStyle(node('large-control-0').querySelector('[data-swimlane-label]')!).fontSize)).toBeGreaterThanOrEqual(14)
  })
  it('keeps lane scrolling local at laptop size with the shell and footer visible', async () => {
    await page.viewport(1280, 720)
    execution = largeControlMapExecution(); emptyEvidence(); mount(); await open()
    const host = required<HTMLElement>('[data-testid="assessment-control-map-visualization-host"]')
    const top = required('[data-map-header]').getBoundingClientRect().top
    canvas().scrollTop = 600; await frames()
    expect(host.scrollTop).toBe(0)
    expect(required('[data-map-header]').getBoundingClientRect().top).toBeCloseTo(top, 1)
    expect(required('[data-map-footer]').getBoundingClientRect().bottom).toBeLessThanOrEqual(window.innerHeight)
  })
  it('scales only the nodes and keeps labels and pointer targets above readability floors', async () => {
    mount(); await open()
    const title = required('#assessment-control-map-title')
    const font = getComputedStyle(title).fontSize
    const radius = Number(node('control-311').querySelector('[data-node-surface]')!.getAttribute('r'))
    await button('Zoom Control Map in').click()
    expect(Number(node('control-311').querySelector('[data-node-surface]')!.getAttribute('r'))).toBeGreaterThan(radius)
    expect(getComputedStyle(title).fontSize).toBe(font)
    await button('Fit Control Map to view').click()
    expect(Number(node('control-311').querySelector('[data-node-surface]')!.getAttribute('r'))).toBe(radius)
  })
  it('renders the mobile expandable hierarchy and retains explicit navigation', async () => {
    await page.viewport(390, 844)
    mount(); await open()
    const summary = page.getByText('AC Access Control (1 Controls)', { exact: true })
    await summary.click()
    await button('AC.L2-3.1.1 Authorized system access').click()
    await preview('control-311')
    expect(selected).not.toHaveBeenCalled()
    await page.getByRole('button', { name: /\[b\].*Limit permitted transactions/ }).click()
    await expect.poll(() => selected.mock.calls.length).toBe(1)
    expect(selection.objectiveId).toBe('objective-b')
  })
  it('discards the active view and preview after permission revocation', async () => {
    mount(); await open()
    session = { ...session, permissions: [] }; paint()
    await expect.element(dialog()).not.toBeInTheDocument()
    await expect.element(button('Open Assessment Control Map')).not.toBeInTheDocument()
  })
  it('does not repeat statement requests while a selected preview remains pinned', async () => {
    mount(); await open(); await userEvent.click(node('control-311')); await preview('control-311')
    const count = services.statements.mock.calls.length
    await userEvent.hover(node('control-331')); await frames(12)
    expect(services.statements.mock.calls.length).toBe(count)
  })
  it('keeps an empty pinned Framework safe and informative', async () => {
    execution.nodes = []; emptyEvidence(); mount(); await open()
    await expect.element(page.getByText('No authorized Families are present in this Assessment snapshot.')).toBeVisible()
    expect(selected).not.toHaveBeenCalled()
  })
})
