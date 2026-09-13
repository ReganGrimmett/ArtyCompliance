import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { page, userEvent } from 'vitest/browser'
import { useLayoutEffect } from 'react'
import { flushSync } from 'react-dom'
import { createRoot, type Root } from 'react-dom/client'
import { createTheme, ThemeProvider } from '@mui/material'

import { artyPermissions } from '../../src/auth/permissions'
import { largeControlMapExecution }
  from '../../src/features/assessments/controlMap/assessmentControlMapScaleFixtures'
import AssessmentControlMapWorkspaceBoundary
  from '../../src/features/assessments/controlMap/AssessmentControlMapWorkspaceBoundary'
import { useAssessmentControlMapBridge }
  from '../../src/features/assessments/controlMap/AssessmentControlMapBridgeContext'
import {
  assessmentControlMapRequirementsUrl,
  assessmentControlMapSelection,
  canLeaveAssessmentObjectiveForControlMap,
} from '../../src/features/assessments/controlMap/assessmentControlMapNavigation'
import {
  testExecution,
  testProjection,
} from '../../src/features/assessments/controlMap/assessmentControlMapTestFixtures'
import type { AssessmentRequirementSelection }
  from '../../src/features/assessments/requirements/models/assessmentRequirementsExperienceModel'
import type {
  ArtifactEvidenceRequestListResult,
  ArtifactEvidenceRequestRecord,
} from '../../src/services/api/artifactEvidenceRequests'

/*
 * Render the production map components and navigation bridge.
 * Mock only the surrounding identity/workspace inputs and API boundaries.
 * The registered Requirements port and save guard are controlled fixtures,
 * not substitutes for a live Objective persistence acceptance test.
 */
const services = vi.hoisted(() => ({
  session: vi.fn(),
  workspace: vi.fn(),
  requests: vi.fn(),
  configuration: vi.fn(),
  statements: vi.fn(),
}))

vi.mock('../../src/auth/ArtySessionContext', () => ({
  useArtySession: services.session,
}))
vi.mock(
  '../../src/features/assessments/components/workspace/useAssessmentWorkspace',
  () => ({ useAssessmentWorkspace: services.workspace }),
)
vi.mock('../../src/services/api/artifactEvidenceRequests', () => ({
  listArtifactEvidenceRequests: services.requests,
}))
vi.mock('../../src/services/api/assessmentConfiguration', () => ({
  getAssessmentConfiguration: services.configuration,
}))
vi.mock('../../src/services/api/assessmentObjective', () => ({
  getAssessmentObjectiveOperationalWorkspace: services.statements,
}))

const theme = createTheme()
const selectRequirement = vi.fn<(next: AssessmentRequirementSelection) => void>()
const openSection = vi.fn()
const leaveGuard = vi.fn<() => Promise<boolean>>()

type Readiness = Parameters<typeof canLeaveAssessmentObjectiveForControlMap>[0]

let root: Root | null = null
let host: HTMLDivElement | null = null
let execution = testExecution()
let selection: AssessmentRequirementSelection
let readiness: Readiness
let section: 'overview' | 'requirements'
let sessionContext: {
  targetOrganizationId: string
  actorOrganizationId: string
  permissions: string[]
}
let permissionContext: {
  canViewWorkspace: boolean
  canEditWorkspace: boolean
  allowedSections: string[]
}
let renderOptions = { port: true, guard: true }
let childMounts = 0
let childUnmounts = 0
let originalUrl = ''
let originalHistoryState: unknown
let originalBodyOverflow = ''
let originalBodyPaddingRight = ''
let cleanupPromises: Array<() => void> = []

function required<T extends Element>(selector: string): T {
  const element = document.querySelector<T>(selector)
  if (!element) throw new Error(`Expected rendered element: ${selector}`)
  return element
}

function node(id: string) {
  return required<SVGGElement>(
    `[data-testid="assessment-control-map-orbital-canvas"] [data-node-id="${id}"]`,
  )
}

function preview() {
  return required<HTMLElement>('aside[aria-label="Control and Objective preview"]')
}

function button(name: string | RegExp) {
  return page.getByRole('button', { name, exact: typeof name === 'string' })
}

function mapDialog() {
  return page.getByRole('dialog', { name: 'Control Map', exact: true })
}

function canvas() {
  return required<HTMLDivElement>(
    '[data-testid="assessment-control-map-orbital-canvas"]',
  )
}

function canvasSvg() {
  return required<SVGSVGElement>(
    '[data-testid="assessment-control-map-orbital-canvas"] > svg',
  )
}

function baseFill(id: string) {
  const circle = Array.from(node(id).querySelectorAll('circle')).find(item => {
    const fill = item.getAttribute('fill')
    return fill !== null && fill !== 'none' && !fill.startsWith('url(')
  })
  if (!circle) throw new Error(`Missing status circle for ${id}`)
  return circle.getAttribute('fill')
}

function positions() {
  return Object.fromEntries(
    Array.from(
      document.querySelectorAll<SVGGElement>(
        '[data-testid="assessment-control-map-orbital-canvas"] [data-node-id]',
      ),
    ).map(item => [item.dataset.nodeId, item.style.transform]),
  )
}

function deferred<T>(cleanupValue: T) {
  let resolve!: (value: T) => void
  const promise = new Promise<T>(complete => { resolve = complete })
  cleanupPromises.push(() => resolve(cleanupValue))
  return { promise, resolve }
}

function nextFrame() {
  return new Promise<void>(resolve => {
    requestAnimationFrame(() => resolve())
  })
}

function request(
  overrides: Partial<ArtifactEvidenceRequestRecord> = {},
): ArtifactEvidenceRequestRecord {
  return {
    id: 'request-1',
    requestNumber: 'ER-1',
    assessmentId: 'assessment-1',
    targetOrganizationId: 'org-1',
    title: 'Fixture request',
    evidenceNeeded: 'Fixture evidence',
    status: 'Under Review',
    priority: 'Normal',
    requirementNodeId: 'control-311',
    concurrencyToken: 'request-token',
    resolvedAtUtc: null,
    ...overrides,
  }
}

function requestPage(
  items: ArtifactEvidenceRequestRecord[] = [request()],
): ArtifactEvidenceRequestListResult {
  return { items, totalCount: items.length, page: 1, pageSize: 100 }
}

function statementResponse(id: string) {
  const objective = execution.nodes.find(item => item.assessmentFrameworkNodeId === id)
  if (!objective) throw new Error(`Unknown statement fixture ${id}`)
  const control = execution.nodes.find(item => item.assessmentFrameworkNodeId === objective.parentAssessmentNodeId)
  return {
    assessmentId: execution.assessmentId,
    assessmentFrameworkNodeId: id,
    objectiveCode: objective.code,
    controlCode: control?.code ?? null,
    capabilities: { canView: true },
    objectiveStatement: `Full canonical Objective ${objective.code} statement.\nThis is not the display title.`,
    controlStatement: `Full canonical Control ${control?.code} requirement.\nPreserve this second paragraph.`,
  }
}

export function Underlay() {
  useLayoutEffect(() => {
    childMounts++
    return () => { childUnmounts++ }
  }, [])

  return (
    <div data-testid="orbital-underlay">
      <input aria-label="Fixture Objective draft" defaultValue="Original draft" />
      <div
        data-testid="fixture-workspace-scroll"
        style={{ height: 60, overflowY: 'auto' }}
      >
        <div style={{ height: 240 }}>Underlying workspace scroll fixture</div>
      </div>
    </div>
  )
}

export function RequirementsPort({ registerGuard }: { registerGuard: boolean }) {
  const bridge = useAssessmentControlMapBridge()

  useLayoutEffect(
    () => bridge?.registerRequirements({
      read: () => selection,
      select: selectRequirement,
    }),
    [bridge],
  )

  useLayoutEffect(() => {
    if (!registerGuard) return
    return bridge?.registerLeaveGuard('objective-a', leaveGuard)
  }, [bridge, registerGuard])

  return null
}

function paint() {
  flushSync(() => {
    root?.render(
      <ThemeProvider theme={theme}>
        <AssessmentControlMapWorkspaceBoundary>
          <Underlay />
          {renderOptions.port
            ? <RequirementsPort registerGuard={renderOptions.guard} />
            : null}
        </AssessmentControlMapWorkspaceBoundary>
      </ThemeProvider>,
    )
  })
}

function mount(options: {
  nodeId?: string | null
  port?: boolean
  guard?: boolean
} = {}) {
  selection = assessmentControlMapSelection(
    testProjection(),
    options.nodeId ?? null,
  )
  renderOptions = {
    port: options.port ?? true,
    guard: options.guard ?? true,
  }
  section = renderOptions.port ? 'requirements' : 'overview'
  host = document.createElement('div')
  document.body.appendChild(host)
  root = createRoot(host)
  paint()
}

async function openMap(waitForEvidence = true) {
  await button('Open Assessment Control Map').click()
  await expect.element(mapDialog()).toBeVisible()
  if (waitForEvidence) {
    await expect.element(button('Both')).toBeEnabled()
  }
}

async function closeMap() {
  await button('Close Control Map').click()
  await expect.element(mapDialog()).not.toBeInTheDocument()
}

beforeEach(async () => {
  vi.resetAllMocks()
  await page.viewport(1440, 900)

  originalUrl = window.location.href
  originalHistoryState = window.history.state
  originalBodyOverflow = document.body.style.overflow
  originalBodyPaddingRight = document.body.style.paddingRight
  cleanupPromises = []
  childMounts = 0
  childUnmounts = 0
  execution = testExecution()
  selection = { domainId: null, controlId: null, objectiveId: null }
  section = 'requirements'
  sessionContext = {
    targetOrganizationId: 'org-1',
    actorOrganizationId: 'provider-1',
    permissions: [artyPermissions.assessmentView],
  }
  permissionContext = {
    canViewWorkspace: true,
    canEditWorkspace: false,
    allowedSections: ['requirements'],
  }
  readiness = {
    loaded: true,
    pendingMutations: 0,
    mutationFailed: false,
    conflictFailed: false,
    narrativeDirty: false,
    recoveryConflict: false,
    providerNotesSettled: true,
  }

  const url = new URL(originalUrl)
  for (const key of ['reqDomain', 'reqControl', 'reqObjective']) {
    url.searchParams.delete(key)
  }
  window.history.replaceState(originalHistoryState, '', url)

  leaveGuard.mockImplementation(() =>
    Promise.resolve(canLeaveAssessmentObjectiveForControlMap(readiness)),
  )
  selectRequirement.mockImplementation(next => {
    selection = { ...next }
    window.history.pushState(
      window.history.state,
      '',
      assessmentControlMapRequirementsUrl(window.location.href, next),
    )
  })
  services.session.mockImplementation(() => ({ context: sessionContext }))
  services.workspace.mockImplementation(() => ({
    organizationId: 'org-1',
    assessmentId: 'assessment-1',
    execution,
    workspace: { assessmentId: 'assessment-1' },
    permissionContext,
    section,
    openSection,
  }))
  services.requests.mockResolvedValue(requestPage())
  services.statements.mockImplementation(async (_org: string, _assessment: string, id: string) => statementResponse(id))
  services.configuration.mockResolvedValue({
    organizationId: 'org-1',
    assessmentId: 'assessment-1',
    assessors: [{ userId: 'assessor-1', displayName: 'Fixture Assessor' }],
  })
})

afterEach(async () => {
  flushSync(() => root?.unmount())
  root = null
  for (const settle of cleanupPromises) settle()
  await Promise.resolve()
  host?.remove()
  host = null
  window.history.replaceState(originalHistoryState, '', originalUrl)
  document.body.style.overflow = originalBodyOverflow
  document.body.style.paddingRight = originalBodyPaddingRight
  vi.restoreAllMocks()
  await page.viewport(1440, 900)
})

describe('Assessment Control Map real Chromium runtime', () => {
  it('opens the pinned map and preserves the mounted draft, URL, scroll and focus on close', async () => {
    mount()
    const draft = required<HTMLInputElement>('[aria-label="Fixture Objective draft"]')
    await userEvent.fill(draft, 'Unsaved fixture narrative')
    const scroll = required<HTMLDivElement>('[data-testid="fixture-workspace-scroll"]')
    scroll.scrollTop = 45
    const beforeUrl = window.location.href
    const launcher = required<HTMLButtonElement>(
      '[aria-label="Open Assessment Control Map"]',
    )

    await openMap()
    await expect.element(
      page.getByText('Test Framework · L2 · Rev 2', { exact: true }),
    ).toBeVisible()
    expect(node('framework').textContent).toContain('Test Framework')
    expect(window.location.href).toBe(beforeUrl)
    expect(childMounts).toBe(1)
    expect(childUnmounts).toBe(0)

    await closeMap()
    expect(required('[aria-label="Fixture Objective draft"]')).toBe(draft)
    expect(draft.value).toBe('Unsaved fixture narrative')
    expect(scroll.scrollTop).toBe(45)
    expect(window.location.href).toBe(beforeUrl)
    await expect.poll(() => document.activeElement).toBe(launcher)
  })

  it("focuses a Family with only its Controls and restores the Domain overview", async () => {

    mount()
    await openMap()
    const original = positions()
    expect(document.querySelectorAll('[data-node-kind="control"]')).toHaveLength(0)
    await userEvent.click(node('family-ac'))
    await expect.poll(() => document.querySelectorAll('[data-node-kind="control"]').length).toBe(1)
    expect(node('control-311')).toBeInTheDocument()
    expect(document.querySelector('[data-node-id="family-au"]')).toBeNull()
    expect(document.querySelector('[data-node-id="control-331"]')).toBeNull()
    await button(/Families$/).click()
    await expect.poll(() => document.querySelectorAll('[data-node-kind="control"]').length).toBe(0)
    expect(positions()).toEqual(original)
    expect(node('framework')).toBeInTheDocument()
    expect(selectRequirement).not.toHaveBeenCalled()
  })

  it('provides equivalent hover and keyboard previews and Enter selects before explicit navigation', async () => {

    mount()
    await openMap()
    await chooseDomain('family-ac')
    await userEvent.hover(node('control-311'))
    await expect.poll(() => preview().textContent).toContain('Identify authorized users')
    const hoverControl = required<HTMLElement>('[data-preview-control-id]').dataset.previewControlId
    await chooseDomain('family-au')
    node('control-331').focus()
    await expect.poll(() => preview().textContent).toContain('Create audit records')
    await chooseDomain('family-ac')
    node('control-311').focus()
    await expect.poll(() =>
      required<HTMLElement>('[data-preview-control-id]').dataset.previewControlId).toBe(hoverControl)
    expect(preview().textContent).toContain('Identify authorized users')
    await userEvent.keyboard('{Enter}')
    await expect.element(mapDialog()).toBeVisible()
    expect(node('control-311').getAttribute('aria-pressed')).toBe('true')
    expect(selectRequirement).not.toHaveBeenCalled()
    await button('Go to Objectives').click()
    await expect.poll(() => selectRequirement.mock.calls.length).toBe(1)
    expect(selection).toEqual({
      domainId: 'family-ac', controlId: 'control-311', objectiveId: null,
    })
  })

  it('pins a clicked Control and uses the Requirements port only for explicit navigation', async () => {
    mount()
    await openMap()
    await chooseDomain('family-au')
    await userEvent.click(node('control-331'))
    await expect.element(mapDialog()).toBeVisible()
    expect(selectRequirement).not.toHaveBeenCalled()
    expect(node('control-331').getAttribute('aria-pressed')).toBe('true')
    await button('Go to Objectives').click()
    await expect.element(mapDialog()).not.toBeInTheDocument()
    expect(selection).toEqual({
      domainId: 'family-au', controlId: 'control-331', objectiveId: null,
    })
    expect(openSection).not.toHaveBeenCalled()
  })

  it('navigates directly from a preview Objective and retains the current-location marker', async () => {
    mount({ nodeId: 'objective-a' })
    await openMap()
    await chooseDomain('family-ac')
    await expect.element(
      button(/^\[a\] Identify authorized users/),
    ).toHaveAttribute('aria-current', 'location')

    await button(/^\[b\] Limit permitted transactions/).click()
    await expect.element(mapDialog()).not.toBeInTheDocument()
    expect(leaveGuard).toHaveBeenCalledTimes(1)
    expect(selection).toEqual({
      domainId: 'family-ac', controlId: 'control-311', objectiveId: 'objective-b',
    })
  })

  it('renders the selected Controls Sub Objectives and navigates from an Objective node', async () => {
    mount()
    await openMap()
    await chooseDomain('family-ac')
    await userEvent.hover(node('control-311'))
    await button('Show Sub Objectives in map').click()
    await expect.poll(
      () => document.querySelectorAll('[data-node-kind="objective"]').length,
    ).toBe(2)
    expect(node('objective-a').textContent).toContain('[a]')
    expect(node('objective-b').textContent).toContain('[b]')

    await userEvent.click(node('objective-b'))
    await expect.element(mapDialog()).not.toBeInTheDocument()
    expect(selection.objectiveId).toBe('objective-b')
  })

  it("searches collapsed Objective content while preserving Domain positions", async () => {

    mount()
    await openMap()
    const before = positions()
    await page.getByRole('textbox', { name: 'Search Control Map' }).fill('audit records')
    await expect.poll(() => node('family-ac').dataset.muted).toBe('true')
    expect(node('family-au').dataset.muted).toBe('false')
    expect(document.querySelectorAll('[data-node-kind="control"]')).toHaveLength(0)
    expect(positions()).toEqual(before)
    await button('Reset View').click()
    await expect.element(page.getByRole('textbox', { name: 'Search Control Map' }))
      .toHaveValue('audit records')
    expect(node('family-ac').dataset.muted).toBe('true')
  })

  it("applies the Family filter, displays its count and clears it without losing Domains", async () => {

    mount()
    await openMap()
    await button(/^Filters/).click()
    await page.getByRole('combobox', { name: 'Family', exact: true }).click()
    await page.getByRole('option', { name: 'AC Access Control', exact: true }).click()
    await userEvent.keyboard('{Escape}')
    await expect.element(mapDialog()).toBeVisible()
    await expect.poll(() => node('family-au').dataset.muted).toBe('true')
    expect(node('family-ac').dataset.muted).toBe('false')
    await expect.poll(() => document.querySelector('.MuiBadge-badge')?.textContent).toBe('1')
    await button('Clear filters').click()
    await expect.poll(() => node('family-au').dataset.muted).toBe('false')
    expect(node('family-ac')).toBeInTheDocument()
    expect(document.querySelectorAll('[data-node-kind="control"]')).toHaveLength(0)
  })

  it('combines canonical color and Evidence patterns without replacing Trending color', async () => {
    mount()
    await openMap()
    await chooseDomain('family-ac')
    const trendingFill = baseFill('control-311')
    await button('Both').click()
    await expect.poll(
      () => node('control-311').querySelector('circle[fill^="url("]'),
    ).not.toBeNull()
    expect(baseFill('control-311')).toBe(trendingFill)
    await expect.element(
      page.getByText('Color: Assessment status. Pattern: outstanding Evidence Request status.'),
    ).toBeInTheDocument()

    await button('Evidence').click()
    await expect.poll(() => baseFill('control-311')).not.toBe(trendingFill)
  })

  it('keeps Evidence modes unavailable after a failed request and supports Retry', async () => {
    services.requests.mockRejectedValue(new Error('Fixture request denied'))
    mount()
    await openMap(false)
    await chooseDomain('family-ac')
    await expect.element(
      page.getByText(/Evidence Request status is unavailable\./),
    ).toBeVisible()
    await expect.element(button('Evidence')).toBeDisabled()
    await expect.element(button('Both')).toBeDisabled()
    expect(node('control-311')).toBeInTheDocument()

    services.requests.mockResolvedValue(requestPage())
    await button('Retry').click()
    await expect.element(button('Both')).toBeEnabled()
    await button('Both').click()
    await expect.element(page.getByText('Under Review', { exact: true })).toBeInTheDocument()
  })

  it('does not publish a partial Evidence result while a later page is pending', async () => {
    const secondPage: ArtifactEvidenceRequestListResult = {
      items: [request({
        id: 'request-2', requirementNodeId: 'control-331', status: 'Submitted',
      })],
      totalCount: 2, page: 2, pageSize: 1,
    }
    const pending = deferred(secondPage)
    services.requests
      .mockResolvedValueOnce({
        items: [request()], totalCount: 2, page: 1, pageSize: 1,
      })
      .mockImplementationOnce(() => pending.promise)

    mount()
    await openMap(false)
    await expect.poll(() => services.requests.mock.calls.length).toBe(2)
    await expect.element(button('Both')).toBeDisabled()
    expect(services.requests).toHaveBeenNthCalledWith(
      2, 'org-1', 'assessment-1', { page: 2, pageSize: 100 },
    )

    pending.resolve(secondPage)
    await expect.element(button('Both')).toBeEnabled()
    await button('Both').click()
    await expect.element(page.getByText('Submitted', { exact: true })).toBeInTheDocument()
  })

  it('rejects foreign-organization Evidence without exposing its status', async () => {
    services.requests.mockResolvedValue(requestPage([
      request({ targetOrganizationId: 'foreign-org', status: 'FOREIGN_ONLY_STATUS' }),
    ]))
    mount()
    await openMap(false)
    await expect.element(
      page.getByText(/Evidence Request status is unavailable\./),
    ).toBeVisible()
    await expect.element(button('Both')).toBeDisabled()
    expect(document.body.textContent).not.toContain('FOREIGN_ONLY_STATUS')
  })

  it('waits for the registered save guard before changing the selected Objective', async () => {
    const pending = deferred(false)
    leaveGuard.mockImplementation(() => pending.promise)
    mount({ nodeId: 'objective-a' })
    await openMap()
    await chooseDomain('family-ac')
    await button(/^\[b\] Limit permitted transactions/).click()
    await expect.element(
      page.getByText('Checking Objective saves before navigation...'),
    ).toBeVisible()
    expect(selectRequirement).not.toHaveBeenCalled()
    expect(selection.objectiveId).toBe('objective-a')

    pending.resolve(true)
    await expect.element(mapDialog()).not.toBeInTheDocument()
    expect(selection.objectiveId).toBe('objective-b')
    expect(selectRequirement).toHaveBeenCalledTimes(1)
  })

  it('keeps the map and draft intact when the readiness guard reports unresolved changes', async () => {
    readiness.narrativeDirty = true
    readiness.conflictFailed = true
    mount({ nodeId: 'objective-a' })
    const draft = required<HTMLInputElement>('[aria-label="Fixture Objective draft"]')
    await userEvent.fill(draft, 'Keep this fixture draft')
    await openMap()
    await chooseDomain('family-ac')
    await button(/^\[b\] Limit permitted transactions/).click()
    await expect.element(
      page.getByText(/Navigation paused\. Close the map and resolve pending Objective saves or conflicts/),
    ).toBeVisible()
    expect(selectRequirement).not.toHaveBeenCalled()
    expect(draft.value).toBe('Keep this fixture draft')
    expect(childUnmounts).toBe(0)
  })

  it('fails closed when the current Objective has no registered leave guard', async () => {
    mount({ nodeId: 'objective-a', guard: false })
    await openMap()
    await chooseDomain('family-ac')
    await button(/^\[b\] Limit permitted transactions/).click()
    await expect.element(page.getByText(/Navigation paused\./)).toBeVisible()
    expect(selectRequirement).not.toHaveBeenCalled()
    expect(selection.objectiveId).toBe('objective-a')
  })

  it('cancels pending navigation when Escape closes the map', async () => {
    const pending = deferred(false)
    leaveGuard.mockImplementation(() => pending.promise)
    mount({ nodeId: 'objective-a' })
    await openMap()
    await chooseDomain('family-ac')
    const beforeUrl = window.location.href
    await button(/^\[b\] Limit permitted transactions/).click()
    await expect.poll(() => leaveGuard.mock.calls.length).toBe(1)

    await userEvent.keyboard('{Escape}')
    await expect.element(mapDialog()).not.toBeInTheDocument()
    pending.resolve(true)
    await pending.promise
    await nextFrame()
    expect(selectRequirement).not.toHaveBeenCalled()
    expect(window.location.href).toBe(beforeUrl)
  })

  it('discards pending navigation when the actor security context changes', async () => {
    const pending = deferred(false)
    leaveGuard.mockImplementation(() => pending.promise)
    mount({ nodeId: 'objective-a' })
    await openMap()
    await chooseDomain('family-ac')
    await button(/^\[b\] Limit permitted transactions/).click()
    await expect.poll(() => leaveGuard.mock.calls.length).toBe(1)

    sessionContext = { ...sessionContext, actorOrganizationId: 'provider-2' }
    paint()
    await expect.element(mapDialog()).not.toBeInTheDocument()
    pending.resolve(true)
    await pending.promise
    await nextFrame()
    expect(selectRequirement).not.toHaveBeenCalled()
    expect(childUnmounts).toBe(1)
  })

  it('removes the launcher and open map when Assessment permission is revoked', async () => {
    mount()
    await openMap()
    sessionContext = { ...sessionContext, permissions: [] }
    paint()
    await expect.element(mapDialog()).not.toBeInTheDocument()
    await expect.element(button('Open Assessment Control Map')).not.toBeInTheDocument()

    sessionContext = {
      ...sessionContext, permissions: [artyPermissions.assessmentView],
    }
    permissionContext = { ...permissionContext, allowedSections: ['overview'] }
    paint()
    await expect.element(button('Open Assessment Control Map')).not.toBeInTheDocument()
  })

  it('uses the mobile hierarchy and keeps direct Objective navigation available', async () => {
    await page.viewport(390, 844)
    mount()
    await openMap()
    await expect.element(
      page.getByTestId('assessment-control-map-orbital-canvas'),
    ).not.toBeInTheDocument()

    await userEvent.click(required<HTMLElement>(
      '[aria-label="Assessment hierarchy for small screens"] summary',
    ))
    await button('AC.L2-3.1.1 Authorized system access').click()
    await expect.element(
      button(/^\[b\] Limit permitted transactions/),
    ).toBeInTheDocument()
    await button(/^\[b\] Limit permitted transactions/).click()
    await expect.element(mapDialog()).not.toBeInTheDocument()
    expect(selection.objectiveId).toBe('objective-b')
  })

  it('zooms only the visualization and fits it back inside the canvas', async () => {
    mount()
    await openMap()
    const heading = required<HTMLElement>('#assessment-control-map-title')
    const originalFontSize = getComputedStyle(heading).fontSize
    const initialScale = Number(canvas().dataset.renderScale)
    await button('Zoom Control Map in').click()
    await expect.poll(() => Number(canvas().dataset.renderScale) / initialScale).toBeCloseTo(1.1)
    expect(getComputedStyle(heading).fontSize).toBe(originalFontSize)

    await button('Fit Control Map to view').click()
    await expect.poll(() => canvas().dataset.viewMode).toBe('fit')
    await expect.poll(
      () => canvasSvg().getBoundingClientRect().width <= canvas().clientWidth + 1,
    ).toBe(true)
    expect(getComputedStyle(heading).fontSize).toBe(originalFontSize)
  })

  it('opens Requirements from another Assessment section without changing the pathname', async () => {
    mount({ port: false })
    const before = new URL(window.location.href)
    before.searchParams.set('preservedFixture', 'keep')
    window.history.replaceState(window.history.state, '', before)
    await openMap()
    await chooseDomain('family-ac')
    await userEvent.click(node('control-311'))
    await expect.element(mapDialog()).toBeVisible()
    expect(openSection).not.toHaveBeenCalled()
    await button('Go to Objectives').click()
    await expect.element(mapDialog()).not.toBeInTheDocument()

    const after = new URL(window.location.href)
    expect(after.pathname).toBe(before.pathname)
    expect(after.searchParams.get('preservedFixture')).toBe('keep')
    expect(after.searchParams.get('section')).toBe('requirements')
    expect(after.searchParams.get('reqDomain')).toBe('family-ac')
    expect(after.searchParams.get('reqControl')).toBe('control-311')
    expect(after.searchParams.has('reqObjective')).toBe(false)
    expect(openSection).toHaveBeenCalledExactlyOnceWith('requirements')
    expect(selectRequirement).not.toHaveBeenCalled()
  })

  it('fails closed instead of rendering an unpinned Framework', async () => {
    execution.frameworkVersionId = null
    mount()
    await button('Open Assessment Control Map').click()
    await expect.element(
      page.getByText('Control Map unavailable', { exact: true }),
    ).toBeVisible()
    await expect.element(
      page.getByTestId('assessment-control-map-orbital'),
    ).not.toBeInTheDocument()
    expect(services.requests).not.toHaveBeenCalled()
    await button('Return to Assessment').click()
    await expect.element(
      page.getByText('Control Map unavailable', { exact: true }),
    ).not.toBeInTheDocument()
  })
})

describe('Step 239F.C readable map selection and canonical statements', () => {
  it("keeps every Domain visible at default size without rendering collapsed Control satellites", async () => {

    execution = largeControlMapExecution()
    services.requests.mockResolvedValue(requestPage([]))
    mount()
    await openMap()
    await expect.poll(() => canvas().dataset.viewMode).toBe('readable')
    expect(document.querySelectorAll('[data-node-kind="family"]')).toHaveLength(14)
    expect(document.querySelectorAll('[data-node-kind="control"]')).toHaveLength(0)
    const center = node('framework').querySelector('[data-node-surface]')!
    const family = node('large-family-0').querySelector('[data-node-surface]')!
    expect(center.getBoundingClientRect().width).toBeGreaterThan(145)
    expect(family.getBoundingClientRect().width).toBeGreaterThan(88)
    const text = node('large-family-0').querySelector('text')!
    const matrix = text.getScreenCTM()!
    const renderedFont = parseFloat(getComputedStyle(text).fontSize) * Math.hypot(matrix.a, matrix.b)
    expect(renderedFont).toBeGreaterThanOrEqual(14)
    await expect.poll(() => {
      const bounds = canvas().getBoundingClientRect()
      return Array.from(canvas().querySelectorAll('[data-node-surface]')).every(item => {
        const rect = item.getBoundingClientRect()
        return rect.left >= bounds.left - 1 && rect.right <= bounds.right + 1 &&
          rect.top >= bounds.top - 1 && rect.bottom <= bounds.bottom + 1
      })
    }).toBe(true)
    node('large-family-0').focus()
    await nextFrame()
    const bounds = family.getBoundingClientRect()
    const viewportBounds = canvas().getBoundingClientRect()
    expect(bounds.left + bounds.width / 2).toBeGreaterThanOrEqual(viewportBounds.left)
    expect(bounds.left + bounds.width / 2).toBeLessThanOrEqual(viewportBounds.right)
    expect(bounds.top + bounds.height / 2).toBeGreaterThanOrEqual(viewportBounds.top)
    expect(bounds.top + bounds.height / 2).toBeLessThanOrEqual(viewportBounds.bottom)
  })

  it('magnifies hovered and keyboard-focused nodes without moving the hierarchy', async () => {
    mount()
    await openMap()
    await chooseDomain('family-ac')
    const original = positions()
    await userEvent.hover(node('control-311'))
    await expect.poll(() =>
      document.querySelector('[data-testid="control-map-hover-lens"]')?.getAttribute('data-hover-node-id'),
    ).toBe('control-311')
    expect(positions()).toEqual(original)
    const text = required<SVGTextElement>('[data-testid="control-map-hover-lens"] text')
    const matrix = text.getScreenCTM()!
    expect(parseFloat(getComputedStyle(text).fontSize) * Math.hypot(matrix.a, matrix.b)).toBeGreaterThanOrEqual(18)

    await userEvent.hover(required<HTMLElement>('#assessment-control-map-title'))
    node('family-ac').focus()
    await expect.poll(() =>
      document.querySelector('[data-testid="control-map-hover-lens"]')?.getAttribute('data-hover-node-id'),
    ).toBe('family-ac')
    expect(positions()).toEqual(original)
  })

  it("pins a selected Control while hover explores its Domain without flushing or changing the Assessment", async () => {

    addSiblingControlFixture()
    mount({ nodeId: 'objective-a' })
    await openMap()
    await chooseDomain('family-ac')
    const beforeUrl = window.location.href
    await userEvent.click(node('control-311'))
    await userEvent.hover(node('control-312'))
    await expect.element(mapDialog()).toBeVisible()
    expect(required<HTMLElement>('[data-preview-control-id]').dataset.previewControlId).toBe('control-311')
    expect(required<HTMLElement>('[data-preview-pinned]').dataset.previewPinned).toBe('true')
    expect(selectRequirement).not.toHaveBeenCalled()
    expect(leaveGuard).not.toHaveBeenCalled()
    expect(window.location.href).toBe(beforeUrl)
    await userEvent.click(node('control-312'))
    await expect.poll(() =>
      required<HTMLElement>('[data-preview-control-id]').dataset.previewControlId).toBe('control-312')
    expect(selectRequirement).not.toHaveBeenCalled()
    expect(leaveGuard).not.toHaveBeenCalled()
  })

  it('shows full canonical Control and Objective statements, including their paragraph breaks', async () => {
    mount()
    await openMap()
    await chooseDomain('family-ac')
    await userEvent.click(node('control-311'))
    await expect.element(page.getByTestId('control-map-requirement-text'))
      .toHaveTextContent('Full canonical Control AC.L2-3.1.1 requirement.')
    await expect.poll(() =>
      required('[data-objective-statement="objective-a"]').textContent,
    ).toBe(statementResponse('objective-a').objectiveStatement)
    expect(required('[data-testid="control-map-requirement-text"]').textContent)
      .toBe(statementResponse('objective-a').controlStatement)
    expect(getComputedStyle(required('[data-objective-statement="objective-a"]')).whiteSpace).toBe('pre-wrap')
  })

  it('rejects foreign canonical statement responses instead of substituting titles', async () => {
    services.statements.mockImplementation(async (_org: string, _assessment: string, id: string) =>
      ({ ...statementResponse(id), assessmentId: 'foreign-assessment',
        objectiveStatement: 'FOREIGN_STATEMENT_SHOULD_NOT_RENDER' }))
    mount()
    await openMap()
    await chooseDomain('family-ac')
    await userEvent.click(node('control-311'))
    await expect.element(page.getByText(/Requirement text could not be loaded\./)).toBeVisible()
    expect(document.body.textContent).not.toContain('FOREIGN_STATEMENT_SHOULD_NOT_RENDER')
    expect(required('[data-testid="control-map-requirement-text"]').textContent)
      .toContain('Statement unavailable')
  })

  it('discards late statement responses after selecting a different Control', async () => {
    const pending = deferred(statementResponse('objective-a'))
    services.statements.mockImplementation(async (_org: string, _assessment: string, id: string) =>
      id === 'objective-a' ? pending.promise : statementResponse(id))
    mount()
    await openMap()
    await chooseDomain('family-ac')
    await userEvent.click(node('control-311'))
    await expect.poll(() => services.statements.mock.calls.length).toBeGreaterThanOrEqual(2)
    await chooseDomain('family-au')
    await userEvent.click(node('control-331'))
    await expect.element(page.getByTestId('control-map-requirement-text'))
      .toHaveTextContent('Full canonical Control AU.L2-3.3.1 requirement.')
    pending.resolve(statementResponse('objective-a'))
    await pending.promise
    await nextFrame()
    expect(required('[data-testid="control-map-requirement-text"]').textContent)
      .toBe(statementResponse('objective-c').controlStatement)
  })

  it('renders statement markup as literal text rather than executable HTML', async () => {
    services.statements.mockImplementation(async (_org: string, _assessment: string, id: string) =>
      ({ ...statementResponse(id), objectiveStatement: '<img src=x onerror=alert(1)>' }))
    mount()
    await openMap()
    await chooseDomain('family-ac')
    await userEvent.click(node('control-311'))
    await expect.poll(() => required('[data-objective-statement="objective-a"]').textContent)
      .toBe('<img src=x onerror=alert(1)>')
    expect(preview().querySelector('img')).toBeNull()
  })

  it('offers text retry after an API failure and then renders the complete canonical result', async () => {
    services.statements.mockRejectedValueOnce(new Error('Fixture statement failure'))
    mount()
    await openMap()
    await chooseDomain('family-ac')
    await userEvent.click(node('control-311'))
    await expect.element(button('Retry text')).toBeVisible()
    await button('Retry text').click()
    await expect.element(page.getByTestId('control-map-requirement-text'))
      .toHaveTextContent('Full canonical Control AC.L2-3.1.1 requirement.')
    await expect.poll(() => required('[data-objective-statement="objective-b"]').textContent)
      .toBe(statementResponse('objective-b').objectiveStatement)
  })
})

async function chooseDomain(id: string) {
  const family = execution.nodes.find(item => item.assessmentFrameworkNodeId === id)
  if (!family) throw new Error(`Unknown Domain fixture ${id}`)
  await page.getByRole('combobox', { name: 'Map Domain', exact: true }).click()
  await page.getByRole('option', { name: `${family.code} ${family.title}`, exact: true }).click()
  await expect.poll(() => document.querySelectorAll('[data-node-kind="family"]').length).toBe(1)
  await expect.element(button('All Domains')).toBeEnabled()
}

function addSiblingControlFixture() {
  const control = execution.nodes.find(item => item.assessmentFrameworkNodeId === 'control-311')
  const objective = execution.nodes.find(item => item.assessmentFrameworkNodeId === 'objective-a')
  if (!control || !objective) throw new Error('Missing canonical test fixture')
  execution.nodes.push({
    ...control, assessmentFrameworkNodeId: 'control-312', nodeKey: 'AC.L2-3.1.2',
    frameworkNodeId: 'framework-control-312', logicalNodeId: 'logical-control-312',
    code: 'AC.L2-3.1.2', title: 'Permitted transactions', sortOrder: 1,
  }, {
    ...objective, assessmentFrameworkNodeId: 'objective-d', parentAssessmentNodeId: 'control-312',
    nodeKey: 'AC.L2-3.1.2[a]', frameworkNodeId: 'framework-objective-d', logicalNodeId: 'logical-objective-d',
    code: 'AC.L2-3.1.2[a]', title: 'Verify permitted transactions',
  })
}

describe('Step 239F.D Domain-first progressive disclosure', () => {
  it('opens from a current Objective with a marked Domain but no automatic Control satellites', async () => {
    mount({ nodeId: 'objective-a' })
    await openMap()
    expect(document.querySelectorAll('[data-node-kind="family"]')).toHaveLength(2)
    expect(document.querySelectorAll('[data-node-kind="control"]')).toHaveLength(0)
    expect(node('family-ac').getAttribute('aria-current')).toBe('location')
    expect(document.querySelector('aside[aria-label="Control and Objective preview"]')).toBeNull()
    expect(services.statements).not.toHaveBeenCalled()
    expect(selection.objectiveId).toBe('objective-a')
    expect(leaveGuard).not.toHaveBeenCalled()
  })

  it('expands the 22-Control Domain without retaining any unrelated branches', async () => {
    execution = largeControlMapExecution()
    services.requests.mockResolvedValue(requestPage([]))
    mount()
    await openMap()
    const beforeUrl = window.location.href
    await userEvent.click(node('large-family-0'))
    await expect.poll(() => document.querySelectorAll('[data-node-kind="control"]').length).toBe(22)
    expect(document.querySelectorAll('[data-node-kind="family"]')).toHaveLength(1)
    expect(document.querySelector('[data-node-kind="framework"]')).toBeNull()
    expect(document.querySelector('[data-node-id="large-control-22"]')).toBeNull()
    expect(window.location.href).toBe(beforeUrl)
    expect(selectRequirement).not.toHaveBeenCalled()
    const surface = node('large-family-0').querySelector('[data-node-surface]')!
    await expect.poll(() => {
      const r = surface.getBoundingClientRect()
      const host = canvas()
      if (host.clientWidth < 1 || host.clientHeight < 1) return false
      const c = host.getBoundingClientRect()
      // Match the camera's visible client area, not the scrollbar-inclusive box.
      const centerX = c.left + host.clientLeft + host.clientWidth / 2
      const centerY = c.top + host.clientTop + host.clientHeight / 2
      return Math.abs((r.left + r.width / 2) - centerX) < 3 &&
        Math.abs((r.top + r.height / 2) - centerY) < 3
    }).toBe(true)
  })

  it('switches Domains through the selector while retaining search and status mode', async () => {
    mount()
    await openMap()
    await button('Both').click()
    await page.getByRole('textbox', { name: 'Search Control Map' }).fill('audit')
    await chooseDomain('family-ac')
    expect(node('control-311').dataset.muted).toBe('true')
    await chooseDomain('family-au')
    expect(node('control-331').dataset.muted).toBe('false')
    expect(document.querySelector('[data-node-id="control-311"]')).toBeNull()
    await expect.element(page.getByRole('textbox', { name: 'Search Control Map' })).toHaveValue('audit')
    await expect.element(button('Both')).toHaveAttribute('aria-pressed', 'true')
    expect(selectRequirement).not.toHaveBeenCalled()
  })

  it('returns to Domains through the level controls without showing every Control', async () => {
    mount()
    await openMap()
    const before = positions()
    await button(/Controls$/).click()
    expect(document.querySelectorAll('[data-node-kind="control"]')).toHaveLength(0)
    await chooseDomain('family-ac')
    await button('All Domains').click()
    await expect.poll(() => document.querySelectorAll('[data-node-kind="control"]').length).toBe(0)
    expect(positions()).toEqual(before)
    await button('Reset View').click()
    expect(positions()).toEqual(before)
    expect(selectRequirement).not.toHaveBeenCalled()
  })

  it('retains map drilldown and pinned preview across closing and reopening without changing Requirements', async () => {
    mount()
    await openMap()
    await chooseDomain('family-ac')
    await userEvent.click(node('control-311'))
    const beforeUrl = window.location.href
    await closeMap()
    await openMap()
    expect(document.querySelectorAll('[data-node-kind="family"]')).toHaveLength(1)
    expect(node('control-311').getAttribute('aria-pressed')).toBe('true')
    expect(required<HTMLElement>('[data-preview-pinned]').dataset.previewPinned).toBe('true')
    expect(window.location.href).toBe(beforeUrl)
    expect(selectRequirement).not.toHaveBeenCalled()
  })

  it('supports keyboard Domain drilldown before Control selection without navigation', async () => {
    mount()
    await openMap()
    node('family-ac').focus()
    await userEvent.keyboard('{Enter}')
    await expect.poll(() => document.querySelectorAll('[data-node-kind="control"]').length).toBe(1)
    node('control-311').focus()
    await userEvent.keyboard('{Enter}')
    expect(node('control-311').getAttribute('aria-pressed')).toBe('true')
    await expect.element(mapDialog()).toBeVisible()
    expect(selectRequirement).not.toHaveBeenCalled()
    expect(leaveGuard).not.toHaveBeenCalled()
  })
})
