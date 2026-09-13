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
import { halfBubbleAcceptanceExecution } from '../../src/features/assessments/controlMap/assessmentControlMapHalfBubbleAcceptanceFixtures'
import { largeControlMapExecution } from '../../src/features/assessments/controlMap/assessmentControlMapScaleFixtures'
import { buildAssessmentControlMapProjection } from '../../src/features/assessments/controlMap/assessmentControlMapModel'
import type { AssessmentRequirementSelection } from '../../src/features/assessments/requirements/models/assessmentRequirementsExperienceModel'

// Only identity/workspace inputs and API edges are fixtures. Render the real session,
// shell, diagram, preview, navigation bridge and native Chromium layout.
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
  const element = document.querySelector<T>(selector)
  if (!element) throw new Error(`Expected live element: ${selector}`)
  return element
}
const button = (name: string | RegExp) => page.getByRole('button', { name, exact: typeof name === 'string' })
const dialog = () => page.getByRole('dialog', { name: 'Control Map', exact: true })
function node(id: string, view = 'half-bubble') {
  return required<SVGGElement>(`[data-testid="assessment-control-map-${view}-canvas"] [data-node-id="${id}"]`)
}
function geometry() {
  return Array.from(document.querySelectorAll<SVGGElement>(
    '[data-testid="assessment-control-map-half-bubble-canvas"] [data-node-id]',
  )).map(item => [item.dataset.nodeId, item.style.transform])
}
function statement(id: string) {
  const objective = execution.nodes.find(item => item.assessmentFrameworkNodeId === id)
  const control = execution.nodes.find(item => item.assessmentFrameworkNodeId === objective?.parentAssessmentNodeId)
  if (!objective || !control) throw new Error('Invalid statement fixture')
  return {
    assessmentId: execution.assessmentId, assessmentFrameworkNodeId: id,
    objectiveCode: objective.code, controlCode: control.code, capabilities: { canView: true },
    controlStatement: `Canonical ${control.code} requirement.\nSecond requirement paragraph.`,
    objectiveStatement: `Canonical ${objective.code} objective.\nSecond objective paragraph.`,
  }
}
export function HalfBubbleRequirementsFixture() {
  const bridge = useAssessmentControlMapBridge()
  useLayoutEffect(() => bridge?.registerRequirements({
    read: () => selection,
    select: selected,
  }), [bridge])
  useLayoutEffect(() => bridge?.registerLeaveGuard('objective-a', guard), [bridge])
  return <input aria-label="Retained fixture draft" defaultValue="Unsaved fixture draft" />
}
function paint() {
  flushSync(() => root?.render(<ThemeProvider theme={theme}>
    <AssessmentControlMapWorkspaceBoundary><HalfBubbleRequirementsFixture /></AssessmentControlMapWorkspaceBoundary>
  </ThemeProvider>))
}
function mount(objective = false) {
  selection = assessmentControlMapSelection(testProjection(), objective ? 'objective-a' : null)
  host = document.createElement('div')
  document.body.appendChild(host)
  root = createRoot(host)
  paint()
}
async function openHalf(controls = true, waitForEvidence = true) {
  await button('Open Assessment Control Map').click()
  await expect.element(dialog()).toBeVisible()
  if (waitForEvidence) await expect.element(button('Both')).toBeEnabled()
  await button('Half Bubble').click()
  if (controls) await expect.element(button('All Controls')).toBeDisabled()
  await expect.element(page.getByTestId('assessment-control-map-half-bubble')).toBeVisible()
  await settleHalfBubbleViewport()
}
async function settleHalfBubbleViewport() {
  const canvas = document.querySelector<HTMLElement>('[data-testid="assessment-control-map-half-bubble-canvas"]')
  // Mobile renders the already-tested hierarchy rather than the desktop canvas.
  if (!canvas) return
  await expect.poll(async () => {
    const snapshot = () => JSON.stringify([
      canvas.clientWidth, canvas.clientHeight,
      canvas.dataset.viewportWidth, canvas.dataset.viewportHeight, canvas.dataset.renderScale,
      canvas.querySelector('svg')?.getAttribute('style'),
    ])
    const before = snapshot()
    await frames(3)
    return canvas.isConnected && canvas.clientWidth > 0 && canvas.clientHeight > 0 &&
      Number(canvas.dataset.viewportWidth) === canvas.clientWidth &&
      Number(canvas.dataset.viewportHeight) === canvas.clientHeight &&
      Number(canvas.dataset.renderScale) > 0 && before === snapshot()
  }).toBe(true)
}
async function chooseDomain(code: string, title: string) {
  await button('Half Bubble Domains key').click()
  await page.getByRole('group', { name: 'Half Bubble Domains', exact: true })
    .getByRole('button', { name: `${code} ${title}`, exact: true }).click()
}
async function loadedPreview(id: string) {
  await expect.poll(() => document.querySelector('[data-preview-control-id]')?.getAttribute('data-preview-control-id')).toBe(id)
  await expect.element(page.getByTestId('control-map-requirement-text')).toHaveTextContent('Second requirement paragraph.')
}
beforeEach(async () => {
  vi.resetAllMocks()
  await page.viewport(1440, 900)
  savedUrl = window.location.href
  savedHistory = window.history.state
  bodyOverflow = document.body.style.overflow
  bodyPadding = document.body.style.paddingRight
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
  flushSync(() => root?.unmount())
  root = null
  release?.()
  release = null
  await Promise.resolve()
  host?.remove()
  host = null
  window.history.replaceState(savedHistory, '', savedUrl)
  document.body.style.overflow = bodyOverflow
  document.body.style.paddingRight = bodyPadding
  vi.restoreAllMocks()
  await page.viewport(1440, 900)
})

describe('Half Bubble real Chromium and shared-state runtime', () => {
  it('enables Half Bubble without enabling Swimlane or changing the Assessment route', async () => {
    mount()
    const url = window.location.href
    await openHalf()
    await expect.element(button('Half Bubble')).toHaveAttribute('aria-pressed', 'true')
    await expect.element(button('Swimlane')).toBeDisabled()
    expect(window.location.href).toBe(url)
    expect(selected).not.toHaveBeenCalled()
  })
  it('renders the complete congressional Control view without Objective satellites', async () => {
    execution = largeControlMapExecution()
    services.requests.mockResolvedValue({ items: [], totalCount: 0, page: 1, pageSize: 100 })
    mount()
    await openHalf()
    expect(document.querySelectorAll('[data-node-kind="control"]')).toHaveLength(110)
    expect(document.querySelectorAll('[data-node-kind="objective"]')).toHaveLength(0)
    expect(document.querySelectorAll('[data-domain-arc]')).toHaveLength(14)
    const text = node('large-control-0').querySelector('text')!
    const matrix = text.getScreenCTM()!
    expect(parseFloat(getComputedStyle(text).fontSize) * Math.hypot(matrix.a, matrix.b)).toBeGreaterThanOrEqual(13)
  })
  it('opens all Controls first and supports an explicitly chosen Families view', async () => {
    mount()
    await openHalf(false)
    expect(document.querySelectorAll('[data-node-kind="control"]')).toHaveLength(2)
    await button(/^\d+\s+Families$/).click()
    expect(document.querySelectorAll('[data-node-kind="family"]')).toHaveLength(2)
    expect(document.querySelectorAll('[data-node-kind="control"]')).toHaveLength(0)
    await userEvent.click(node('family-ac'))
    await expect.poll(() => document.querySelectorAll('[data-node-kind="control"]').length).toBe(1)
    expect(document.querySelector('[data-node-id="control-331"]')).toBeNull()
  })
  it('focuses the 22-Control Domain without retaining unrelated outside Controls', async () => {
    execution = largeControlMapExecution()
    // This hierarchy has no control-311. A complete, authorized empty response
    // is the evidence fixture for this geometry-only scenario.
    services.requests.mockResolvedValue({ items: [], totalCount: 0, page: 1, pageSize: 100 })
    mount()
    await openHalf()
    await chooseDomain('D1', 'Synthetic Domain 1')
    await expect.poll(() => halfCanvas().querySelectorAll('[data-node-kind="control"]').length).toBe(22)
    expect(halfCanvas().querySelectorAll('[data-muted="true"]').length).toBe(0)
    expect(halfCanvas().querySelectorAll('[data-domain-arc]').length).toBe(1)
    await button('All Controls').click()
    await expect.poll(() => halfCanvas().querySelectorAll('[data-node-kind="control"]').length).toBe(110)
  })
  it('pins a Control without navigation or rearranging the complete semicircle', async () => {
    mount()
    await openHalf()
    const before = geometry()
    await userEvent.click(node('control-311'))
    await loadedPreview('control-311')
    await userEvent.hover(node('control-331'))
    expect(geometry()).toEqual(before)
    expect(required<HTMLElement>('[data-preview-control-id]').dataset.previewControlId).toBe('control-311')
    expect(selected).not.toHaveBeenCalled()
    expect(guard).not.toHaveBeenCalled()
  })
  it('supports magnified keyboard preview and Enter selection without navigating', async () => {
    mount()
    await openHalf()
    node('control-331').focus()
    await loadedPreview('control-331')
    await expect.element(page.getByTestId('control-map-hover-lens')).toHaveAttribute('data-hover-node-id', 'control-331')
    await userEvent.keyboard('{Enter}')
    expect(node('control-331').getAttribute('aria-pressed')).toBe('true')
    expect(selected).not.toHaveBeenCalled()
  })
  it('renders full canonical statements and paragraph boundaries in the shared preview', async () => {
    mount()
    await openHalf()
    await userEvent.click(node('control-311'))
    await loadedPreview('control-311')
    expect(required('[data-testid="control-map-requirement-text"]').textContent).toBe(statement('objective-a').controlStatement)
    expect(required('[data-objective-statement="objective-b"]').textContent).toBe(statement('objective-b').objectiveStatement)
    expect(getComputedStyle(required('[data-objective-statement="objective-a"]')).whiteSpace).toBe('pre-wrap')
  })
  it('waits for the real navigation bridge save guard before opening an Objective', async () => {
    let resolve!: (value: boolean) => void
    const pending = new Promise<boolean>(complete => { resolve = complete })
    release = () => resolve(false)
    guard.mockImplementation(() => pending)
    mount(true)
    await openHalf()
    await userEvent.click(node('control-311'))
    await button(/^\[b\] Limit permitted transactions/).click()
    await expect.poll(() => guard.mock.calls.length).toBe(1)
    expect(selected).not.toHaveBeenCalled()
    resolve(true)
    await expect.element(dialog()).not.toBeInTheDocument()
    expect(selection.objectiveId).toBe('objective-b')
  })
  it('retains the draft and dialog when the Objective guard refuses navigation', async () => {
    guard.mockResolvedValue(false)
    mount(true)
    await openHalf()
    await userEvent.click(node('control-311'))
    await button('Go to Objectives').click()
    await expect.element(page.getByText(/Navigation paused\./)).toBeVisible()
    expect(selected).not.toHaveBeenCalled()
    expect(required<HTMLInputElement>('[aria-label="Retained fixture draft"]').value).toBe('Unsaved fixture draft')
  })
  it('preserves search filters mode zoom and the mounted pinned preview on a style round trip', async () => {
    mount()
    await openHalf()
    await chooseDomain('AC', 'Access Control')
    await userEvent.click(node('control-311'))
    await loadedPreview('control-311')
    await page.getByRole('textbox', { name: 'Search Control Map' }).fill('authorized')
    await button('Both').click()
    await button(/^Filters/).click()
    await page.getByRole('combobox', { name: 'Family', exact: true }).click()
    await page.getByRole('option', { name: 'AC Access Control', exact: true }).click()
    await userEvent.keyboard('{Escape}')
    await button('Zoom Control Map in').click()
    const preview = required('[data-preview-control-id]')
    const draft = required('[aria-label="Retained fixture draft"]')
    const requestCount = services.statements.mock.calls.length
    await button('Orbital').click()
    await expect.element(page.getByTestId('assessment-control-map-orbital-canvas')).toBeVisible()
    expect(required('[data-preview-control-id]')).toBe(preview)
    await button('Half Bubble').click()
    await expect.element(page.getByTestId('assessment-control-map-half-bubble-canvas')).toBeVisible()
    await expect.element(page.getByRole('textbox', { name: 'Search Control Map' })).toHaveValue('authorized')
    await expect.element(button('Both')).toHaveAttribute('aria-pressed', 'true')
    expect(required('[data-preview-control-id]')).toBe(preview)
    expect(required('[aria-label="Retained fixture draft"]')).toBe(draft)
    expect(required('.MuiBadge-badge').textContent).toBe('1')
    expect(document.body.textContent).toContain('110%')
    expect(services.statements.mock.calls.length).toBe(requestCount)
    expect(guard).not.toHaveBeenCalled()
  })
  it('mutes unmatched Controls without changing their seats or removing branches', async () => {
    mount()
    await openHalf()
    const before = geometry()
    await page.getByRole('textbox', { name: 'Search Control Map' }).fill('audit records')
    await expect.poll(() => node('control-311').dataset.muted).toBe('true')
    expect(node('control-331').dataset.muted).toBe('false')
    expect(geometry()).toEqual(before)
  })
  it('supports keyboard Domain labels and the full Controls metric reset', async () => {
    mount()
    await openHalf()
    required<SVGGElement>('[data-domain-arc="family-ac"] [data-domain-label-target]').focus()
    await userEvent.keyboard('{Enter}')
    await expect.poll(() => document.querySelector('[data-node-id="control-331"]')).toBeNull()
    await button(/^\d+\s+Controls$/).click()
    await expect.poll(() => node('control-331').dataset.muted).toBe('false')
    await button(/^\d+\s+Families$/).click()
    await expect.poll(() => document.querySelectorAll('[data-node-kind="control"]').length).toBe(0)
  })
  it('does not enable Evidence modes after a failed scoped request', async () => {
    services.requests.mockRejectedValue(new Error('Denied fixture request'))
    mount()
    await openHalf(true, false)
    await expect.element(page.getByText(/Evidence Request status is unavailable\./)).toBeVisible()
    await expect.element(button('Both')).toBeDisabled()
    await expect.element(button('Evidence')).toBeDisabled()
    expect(node('control-311')).toBeInTheDocument()
  })
  it('discards the open Half Bubble map after permission revocation', async () => {
    mount()
    await openHalf()
    session = { ...session, permissions: [] }
    paint()
    await expect.element(dialog()).not.toBeInTheDocument()
    await expect.element(button('Open Assessment Control Map')).not.toBeInTheDocument()
  })
  it('uses a mobile hierarchy with working Control selection and explicit Objective navigation', async () => {
    await page.viewport(390, 844)
    mount()
    await openHalf()
    await expect.element(page.getByTestId('assessment-control-map-half-bubble-canvas')).not.toBeInTheDocument()
    await userEvent.click(required<HTMLElement>('[aria-label="Assessment hierarchy for small screens"] summary'))
    await button('AC.L2-3.1.1 Authorized system access').click()
    await loadedPreview('control-311')
    await button(/^\[b\] Limit permitted transactions/).click()
    await expect.element(dialog()).not.toBeInTheDocument()
    expect(selection.objectiveId).toBe('objective-b')
  })
  it('zooms only the canvas and fits the active visualization without scaling the shell', async () => {
    mount()
    await openHalf()
    const canvas = required<HTMLElement>('[data-testid="assessment-control-map-half-bubble-canvas"]')
    const title = required<HTMLElement>('#assessment-control-map-title')
    const fontSize = getComputedStyle(title).fontSize
    const svg = canvas.querySelector<SVGSVGElement>(':scope > svg')!
    // Page layout and scrollbar settlement can change the available viewport.
    // Verify the zoom multiplier against that viewport, not the initial fallback size.
    const currentFit = () => Math.min(
      Math.max(1, canvas.clientWidth - 8) / svg.viewBox.baseVal.width,
      Math.max(1, canvas.clientHeight - 8) / svg.viewBox.baseVal.height,
    )
    expect(Number(canvas.dataset.renderScale) / currentFit()).toBeCloseTo(1, 6)
    await button('Zoom Control Map in').click()
    await settleHalfBubbleViewport()
    expect(Number(canvas.dataset.renderScale) / currentFit()).toBeCloseTo(1.1, 6)
    expect(svg.getBoundingClientRect().width).toBeCloseTo(
      Math.floor(svg.viewBox.baseVal.width * Number(canvas.dataset.renderScale)), 0,
    )
    expect(getComputedStyle(title).fontSize).toBe(fontSize)
    await button('Fit Control Map to view').click()
    await settleHalfBubbleViewport()
    expect(Number(canvas.dataset.renderScale) / currentFit()).toBeCloseTo(1, 6)
    await expect.poll(() => canvas.dataset.viewMode).toBe('fit')
    expect(svg.getBoundingClientRect().width).toBeLessThanOrEqual(canvas.clientWidth + 1)
  })
})

function halfCanvas() {
  return required<HTMLElement>('[data-testid="assessment-control-map-half-bubble-canvas"]')
}
function surface(id: string) {
  return node(id).querySelector<SVGCircleElement>('[data-node-surface]')!
}
function colorsByNode() {
  return Object.fromEntries(Array.from(
    document.querySelectorAll<SVGGElement>('[data-testid="assessment-control-map-half-bubble-canvas"] [data-node-kind="control"]'),
  ).map(element => [element.dataset.nodeId, element.querySelector('[data-node-surface]')!.getAttribute('fill')]))
}
async function frames(count: number) {
  for (let i = 0; i < count; i++) await new Promise<void>(resolve => requestAnimationFrame(() => resolve()))
}
function screenState() {
  const viewport = halfCanvas()
  const rect = viewport.querySelector('svg')!.getBoundingClientRect()
  return [viewport.scrollLeft, viewport.scrollTop, rect.x, rect.y, rect.width, rect.height,
    Number(viewport.dataset.renderScale)]
}
async function assertStableFrames() {
  await frames(4)
  const expected = screenState()
  for (let i = 0; i < 24; i++) {
    await frames(1)
    screenState().forEach((value, j) => expect(Math.abs(value - expected[j]!)).toBeLessThan(.6))
  }
}
describe('Step 239G.R1 full opening and visual stability', () => {
  it('opens the full Control view directly even from a focused Orbital Domain', async () => {
    mount(true)
    await button('Open Assessment Control Map').click()
    await expect.element(button('Both')).toBeEnabled()
    await userEvent.click(node('family-ac', 'orbital'))
    await button('Half Bubble').click()
    await expect.element(button('All Controls')).toBeDisabled()
    expect(document.querySelectorAll('[data-node-kind="control"]')).toHaveLength(2)
    expect(node('control-331').dataset.muted).toBe('false')
    expect(selection.objectiveId).toBe('objective-a')
    expect(guard).not.toHaveBeenCalled()
  })
  it('uses distinct Domain fills for all 14 Domains without relying on assessment status', async () => {
    execution = largeControlMapExecution()
    services.requests.mockResolvedValue({ items: [], totalCount: 0, page: 1, pageSize: 100 })
    mount()
    await openHalf()
    const projection = buildAssessmentControlMapProjection({
      organizationId: session.targetOrganizationId,
      assessmentId: execution.assessmentId,
      execution,
    })
    expect(projection.families).toHaveLength(14)
    expect(projection.controls).toHaveLength(110)

    const familyIds = new Set(
      projection.families.map(item => item.assessmentFrameworkNodeId),
    )
    expect(familyIds.size).toBe(14)

    const renderedIds = Array.from(
      halfCanvas().querySelectorAll<SVGGElement>('[data-node-kind="control"]'),
      item => item.dataset.nodeId,
    )
    expect(renderedIds).toHaveLength(110)
    expect(new Set(renderedIds).size).toBe(110)
    expect(renderedIds.sort()).toEqual(
      projection.controls.map(item => item.assessmentFrameworkNodeId).sort(),
    )

    const byFamily = new Map<string, Set<string>>()
    for (const item of projection.controls) {
      const familyId = item.familyAssessmentNodeId
      expect(familyIds.has(familyId)).toBe(true)

      const circle = node(item.assessmentFrameworkNodeId)
        .querySelector<SVGCircleElement>('[data-node-surface]')
      if (!circle) {
        throw new Error(`Missing Control surface: ${item.assessmentFrameworkNodeId}`)
      }

      const color = circle.getAttribute('fill')
      if (!color || !color.trim()) {
        throw new Error(`Missing Domain fill: ${item.assessmentFrameworkNodeId}`)
      }
      expect(color).not.toBe('none')
      expect(color).not.toBe('transparent')
      expect(color.startsWith('url(')).toBe(false)

      const colors = byFamily.get(familyId) ?? new Set<string>()
      colors.add(color)
      byFamily.set(familyId, colors)
    }
    expect([...byFamily.keys()].sort()).toEqual([...familyIds].sort())
    expect(byFamily.size).toBe(14)
    for (const colors of byFamily.values()) expect(colors.size).toBe(1)
    expect(new Set([...byFamily.values()].flatMap(colors => [...colors])).size).toBe(14)
    await expect.element(page.getByTestId('half-bubble-color-legend')).toHaveTextContent('Fill: Domain.')
  })
  it('keeps Domain colors stable while searching and switching Evidence mode', async () => {
    mount()
    await openHalf()
    const original = colorsByNode()
    await page.getByRole('textbox', { name: 'Search Control Map' }).fill('audit')
    expect(colorsByNode()).toEqual(original)
    await button('Both').click()
    expect(colorsByNode()).toEqual(original)
    expect(node('control-311').querySelector('circle[fill^="url("]')).not.toBeNull()
    expect(node('control-311').querySelector('[data-status-dot]')).not.toBeNull()
    await button('Evidence').click()
    expect(node('control-311').querySelector('[data-status-dot]')).toBeNull()
    expect(colorsByNode()).toEqual(original)
  })
  it('offers Assessment status fill without losing the pinned preview or Domain option', async () => {
    mount()
    await openHalf()
    await userEvent.click(node('control-311'))
    await loadedPreview('control-311')
    const preview = required('[data-preview-control-id]')
    const domainFill = surface('control-311').getAttribute('fill')
    const statusFill = node('control-311').querySelector('[data-status-dot]')!.getAttribute('fill')
    await button('Assessment status colors').click()
    expect(surface('control-311').getAttribute('fill')).toBe(statusFill)
    expect(required('[data-preview-control-id]')).toBe(preview)
    await button('Domain colors').click()
    expect(surface('control-311').getAttribute('fill')).toBe(domainFill)
    expect(selected).not.toHaveBeenCalled()
  })
  it('enlarges only visual content while keeping the pointer target and camera stationary', async () => {
    await page.viewport(1366, 768)
    execution = largeControlMapExecution()
    services.requests.mockResolvedValue({ items: [], totalCount: 0, page: 1, pageSize: 100 })
    mount()
    await openHalf()
    const hit = node('large-control-0').querySelector('[data-node-hit-target]')!
    const radius = hit.getAttribute('r')
    await userEvent.hover(node('large-control-0'))
    expect(hit.getAttribute('r')).toBe(radius)
    await expect.element(page.getByTestId('control-map-hover-lens')).toHaveAttribute('pointer-events', 'none')
    await assertStableFrames()
  })
  it('does not recenter a panned map when canonical projection objects refresh', async () => {
    await page.viewport(1280, 768)
    execution = largeControlMapExecution()
    services.requests.mockResolvedValue({ items: [], totalCount: 0, page: 1, pageSize: 100 })
    mount()
    await openHalf()
    await button('Zoom Control Map in').click()
    await button('Zoom Control Map in').click()
    await frames(4)
    const viewport = halfCanvas()
    const maxLeft = viewport.scrollWidth - viewport.clientWidth
    const maxTop = viewport.scrollHeight - viewport.clientHeight
    expect(maxLeft + maxTop).toBeGreaterThan(0)
    viewport.scrollTo({ left: Math.min(31, maxLeft), top: Math.min(19, maxTop), behavior: 'auto' })
    const before = [viewport.scrollLeft, viewport.scrollTop]
    execution = { ...execution, nodes: execution.nodes.map(n => ({ ...n })) }
    paint()
    await frames(5)
    expect([viewport.scrollLeft, viewport.scrollTop]).toEqual(before)
    await assertStableFrames()
  })
  it('settles viewport resizing and repeated hover without ResizeObserver loop errors', async () => {
    const errors: string[] = []
    const record = (event: ErrorEvent) => {
      if (event.message.includes('ResizeObserver')) errors.push(event.message)
    }
    window.addEventListener('error', record)
    try {
      execution = largeControlMapExecution()
      services.requests.mockResolvedValue({ items: [], totalCount: 0, page: 1, pageSize: 100 })
      mount()
      await openHalf()
      await page.viewport(1280, 800)
      await userEvent.hover(node('large-control-0'))
      await assertStableFrames()
      await page.viewport(1440, 900)
      await userEvent.hover(node('large-control-1'))
      await assertStableFrames()
      expect(errors).toEqual([])
    } finally {
      window.removeEventListener('error', record)
    }
  })
  it('retains a deliberate Half Bubble Families choice when closing and reopening the map', async () => {
    mount()
    await openHalf()
    await button(/^\d+\s+Families$/).click()
    await button('Close Control Map').click()
    await expect.element(dialog()).not.toBeInTheDocument()
    await button('Open Assessment Control Map').click()
    await expect.element(dialog()).toBeVisible()
    expect(document.querySelectorAll('[data-node-kind="control"]')).toHaveLength(0)
    expect(document.querySelectorAll('[data-node-kind="family"]')).toHaveLength(2)
  })
})


async function openDenseHalfBubble() {
  execution = largeControlMapExecution()
  services.requests.mockResolvedValue({ items: [], totalCount: 0, page: 1, pageSize: 100 })
  mount()
  await openHalf()
  await frames(6)
}
function diagramRect() {
  const rect = required<SVGSVGElement>(
    '[data-testid="assessment-control-map-half-bubble-canvas"] > svg',
  ).getBoundingClientRect()
  return [rect.x, rect.y, rect.width, rect.height].map(n => Math.round(n * 10) / 10)
}
function assertFullHalfBubbleExtent() {
  const viewport = halfCanvas()
  const svg = required<SVGSVGElement>(
    '[data-testid="assessment-control-map-half-bubble-canvas"] > svg',
  )
  const host = required<HTMLElement>('[data-testid="assessment-control-map-visualization-host"]')
  const footer = required<HTMLElement>('[data-map-footer]')
  const clip = viewport.getBoundingClientRect()
  const bounds = svg.getBoundingClientRect()
  expect(host.scrollHeight).toBeLessThanOrEqual(host.clientHeight + 1)
  expect(host.scrollTop).toBe(0)
  expect(viewport.scrollHeight).toBeLessThanOrEqual(viewport.clientHeight + 1)
  expect(viewport.scrollWidth).toBeLessThanOrEqual(viewport.clientWidth + 1)
  expect(bounds.left).toBeGreaterThanOrEqual(clip.left - 1)
  expect(bounds.top).toBeGreaterThanOrEqual(clip.top - 1)
  expect(bounds.right).toBeLessThanOrEqual(clip.right + 1)
  expect(bounds.bottom).toBeLessThanOrEqual(clip.bottom + 1)
  expect(clip.bottom).toBeLessThanOrEqual(footer.getBoundingClientRect().top)
  expect(clip.height).toBeGreaterThan(250)
  const ids = Array.from(viewport.querySelectorAll<SVGGElement>('[data-node-kind="control"]'),
    item => item.dataset.nodeId)
  expect(ids).toHaveLength(110)
  expect(new Set(ids).size).toBe(110)
}

describe('Step 239G.R3 viewport containment and visible Control sequence', () => {
  it('shows the entire 110-Control diagram at 1366x768 without modal scrolling', async () => {
    await page.viewport(1366, 768)
    await openDenseHalfBubble()
    assertFullHalfBubbleExtent()
  })
  it('shows the entire 110-Control diagram at 1440x900 without modal scrolling', async () => {
    await page.viewport(1440, 900)
    await openDenseHalfBubble()
    assertFullHalfBubbleExtent()
  })
  it('shows the entire 110-Control diagram at 1716x874 without modal scrolling', async () => {
    await page.viewport(1716, 874)
    await openDenseHalfBubble()
    assertFullHalfBubbleExtent()
  })
  it('shows the entire 110-Control diagram at 1920x1080 without modal scrolling', async () => {
    await page.viewport(1920, 1080)
    await openDenseHalfBubble()
    assertFullHalfBubbleExtent()
  })
  it('shows the entire 110-Control diagram at 1280x720 without modal scrolling', async () => {
    await page.viewport(1280, 720)
    await openDenseHalfBubble()
    assertFullHalfBubbleExtent()
  })
  it('keeps the complete map stationary while its requirement preview scrolls', async () => {
    await openDenseHalfBubble()
    await userEvent.click(node('large-control-0'))
    await loadedPreview('large-control-0')
    await frames(5)
    const before = diagramRect()
    const aside = required<HTMLElement>('aside[aria-label="Control and Objective preview"]')
    expect(aside.scrollHeight).toBeGreaterThan(aside.clientHeight)
    aside.scrollTop = 180
    await frames(3)
    expect(aside.scrollTop).toBeGreaterThan(0)
    expect(diagramRect()).toEqual(before)
    assertFullHalfBubbleExtent()
  })
  it('opens the Domain key without shifting or shrinking the graphic', async () => {
    await openDenseHalfBubble()
    const before = diagramRect()
    await button('Half Bubble Domains key').click()
    await expect.element(page.getByRole('group', { name: 'Half Bubble Domains', exact: true })).toBeVisible()
    await frames(4)
    expect(diagramRect()).toEqual(before)
    await userEvent.keyboard('{Escape}')
    await expect.element(dialog()).toBeVisible()
    assertFullHalfBubbleExtent()
  })
  it('keeps the full graphic visible when Half Bubble closes and reopens', async () => {
    await openDenseHalfBubble()
    await button('Close Control Map').click()
    await expect.element(dialog()).not.toBeInTheDocument()
    await button('Open Assessment Control Map').click()
    await expect.element(dialog()).toBeVisible()
    await frames(6)
    assertFullHalfBubbleExtent()
  })
  it('renders numeric Control sequence along each outer arc then continues inward', async () => {
    await openDenseHalfBubble()
    assertVisibleReadingOrder()
  })
  it('refits the full extent after resizing and preserves the pinned Control', async () => {
    await openDenseHalfBubble()
    await userEvent.click(node('large-control-0'))
    await loadedPreview('large-control-0')
    await page.viewport(1280, 720)
    await frames(8)
    assertFullHalfBubbleExtent()
    await page.viewport(1716, 874)
    await frames(8)
    assertFullHalfBubbleExtent()
    expect(required('[data-preview-pinned="true"]').getAttribute('data-preview-control-id')).toBe('large-control-0')
    expect(selected).not.toHaveBeenCalled()
  })
})


async function openAcceptanceHalfBubble() {
  execution = halfBubbleAcceptanceExecution()
  services.requests.mockResolvedValue({ items: [], totalCount: 0, page: 1, pageSize: 100 })
  mount()
  await openHalf()
  await frames(6)
}
function assertDockedPreview() {
  const canvas = halfCanvas().getBoundingClientRect()
  const panel = required<HTMLElement>('aside[aria-label="Control and Objective preview"]').getBoundingClientRect()
  expect(canvas.width).toBeGreaterThan(240)
  expect(panel.width).toBeGreaterThanOrEqual(250)
  expect(canvas.right).toBeLessThanOrEqual(panel.left)
  expect(Math.abs(canvas.top - panel.top)).toBeLessThan(16)
  expect(required('[data-testid="control-map-diagram-grid"]').getAttribute('data-preview-layout')).toBe('docked')
  const host = required<HTMLElement>('[data-testid="assessment-control-map-visualization-host"]')
  expect(host.scrollHeight).toBeLessThanOrEqual(host.clientHeight + 1)
  expect(halfCanvas().scrollWidth).toBeLessThanOrEqual(halfCanvas().clientWidth + 1)
  expect(halfCanvas().scrollHeight).toBeLessThanOrEqual(halfCanvas().clientHeight + 1)
}
function assertVisibleReadingOrder() {
  const p = buildAssessmentControlMapProjection({
    organizationId: session.targetOrganizationId, assessmentId: execution.assessmentId, execution,
  })
  const points = renderedHalfBubbleSeats()
  for (const family of p.families) {
    const members = p.controls.filter(c => c.familyAssessmentNodeId === family.assessmentFrameworkNodeId &&
      points.some(point => point.id === c.assessmentFrameworkNodeId))
    const visible = members.map(c => {
      const point = points.find(item => item.id === c.assessmentFrameworkNodeId)
      if (!point) throw new Error(`Missing rendered Control: ${c.code}`)
      return { code: c.shortCode, ...point }
    }).sort((a, b) => Math.abs(a.orbit - b.orbit) > .02 ? b.orbit - a.orbit : a.x - b.x)
    expect(visible.map(c => c.code)).toEqual(
      members.map(c => c.shortCode).sort((a, b) => a.localeCompare(b, 'en', { numeric: true })),
    )
  }
}

describe('Step 239G.R4 legible sequence, outside brackets and split workspace', () => {
  it('contains every digit of asymmetric long Control identifiers inside its actual SVG bubble', async () => {
    await openAcceptanceHalfBubble()
    const p = buildAssessmentControlMapProjection({ organizationId: session.targetOrganizationId, assessmentId: execution.assessmentId, execution })
    for (const control of p.controls) {
      const text = node(control.assessmentFrameworkNodeId).querySelector<SVGTextElement>('[data-bubble-label]')!
      const circle = node(control.assessmentFrameworkNodeId).querySelector<SVGCircleElement>('[data-node-surface]')!
      expect(text.textContent).toBe(control.shortCode)
      const box = text.getBBox()
      const radius = circle.r.baseVal.value
      for (const x of [box.x, box.x + box.width]) for (const y of [box.y, box.y + box.height])
        expect(Math.hypot(x, y)).toBeLessThan(radius - 1)
    }
  })
  it('shows numbers sequentially along each outer arc then inward in every realistic Domain', async () => {
    await openAcceptanceHalfBubble()
    assertVisibleReadingOrder()
  })
  it('keeps the complete exterior Domain paths clear of all Control circles', async () => {
    await openAcceptanceHalfBubble()
    const circles = Array.from(halfCanvas().querySelectorAll<SVGCircleElement>('[data-node-kind="control"] [data-node-surface]'), circle => {
      const r = circle.getBoundingClientRect()
      return { x: r.x + r.width / 2, y: r.y + r.height / 2, radius: r.width / 2 }
    })
    for (const path of halfCanvas().querySelectorAll<SVGPathElement>('[data-domain-arc] path')) {
      const matrix = path.getScreenCTM()!
      for (let index = 0; index <= 40; index++) {
        const sample = path.getPointAtLength(path.getTotalLength() * index / 40).matrixTransform(matrix)
        for (const c of circles) expect(Math.hypot(sample.x - c.x, sample.y - c.y)).toBeGreaterThan(c.radius + 2)
      }
    }
  })
  it('keeps Domain labels outside Control text and outside every bubble', async () => {
    await openAcceptanceHalfBubble()
    const labels = Array.from(halfCanvas().querySelectorAll<SVGTextElement>('[data-domain-label]'), t => t.getBoundingClientRect())
    const circles = Array.from(halfCanvas().querySelectorAll<SVGCircleElement>('[data-node-kind="control"] [data-node-surface]'), c => c.getBoundingClientRect())
    for (const label of labels) for (const circle of circles)
      expect(label.right <= circle.left || label.left >= circle.right || label.bottom <= circle.top || label.top >= circle.bottom).toBe(true)
    for (let index = 0; index < labels.length; index++) for (const b of labels.slice(index + 1)) {
      const a = labels[index]!
      expect(a.right <= b.left || a.left >= b.right || a.bottom <= b.top || a.top >= b.bottom).toBe(true)
    }
  })
  it('focuses and enlarges a clicked outside Domain instead of keeping gray outer Controls', async () => {
    await openAcceptanceHalfBubble()
    const before = node('acceptance-control-0').querySelector('[data-node-surface]')!.getBoundingClientRect().width
    await userEvent.click(required<SVGGElement>('[data-domain-arc="acceptance-family-0"] [data-domain-label-target]'))
    await frames(6)
    expect(halfCanvas().querySelectorAll('[data-node-kind="control"]')).toHaveLength(22)
    expect(halfCanvas().querySelectorAll('[data-domain-arc]')).toHaveLength(1)
    expect(node('acceptance-control-0').querySelector('[data-node-surface]')!.getBoundingClientRect().width).toBeGreaterThan(before)
    expect(halfCanvas().querySelectorAll('[data-muted="true"]')).toHaveLength(0)
    assertVisibleReadingOrder()
    expect(selected).not.toHaveBeenCalled()
  })
  it('focuses a filtered Domain and clears a preview from the previous Domain', async () => {
    await openAcceptanceHalfBubble()
    await userEvent.click(node('acceptance-control-0'))
    await loadedPreview('acceptance-control-0')
    await button(/^Filters/).click()
    await page.getByRole('combobox', { name: 'Family', exact: true }).click()
    await page.getByRole('option', { name: 'D13 Geometry Domain 13', exact: true }).click()
    await userEvent.keyboard('{Escape}')
    await expect.poll(() => halfCanvas().querySelectorAll('[data-node-kind="control"]').length).toBe(16)
    expect(halfCanvas().querySelector('[data-node-id="acceptance-control-0"]')).toBeNull()
    expect(document.querySelector('[data-preview-control-id="acceptance-control-0"]')).toBeNull()
    assertVisibleReadingOrder()
  })
  it('docks the preview beside a focused left diagram at an 870px split window', async () => {
    await page.viewport(870, 942)
    await openAcceptanceHalfBubble()
    await userEvent.click(node('acceptance-control-0'))
    await loadedPreview('acceptance-control-0')
    await frames(6)
    assertDockedPreview()
    expect(halfCanvas().querySelectorAll('[data-node-kind="control"]')).toHaveLength(22)
    expect(document.body.textContent).not.toContain('Hide Control preview')
  })
  it('keeps the selected Domain and right preview side by side at 1024x768', async () => {
    await page.viewport(1024, 768)
    await openAcceptanceHalfBubble()
    await chooseDomain('D1', 'Geometry Domain 1')
    await userEvent.click(node('acceptance-control-0'))
    await loadedPreview('acceptance-control-0')
    await frames(6)
    assertDockedPreview()
    assertVisibleReadingOrder()
  })
  it('retains the real diagram rather than a drawer or mobile fallback at 768px', async () => {
    await page.viewport(768, 900)
    await openAcceptanceHalfBubble()
    await userEvent.click(node('acceptance-control-0'))
    await loadedPreview('acceptance-control-0')
    await frames(6)
    assertDockedPreview()
    expect(document.querySelector('[aria-label="Assessment hierarchy for small screens"]')).toBeNull()
  })
  it('focuses the selected Domain on resize without remounting its preview or navigating', async () => {
    await openAcceptanceHalfBubble()
    await userEvent.click(node('acceptance-control-0'))
    await loadedPreview('acceptance-control-0')
    const preview = required('[data-preview-control-id]')
    await page.viewport(870, 942)
    await frames(8)
    assertDockedPreview()
    expect(required('[data-preview-control-id]')).toBe(preview)
    expect(halfCanvas().querySelectorAll('[data-node-kind="control"]')).toHaveLength(22)
    await page.viewport(1440, 900)
    await frames(8)
    expect(halfCanvas().querySelectorAll('[data-node-kind="control"]')).toHaveLength(110)
    expect(required('[data-preview-control-id]')).toBe(preview)
    expect(selected).not.toHaveBeenCalled()
  })
  it('discards an unrelated pinned preview when another Domain is explicitly chosen', async () => {
    await openAcceptanceHalfBubble()
    await userEvent.click(node('acceptance-control-0'))
    await loadedPreview('acceptance-control-0')
    await chooseDomain('D13', 'Geometry Domain 13')
    await expect.poll(() => halfCanvas().querySelectorAll('[data-node-kind="control"]').length).toBe(16)
    expect(document.querySelector('[data-preview-control-id="acceptance-control-0"]')).toBeNull()
    expect(halfCanvas().querySelector('[data-node-id="acceptance-control-0"]')).toBeNull()
    expect(selected).not.toHaveBeenCalled()
  })
  it('lets All Controls leave compact auto-focus and restore the complete semicircle', async () => {
    await page.viewport(870, 942)
    await openAcceptanceHalfBubble()
    await userEvent.click(node('acceptance-control-0'))
    await loadedPreview('acceptance-control-0')
    await expect.poll(() => halfCanvas().querySelectorAll('[data-node-kind="control"]').length).toBe(22)
    await button('All Controls').click()
    await expect.poll(() => halfCanvas().querySelectorAll('[data-node-kind="control"]').length).toBe(110)
    expect(document.querySelector('[data-preview-pinned="true"]')).toBeNull()
    expect(selected).not.toHaveBeenCalled()
  })
})

/** Validate the emitted SVG, not just a helper result or a printed installer marker. */
function assertSingleLineControl(id: string, expectedCode: string) {
  const group = node(id)
  const text = group.querySelector<SVGTextElement>('[data-bubble-label]')
  const circle = group.querySelector<SVGCircleElement>('[data-node-surface]')
  if (!text || !circle) throw new Error(`Missing rendered Control label or surface: ${id}`)
  expect(text.getAttribute('data-label-policy')).toBe('single-line')
  expect(text.textContent).toBe(expectedCode)
  expect(text.querySelectorAll('tspan')).toHaveLength(1)
  const box = text.getBBox()
  for (const x of [box.x, box.x + box.width]) for (const y of [box.y, box.y + box.height])
    expect(Math.hypot(x, y)).toBeLessThan(circle.r.baseVal.value - 1)
}

describe('Step 239G.R5.R1 real packing and single-line labels', () => {
  it('renders every asymmetric Control identifier on a single contained baseline', async () => {
    await openAcceptanceHalfBubble()
    await document.fonts.ready
    await frames(4)
    const p = buildAssessmentControlMapProjection({
      organizationId: session.targetOrganizationId, assessmentId: execution.assessmentId, execution,
    })
    expect(halfCanvas().querySelectorAll('[data-node-kind="control"]')).toHaveLength(110)
    for (const control of p.controls) assertSingleLineControl(control.assessmentFrameworkNodeId, control.shortCode)
  })
  it('keeps 3.1.20 on one line in both its base bubble and the hover lens', async () => {
    await openAcceptanceHalfBubble()
    await userEvent.hover(node('acceptance-control-19'))
    await frames(14)
    assertSingleLineControl('acceptance-control-19', '3.1.20')
    const text = required<SVGTextElement>(
      '[data-testid="control-map-hover-lens"] [data-bubble-label]',
    )
    expect(text.textContent).toBe('3.1.20')
    expect(text.querySelectorAll('tspan')).toHaveLength(1)
    expect(text.getAttribute('data-label-policy')).toBe('single-line')
    expect(selected).not.toHaveBeenCalled()
  })
  it('uses equal circles and complete symmetric semicircular rows in the live SVG', async () => {
    await openAcceptanceHalfBubble()
    assertSymmetricHalfBubble(110)
    assertFullHalfBubbleExtent()
  })
  it('preserves focused Domain numeric order and single-line labels after outside selection', async () => {
    await openAcceptanceHalfBubble()
    await userEvent.click(required<SVGGElement>('[data-domain-arc="acceptance-family-0"] [data-domain-label-target]'))
    await frames(6)
    expect(halfCanvas().querySelectorAll('[data-node-kind="control"]')).toHaveLength(22)
    assertSingleLineControl('acceptance-control-19', '3.1.20')
    assertVisibleReadingOrder()
    expect(halfCanvas().querySelectorAll('[data-domain-arc]')).toHaveLength(1)
  })
  it('retains the docked split-window preview while the selected identifier stays on one line', async () => {
    await page.viewport(870, 942)
    await openAcceptanceHalfBubble()
    await userEvent.click(node('acceptance-control-19'))
    await loadedPreview('acceptance-control-19')
    await frames(6)
    assertDockedPreview()
    assertSingleLineControl('acceptance-control-19', '3.1.20')
    expect(halfCanvas().querySelectorAll('[data-node-kind="control"]')).toHaveLength(22)
    expect(selected).not.toHaveBeenCalled()
    expect(guard).not.toHaveBeenCalled()
  })
  it('keeps packed seats stationary while hovering and changing Assessment color encoding', async () => {
    await openAcceptanceHalfBubble()
    const before = geometry()
    const viewport = halfCanvas()
    const scroll = { left: viewport.scrollLeft, top: viewport.scrollTop }
    await userEvent.hover(node('acceptance-control-19'))
    await frames(10)
    await button('Assessment status colors').click()
    await frames(6)
    expect(geometry()).toEqual(before)
    expect({ left: viewport.scrollLeft, top: viewport.scrollTop }).toEqual(scroll)
    assertSingleLineControl('acceptance-control-19', '3.1.20')
    assertFullHalfBubbleExtent()
  })
})

/** Read actual base-circle coordinates; hover lenses are deliberately excluded. */
function renderedHalfBubbleSeats() {
  const viewport = halfCanvas()
  const hub = viewport.querySelector<SVGGElement>('[data-node-kind="framework"]') ??
    viewport.querySelector<SVGGElement>('[data-node-kind="family"]')
  const center = hub?.getScreenCTM()
  const svg = viewport.querySelector<SVGSVGElement>(':scope > svg')
  const matrix = svg?.getScreenCTM()
  if (!center || !matrix) throw new Error('Missing rendered diagram coordinate system')
  const scale = Math.hypot(matrix.a, matrix.b)
  if (!(scale > 0)) throw new Error('Diagram has no visible scale')
  return Array.from(viewport.querySelectorAll<SVGGElement>('[data-node-kind="control"]'), group => {
    const transform = group.getScreenCTM()
    const circle = group.querySelector<SVGCircleElement>('[data-node-surface]')
    if (!transform || !circle) throw new Error('Missing Control geometry')
    const x = (transform.e - center.e) / scale
    const y = (transform.f - center.f) / scale
    return { id: group.dataset.nodeId, x, y, orbit: Math.hypot(x, y), radius: circle.r.baseVal.value }
  })
}
function assertSymmetricHalfBubble(expectedCount: number) {
  const points = renderedHalfBubbleSeats()
  expect(points).toHaveLength(expectedCount)
  expect(new Set(points.map(p => p.id)).size).toBe(expectedCount)
  for (const point of points) {
    expect(Number.isFinite(point.x) && Number.isFinite(point.y) && Number.isFinite(point.orbit)).toBe(true)
  }
  expect(new Set(points.map(p => p.radius))).toEqual(new Set([40]))
  // Chromium's computed SVG transforms contain subpixel round-off. Decimal
  // buckets can split a single radius across .xxx495/.xxx496 and invent holes.
  // Cluster nearby measured radii; retain the original .02 geometry assertions.
  const rings: Array<typeof points> = []
  for (const point of [...points].sort((a, b) => a.orbit - b.orbit)) {
    const row = rings.at(-1)
    if (row && Math.abs(point.orbit - row[0]!.orbit) < .002) row.push(point)
    else rings.push([point])
  }
  const radii: number[] = []
  for (const row of rings.values()) {
    row.sort((a, b) => a.x - b.x)
    const orbit = row[0]!.orbit
    radii.push(orbit)
    if (row.length === 1) {
      expect(Math.abs(row[0]!.x)).toBeLessThan(.02)
      continue
    }
    for (let index = 0; index < row.length; index++) {
      const point = row[index]!
      const mirror = row[row.length - 1 - index]!
      const angle = Math.PI * (1 - index / (row.length - 1))
      expect(Math.abs(point.x + mirror.x)).toBeLessThan(.02)
      expect(Math.abs(point.y - mirror.y)).toBeLessThan(.02)
      expect(Math.abs(point.x - orbit * Math.cos(angle))).toBeLessThan(.02)
      expect(Math.abs(point.y + orbit * Math.sin(angle))).toBeLessThan(.02)
    }
  }
  radii.sort((a, b) => a - b)
  if (radii.length > 1) {
    const step = radii[1]! - radii[0]!
    expect(step).toBeGreaterThanOrEqual(91.98)
    for (let index = 1; index < radii.length; index++)
      expect(Math.abs(radii[index]! - radii[index - 1]! - step)).toBeLessThan(.02)
  }
  for (let i = 0; i < points.length; i++) for (const b of points.slice(i + 1)) {
    const a = points[i]!
    expect(Math.hypot(a.x - b.x, a.y - b.y)).toBeGreaterThanOrEqual(91.98)
  }
  expect(selected).not.toHaveBeenCalled()
}

describe('Step 239G.R6 complete mirror-symmetric semicircles', () => {
  it('renders a mirror partner for every base Control at 110-Control scale', async () => {
    await openAcceptanceHalfBubble()
    await frames(6)
    assertSymmetricHalfBubble(110)
    assertVisibleReadingOrder()
    assertFullHalfBubbleExtent()
  })
  it('keeps the exterior row on one complete circular boundary at laptop size', async () => {
    await page.viewport(1366, 768)
    await openAcceptanceHalfBubble()
    assertSymmetricHalfBubble(110)
    const points = renderedHalfBubbleSeats()
    const outer = Math.max(...points.map(p => p.orbit))
    const rim = points.filter(p => Math.abs(p.orbit - outer) < .02).sort((a, b) => a.x - b.x)
    expect(rim.length).toBeGreaterThan(10)
    expect(Math.abs(rim[0]!.x + outer)).toBeLessThan(.02)
    expect(Math.abs(rim.at(-1)!.x - outer)).toBeLessThan(.02)
    expect(Math.abs(rim[0]!.y)).toBeLessThan(.02)
    expect(Math.abs(rim.at(-1)!.y)).toBeLessThan(.02)
    assertFullHalfBubbleExtent()
  })
  it('retains exact mirror symmetry for an odd 111-Control hierarchy', async () => {
    execution = halfBubbleAcceptanceExecution()
    const original = execution.nodes.find(n => n.assessmentFrameworkNodeId === 'acceptance-control-0')
    const objective = execution.nodes.find(n => n.parentAssessmentNodeId === 'acceptance-control-0')
    if (!original || !objective) throw new Error('Missing acceptance fixture nodes')
    const id = 'symmetry-extra-control'
    execution.nodes.push({
      ...original, assessmentFrameworkNodeId: id, frameworkNodeId: `framework:${id}`,
      logicalNodeId: `logical:${id}`, nodeKey: '3.1.23', code: '3.1.23', sortOrder: 23,
    }, {
      ...objective, assessmentFrameworkNodeId: `${id}-objective-a`, parentAssessmentNodeId: id,
      frameworkNodeId: `framework:${id}-a`, logicalNodeId: `logical:${id}-a`, nodeKey: '3.1.23[a]', code: '3.1.23[a]',
    })
    services.requests.mockResolvedValue({ items: [], totalCount: 0, page: 1, pageSize: 100 })
    mount()
    await openHalf()
    await frames(6)
    assertSymmetricHalfBubble(111)
    assertVisibleReadingOrder()
  })
  it('fully populates every focused Domain arc without outside context or a missing edge', async () => {
    await openAcceptanceHalfBubble()
    await userEvent.click(required<SVGGElement>('[data-domain-arc="acceptance-family-0"] [data-domain-label-target]'))
    await frames(6)
    assertSymmetricHalfBubble(22)
    assertVisibleReadingOrder()
    assertSingleLineControl('acceptance-control-19', '3.1.20')
    expect(halfCanvas().querySelectorAll('[data-domain-arc]')).toHaveLength(1)
  })
  it('preserves symmetric complete rows for the 16-Control Domain filter', async () => {
    await openAcceptanceHalfBubble()
    await button(/^Filters/).click()
    await page.getByRole('combobox', { name: 'Family', exact: true }).click()
    await page.getByRole('option', { name: 'D13 Geometry Domain 13', exact: true }).click()
    await userEvent.keyboard('{Escape}')
    await expect.poll(() => halfCanvas().querySelectorAll('[data-node-kind="control"]').length).toBe(16)
    await frames(6)
    assertSymmetricHalfBubble(16)
    assertVisibleReadingOrder()
    expect(halfCanvas().querySelectorAll('[data-domain-arc]')).toHaveLength(1)
  })
  it('fits symmetric focused rows beside the pinned preview in an 870px window', async () => {
    await page.viewport(870, 942)
    await openAcceptanceHalfBubble()
    await userEvent.click(node('acceptance-control-19'))
    await loadedPreview('acceptance-control-19')
    await frames(6)
    assertDockedPreview()
    assertSymmetricHalfBubble(22)
    assertSingleLineControl('acceptance-control-19', '3.1.20')
    expect(guard).not.toHaveBeenCalled()
  })
  it('retains the same symmetric base seats across hover, selection and reopening', async () => {
    await openAcceptanceHalfBubble()
    const before = geometry()
    await userEvent.hover(node('acceptance-control-19'))
    await userEvent.click(node('acceptance-control-19'))
    await loadedPreview('acceptance-control-19')
    await frames(6)
    assertSymmetricHalfBubble(110)
    expect(geometry()).toEqual(before)
    await button('Close Control Map').click()
    await expect.element(dialog()).not.toBeInTheDocument()
    await button('Open Assessment Control Map').click()
    await expect.element(dialog()).toBeVisible()
    await frames(6)
    assertSymmetricHalfBubble(110)
    expect(geometry()).toEqual(before)
  })
  it('preserves full circular boundaries and the docked preview when resized', async () => {
    await openAcceptanceHalfBubble()
    await userEvent.click(node('acceptance-control-19'))
    await loadedPreview('acceptance-control-19')
    const preview = required('[data-preview-control-id]')
    await page.viewport(1024, 768)
    await frames(8)
    assertDockedPreview()
    assertSymmetricHalfBubble(22)
    expect(required('[data-preview-control-id]')).toBe(preview)
    await page.viewport(1716, 874)
    await frames(8)
    assertSymmetricHalfBubble(110)
    assertFullHalfBubbleExtent()
    assertSingleLineControl('acceptance-control-19', '3.1.20')
  })
})
