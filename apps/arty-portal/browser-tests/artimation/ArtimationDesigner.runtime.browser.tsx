import { assertArtimationAccessibility } from './accessibility'
import { act, useState } from 'react'
import { createRoot, type Root } from 'react-dom/client'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { page, userEvent } from 'vitest/browser'
import { Button, CssBaseline, ThemeProvider } from '@mui/material'
import { createArtyTheme } from '../../src/app/theme'
import { ArtySessionContext, type ArtySessionValue } from '../../src/auth/ArtySessionContext'
import { artyPermissions as P } from '../../src/auth/permissions'
import ArtimationWorkflowDesigner from '../../src/features/artimation/ArtimationWorkflowDesigner'
import type { AuthoringCapabilities, WorkflowGraph } from '../../src/features/artimation/artimationGraphModel'
const transport = vi.hoisted(() => ({ get: vi.fn() }))
vi.mock('../../src/services/api/client', () => ({ apiClient: { get: transport.get } }))
let root: Root | null = null; let host: HTMLDivElement | null = null
const target = '10000000-0000-0000-0000-000000000001'
const session: ArtySessionValue = { context: { organizationId: target, organizationName: 'Target', targetOrganizationId: target,
  targetOrganizationName: 'Target', actorOrganizationId: target, actorOrganizationName: 'Target', role: 'Member',
  accessPath: 'DirectMember', accessGrantId: null, designation: null, token: 'test-only', permissions: Object.values(P) },
  account: null, workspaces: [], workspaceSessionKey: 'test-session', preferredWorkspaceKey: null,
  initializing: false, busy: false, error: null, signIn: async () => {}, selectWorkspace: async () => {}, chooseWorkspace: () => {}, signOut: async () => {}, clearError: () => {} }
const capabilities: AuthoringCapabilities = { schemaVersion: 2, maximumNodes: 10, runnerTypes: ['Web'], valueTypes: ['string'], failureBehaviors: ['Stop'],
  nodes: [{ type: 'sequence', ports: [{ name: 'children', kind: 'list' }] }, { type: 'condition', ports: [{ name: 'trueNode', kind: 'single' }, { name: 'falseNode', kind: 'single' }], inputs: [{ name: 'expression', valueType: 'string', required: true, maximumLength: 4000, minimumInteger: null, maximumInteger: null }] }, { type: 'action', ports: [] }],
  actions: [{ actionType: 'browser.wait', version: 1, label: 'Wait for element', category: 'Browser', requiredPermission: null, supportedRunnerTypes: ['Web'], serviceTypePrefixes: ['browser.'],
    riskClassification: 'ReadOnly', isAuthorable: true, enabledForPublication: true, availabilityReason: null, maximumTimeoutSeconds: 300,
    inputs: [{ name: 'selector', valueType: 'string', required: true, maximumLength: 256, minimumInteger: null, maximumInteger: null }], outputs: [] }] }
export function DesignerHarness({ initial, editable }: { initial: WorkflowGraph; editable: boolean }) {
  const [text, setText] = useState(JSON.stringify(initial))
  const [valid, setValid] = useState(true)
  return <><ArtimationWorkflowDesigner text={text} onChange={setText} runnerType="Web" serviceType="browser.service" editable={editable} onValidityChange={setValid} /><Button disabled={!valid}>Validate visible draft</Button><output aria-label="Authored graph">{text}</output></>
}
async function render(initial: WorkflowGraph, editable = true) {
  Object.assign(globalThis, { IS_REACT_ACT_ENVIRONMENT: true })
  host = document.createElement('div'); document.body.append(host); root = createRoot(host)
  await act(async () => root!.render(<ThemeProvider theme={createArtyTheme('light')}><CssBaseline /><ArtySessionContext.Provider value={session}><DesignerHarness initial={initial} editable={editable} /></ArtySessionContext.Provider></ThemeProvider>))
  await expect.element(page.getByRole('region', { name: 'Workflow canvas' })).toBeVisible()
  await act(async () => new Promise<void>(resolve => requestAnimationFrame(() => requestAnimationFrame(() => resolve()))))
}
function graph(): WorkflowGraph { return JSON.parse(document.querySelector('[aria-label="Authored graph"]')!.textContent!) as WorkflowGraph }
beforeEach(() => transport.get.mockResolvedValue({ data: capabilities }))
afterEach(async () => { try { if (host) await assertArtimationAccessibility(host) } finally { await act(async () => root?.unmount()); host?.remove(); root = null; host = null; vi.resetAllMocks() } })
it('physically drags a pinned server action into the canvas and edits its typed input', async () => {
  await render({ graphVersion: 2, entryNodeId: 'root', nodes: [{ id: 'root', type: 'sequence', children: [] }] })
  await act(async () => userEvent.dragAndDrop(page.getByRole('button', { name: 'Wait for element' }), page.getByRole('region', { name: 'Workflow canvas' })))
  await expect.poll(() => graph().nodes.length).toBe(2)
  const added = graph().nodes.find(node => node.type === 'action')!
  expect(added.actionVersion).toBe(1); expect(graph().nodes[0].children).toEqual([added.id])
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Edit Wait for element', exact: true })))
  await act(async () => userEvent.fill(page.getByRole('textbox', { name: 'selector (required)' }), 'body'))
  expect(graph().nodes.find(node => node.id === added.id)?.selector).toBe('body')
})
it('physically connects a selected control port without replacing the other branch', async () => {
  await render({ graphVersion: 2, entryNodeId: 'root', nodes: [{ id: 'root', type: 'sequence', children: ['choice'] },
    { id: 'choice', type: 'condition', expression: 'true', trueNode: 'a' },
    { id: 'a', type: 'action', actionType: 'browser.wait', actionVersion: 1, selector: 'body' },
    { id: 'b', type: 'action', actionType: 'browser.wait', actionVersion: 1, selector: 'body' }] })
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Edit Decision', exact: true })))
  await act(async () => userEvent.fill(page.getByRole('textbox', { name: 'expression (required)' }), 'variables.enabled == true'))
  await act(async () => userEvent.click(page.getByText('More options', { exact: true })))
  await act(async () => userEvent.click(page.getByRole('combobox', { name: 'Workflow path' })))
  await act(async () => userEvent.click(page.getByRole('option', { name: 'When the condition is not met' })))
  await act(async () => new Promise<void>(resolve => window.setTimeout(resolve, 400)))
  await act(async () => userEvent.dragAndDrop(page.getByText('Drag this workflow path onto the next step'), page.getByRole('button', { name: 'Edit Wait for element', exact: true }).nth(1)))
  await expect.poll(() => graph().nodes.find(node => node.id === 'choice')?.falseNode).toBe('b')
  expect(graph().nodes.find(node => node.id === 'choice')?.trueNode).toBe('a')
  expect(graph().nodes.find(node => node.id === 'choice')?.expression).toBe('variables.enabled == true')
  await expect.element(page.getByRole('img', { name: 'Workflow connections' })).toBeVisible()
})
it('keeps read-only graph editing disabled at laptop and mobile widths', async () => {
  await render({ graphVersion: 2, entryNodeId: 'root', nodes: [{ id: 'root', type: 'sequence', children: [] }] }, false)
  for (const width of [1366, 390]) {
    await act(async () => { await page.viewport(width, 900); await new Promise<void>(resolve => requestAnimationFrame(() => requestAnimationFrame(() => resolve()))) })
    await expect.element(page.getByRole('button', { name: 'Wait for element' })).toBeDisabled()
    expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(width + 1)
  }
  await act(async () => { await page.viewport(1366, 900); await new Promise<void>(resolve => requestAnimationFrame(() => requestAnimationFrame(() => resolve()))) })
})

it('blocks validation while a visible JSON input has an incomplete edit', async () => {
  transport.get.mockResolvedValue({ data: { ...capabilities, actions: [{ ...capabilities.actions[0], inputs: [
    { name: 'payload', valueType: 'json', required: true, maximumLength: 1000, minimumInteger: null, maximumInteger: null }] }] } })
  await render({ graphVersion: 2, entryNodeId: 'root', nodes: [{ id: 'root', type: 'action', actionType: 'browser.wait', actionVersion: 1, payload: {} }] })
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Edit Wait for element', exact: true })))
  await act(async () => userEvent.fill(page.getByRole('textbox', { name: 'payload (required)' }), '{'))
  await expect.element(page.getByRole('button', { name: 'Validate visible draft' })).toBeDisabled()
  await act(async () => userEvent.fill(page.getByRole('textbox', { name: 'payload (required)' }), '{"key":"value"}'))
  await expect.element(page.getByRole('button', { name: 'Validate visible draft' })).toBeEnabled()
  expect(graph().nodes[0].payload).toEqual({ key: 'value' })
  await act(async () => new Promise<void>(resolve => requestAnimationFrame(() => requestAnimationFrame(() => resolve()))))
})

it('physically drags the exact requested action when several palette actions are visible', async () => {
  transport.get.mockResolvedValue({ data: { ...capabilities, actions: [capabilities.actions[0], { ...capabilities.actions[0], actionType: 'browser.click', label: 'Click element' }] } })
  await render({ graphVersion: 2, entryNodeId: 'root', nodes: [{ id: 'root', type: 'sequence', children: [] }] })
  await act(async () => userEvent.dragAndDrop(page.getByRole('button', { name: 'Wait for element', exact: true }), page.getByRole('region', { name: 'Workflow canvas' })))
  await expect.poll(() => graph().nodes.length).toBe(2)
  expect(graph().nodes.find(node => node.type === 'action')?.actionType).toBe('browser.wait')
  expect(graph().nodes.some(node => node.actionType === 'browser.click')).toBe(false)
})
it('drags the exact version-two frame action and clears scope without changing the legacy node', async () => {
  const legacy = capabilities.actions[0]
  const framed = { ...legacy, version: 2, label: 'Wait in Frame', inputs: [...legacy.inputs,
    { name: 'frameSelector', valueType: 'string', required: false, maximumLength: 2000, minimumInteger: null, maximumInteger: null,
      helpText: 'Optional CSS selector for one visible iframe on approved hosts. Leave blank for the main page.' }] }
  transport.get.mockResolvedValue({ data: { ...capabilities, actions: [legacy, framed] } })
  await render({ graphVersion: 2, entryNodeId: 'root', nodes: [{ id: 'root', type: 'sequence', children: ['legacy'] },
    { id: 'legacy', type: 'action', actionType: 'browser.wait', actionVersion: 1, selector: '#original' }] })
  await act(async () => userEvent.dragAndDrop(page.getByRole('button', { name: 'Wait in Frame', exact: true }), page.getByRole('region', { name: 'Workflow canvas' })))
  await expect.poll(() => graph().nodes.length).toBe(3)
  const added = graph().nodes.find(node => node.actionVersion === 2)!
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Edit Wait in Frame', exact: true })))
  await expect.element(page.getByText('Optional CSS selector for one visible iframe on approved hosts. Leave blank for the main page.')).toBeVisible()
  await act(async () => userEvent.fill(page.getByRole('textbox', { name: 'Frame Selector', exact: true }), 'iframe.active'))
  expect(graph().nodes.find(node => node.id === added.id)?.frameSelector).toBe('iframe.active')
  await act(async () => userEvent.fill(page.getByRole('textbox', { name: 'Frame Selector', exact: true }), ''))
  expect(graph().nodes.find(node => node.id === added.id)).not.toHaveProperty('frameSelector')
  expect(graph().nodes.find(node => node.id === 'legacy')).toEqual({ id: 'legacy', type: 'action', actionType: 'browser.wait', actionVersion: 1, selector: '#original' })
})
it('drags version-three bounded evidence capture and authors multiline context anchors', async () => {
  const capture = { ...capabilities.actions[0], actionType: 'browser.screenshot', version: 3, label: 'Capture Bounded Evidence Region',
    inputs: [capabilities.actions[0].inputs[0], { name: 'contextSelectors', valueType: 'string', required: true, maximumLength: 8192, minimumInteger: null, maximumInteger: null,
      helpText: 'One to four unique visible context selectors, one per line. All anchors must fit in the viewport.' }] }
  transport.get.mockResolvedValue({ data: { ...capabilities, actions: [capture] } })
  await render({ graphVersion: 2, entryNodeId: 'root', nodes: [{ id: 'root', type: 'sequence', children: [] }] })
  await act(async () => userEvent.dragAndDrop(page.getByRole('button', { name: 'Capture Bounded Evidence Region', exact: true }), page.getByRole('region', { name: 'Workflow canvas' })))
  await expect.poll(() => graph().nodes.length).toBe(2)
  const added = graph().nodes.find(node => node.type === 'action')!
  expect(added.actionVersion).toBe(3)
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Edit Capture Bounded Evidence Region', exact: true })))
  await act(async () => userEvent.fill(page.getByRole('textbox', { name: 'Selector (required)', exact: true }), '#mfa'))
  await act(async () => userEvent.fill(page.getByRole('textbox', { name: 'Context Selectors (required)', exact: true }), '#brand\n#policy\n#grant'))
  expect(graph().nodes.find(node => node.id === added.id)?.contextSelectors).toBe('#brand\n#policy\n#grant')
  await expect.element(page.getByText('One to four unique visible context selectors, one per line. All anchors must fit in the viewport.')).toBeVisible()
})
it('projects older browser steps into human-readable fields and normalizes only when edited', async () => {
  const legacy = { ...capabilities.actions[0], actionType: 'browser.navigate', version: 1, label: 'Navigate', isPrimaryAuthoring: false,
    inputs: [{ name: 'url', valueType: 'string', required: true, maximumLength: 4096, minimumInteger: null, maximumInteger: null }] }
  const current = { ...legacy, version: 2, label: 'Open Destination', isPrimaryAuthoring: true,
    inputs: [{ name: 'destination', valueType: 'string', required: true, maximumLength: 4096, minimumInteger: null, maximumInteger: null,
      displayLabel: 'Destination URL or known destination', helpText: 'Enter a known destination or approved HTTPS address.' }] }
  const signIn = { ...current, actionType: 'browser.authenticate-microsoft', label: 'Sign in to Microsoft',
    inputs: [
      { name: 'destination', valueType: 'string', required: true, maximumLength: 4096, minimumInteger: null, maximumInteger: null,
        displayLabel: 'Microsoft URL', helpText: 'Paste the Microsoft page ARTY should open.', defaultValue: 'https://entra.microsoft.com/' },
      { name: 'continueWhen', valueType: 'string', required: false, maximumLength: 96, minimumInteger: null, maximumInteger: null,
        displayLabel: 'Continue when', helpText: 'ARTY resumes after sign-in.', options: ['Microsoft sign-in completes and the destination opens'], defaultValue: 'Microsoft sign-in completes and the destination opens' },
    ] }
  transport.get.mockResolvedValue({ data: { ...capabilities, actions: [legacy, current, signIn] } })
  await render({ graphVersion: 2, entryNodeId: 'root', nodes: [
    { id: 'root', type: 'sequence', children: ['legacy'] },
    { id: 'legacy', type: 'action', actionType: 'browser.navigate', actionVersion: 1, url: 'https://entra.microsoft.com/' },
  ] })

  await act(async () => userEvent.dragAndDrop(
    page.getByRole('button', { name: 'Sign in to Microsoft', exact: true }),
    page.getByRole('button', { name: 'Edit Open Destination', exact: true }),
  ))
  await expect.poll(() => graph().nodes.length).toBe(3)
  const signInNode = graph().nodes.find(node => node.actionType === 'browser.authenticate-microsoft')!
  expect(graph().nodes.find(node => node.id === 'root')?.children).toEqual([signInNode.id, 'legacy'])

  await act(async () => userEvent.click(page.getByRole('button', { name: 'Edit Sign in to Microsoft', exact: true })))
  await expect.element(page.getByRole('textbox', { name: 'Microsoft URL (required)' })).toHaveValue('https://entra.microsoft.com/')
  await expect.element(page.getByText(/Authentication: Interactive user sign-in/)).toBeVisible()

  await act(async () => userEvent.click(page.getByRole('button', { name: 'Edit Open Destination', exact: true })))
  await expect.element(page.getByRole('textbox', { name: 'Destination URL or known destination (required)' })).toHaveValue('https://entra.microsoft.com/')
  await expect.element(page.getByText(/older automation format/)).not.toBeInTheDocument()
  await act(async () => userEvent.click(page.getByText('More options', { exact: true })))
  await act(async () => userEvent.fill(page.getByRole('spinbutton', { name: 'Time limit (seconds)' }), '60'))
  expect(graph().nodes.find(node => node.id === 'legacy')).toMatchObject({ timeoutSeconds: 60 })
  await act(async () => userEvent.fill(page.getByRole('textbox', { name: 'Destination URL or known destination (required)' }), 'https://entra.microsoft.com/#view/Microsoft_AAD_ConditionalAccess/ConditionalAccessBlade/~/Policies'))
  const normalized = graph().nodes.find(node => node.id === 'legacy')!
  expect(normalized).toMatchObject({ actionType: 'browser.navigate', actionVersion: 2, destination: 'https://entra.microsoft.com/#view/Microsoft_AAD_ConditionalAccess/ConditionalAccessBlade/~/Policies' })
  expect(normalized).not.toHaveProperty('url')
  expect(document.body.textContent).not.toContain('CSS selector')
  expect(document.body.textContent).not.toContain('XPath')
})

it('asks for a plain-language review when an older selector cannot be inferred and never exposes it', async () => {
  const legacy = { ...capabilities.actions[0], actionType: 'browser.click', version: 1, label: 'Click', isPrimaryAuthoring: false }
  const current = { ...legacy, version: 4, isPrimaryAuthoring: true,
    inputs: [{ name: 'target', valueType: 'string', required: true, maximumLength: 512, minimumInteger: null, maximumInteger: null,
      displayLabel: 'What should ARTY click?', helpText: 'Enter the words shown on screen.' }] }
  transport.get.mockResolvedValue({ data: { ...capabilities, actions: [legacy, current] } })
  await render({ graphVersion: 2, entryNodeId: 'click', nodes: [
    { id: 'click', type: 'action', actionType: 'browser.click', actionVersion: 1, selector: '#conditional-access-policy' },
  ] })

  await act(async () => userEvent.click(page.getByRole('button', { name: 'Edit Click', exact: true })))
  await expect.element(page.getByText('This step was created with an older automation format. Review the highlighted settings before editing it.')).toBeVisible()
  await expect.element(page.getByRole('textbox', { name: 'selector (required)', exact: true })).not.toBeInTheDocument()
  await act(async () => userEvent.fill(page.getByRole('textbox', { name: 'What should ARTY click? (required)' }), 'Conditional Access'))
  expect(graph().nodes[0]).toMatchObject({ actionType: 'browser.click', actionVersion: 4, target: 'Conditional Access' })
  expect(graph().nodes[0]).not.toHaveProperty('selector')
})

it('authors guided Conditional Access dependencies, clears stale values, and shows the configured path', async () => {
  const guided = { ...capabilities.actions[0], actionType: 'browser.conditional-access.open-setting', version: 2, label: 'Conditional Access',
    serviceTypePrefixes: [], inputs: [
      { name: 'policyName', valueType: 'string', required: true, maximumLength: 200, minimumInteger: null, maximumInteger: null,
        displayLabel: 'Policy name', helpText: 'Enter the policy name shown in Microsoft Entra. Example: Require MFA. ARTY opens that policy automatically.' },
      { name: 'section', valueType: 'string', required: true, maximumLength: 32, minimumInteger: null, maximumInteger: null,
        displayLabel: 'Section', helpText: "Choose the part of the policy you want to inspect. Example: Grant opens the policy's access requirements.",
        options: ['Users', 'Target resources', 'Network', 'Conditions', 'Grant', 'Session'] },
      { name: 'condition', valueType: 'string', required: false, maximumLength: 32, minimumInteger: null, maximumInteger: null,
        displayLabel: 'Condition', helpText: "Choose the condition panel to inspect. Example: Device platforms opens the policy's device-platform settings.",
        options: ['Device platforms', 'Locations', 'Client apps', 'Filter for devices', 'Authentication flows'] },
      { name: 'view', valueType: 'string', required: false, maximumLength: 16, minimumInteger: null, maximumInteger: null,
        displayLabel: 'View', helpText: 'Choose whether to display included or excluded assignments. This opens the corresponding tab; it does not change the policy.',
        options: ['Include', 'Exclude'] },
    ] }
  transport.get.mockResolvedValue({ data: { ...capabilities, actions: [guided] } })
  await render({ graphVersion: 2, entryNodeId: 'root', nodes: [{ id: 'root', type: 'sequence', children: [] }] })
  await act(async () => userEvent.dragAndDrop(page.getByRole('button', { name: 'Conditional Access', exact: true }), page.getByRole('region', { name: 'Workflow canvas' })))
  await expect.poll(() => graph().nodes.length).toBe(2)
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Edit Conditional Access', exact: true })))
  await act(async () => userEvent.click(page.getByText('More options', { exact: true })))
  await expect.element(page.getByRole('spinbutton', { name: 'Time limit (seconds)' })).toBeVisible()
  await expect.element(page.getByRole('spinbutton', { name: 'Wait up to (seconds)' })).not.toBeInTheDocument()
  await act(async () => userEvent.fill(page.getByRole('textbox', { name: 'Policy name (required)' }), 'Require MFA'))
  await act(async () => userEvent.click(page.getByRole('combobox', { name: 'Section (required)' })))
  await act(async () => userEvent.click(page.getByRole('option', { name: 'Conditions' })))
  await act(async () => userEvent.keyboard('{Escape}'))
  await act(async () => new Promise<void>(resolve => window.setTimeout(resolve, 400)))
  await expect.element(page.getByRole('combobox', { name: 'Condition' })).toBeVisible()
  await expect.element(page.getByRole('combobox', { name: 'View' })).not.toBeInTheDocument()
  await act(async () => userEvent.click(page.getByRole('combobox', { name: 'Condition' })))
  await act(async () => userEvent.click(page.getByRole('option', { name: 'Device platforms' })))
  await act(async () => userEvent.keyboard('{Escape}'))
  await act(async () => new Promise<void>(resolve => window.setTimeout(resolve, 400)))
  await expect.element(page.getByRole('combobox', { name: 'View' })).toHaveTextContent('Include')
  await act(async () => userEvent.click(page.getByRole('combobox', { name: 'View' })))
  await act(async () => userEvent.click(page.getByRole('option', { name: 'Exclude' })))
  await act(async () => userEvent.keyboard('{Escape}'))
  await act(async () => new Promise<void>(resolve => window.setTimeout(resolve, 400)))
  await expect.element(page.getByText('Require MFA → Conditions → Device platforms → Exclude', { exact: true })).toBeVisible()

  await act(async () => userEvent.click(page.getByRole('combobox', { name: 'Condition' })))
  await act(async () => userEvent.click(page.getByRole('option', { name: 'Client apps' })))
  await act(async () => userEvent.keyboard('{Escape}'))
  await act(async () => new Promise<void>(resolve => window.setTimeout(resolve, 400)))
  await expect.element(page.getByRole('combobox', { name: 'View' })).not.toBeInTheDocument()
  const authored = graph().nodes.find(item => item.actionType === guided.actionType)!
  expect(authored).toMatchObject({ policyName: 'Require MFA', section: 'Conditions', condition: 'Client apps' })
  expect(authored).not.toHaveProperty('view')
  await expect.element(page.getByRole('button', { name: 'Help for Policy name' })).toBeVisible()
  expect(document.body.textContent).not.toContain('CSS selector')
})

it('authors and resets reusable Page Zoom without changing the Designer viewport', async () => {
  const zoom = { ...capabilities.actions[0], actionType: 'browser.page-zoom', version: 1, label: 'Page Zoom', inputs: [
    { name: 'zoomLevel', valueType: 'integer', required: true, maximumLength: null, minimumInteger: 25, maximumInteger: 200,
      displayLabel: 'Zoom level (%)', helpText: 'Set browser page zoom from 25% to 200%.', defaultValue: '100' },
  ] }
  transport.get.mockResolvedValue({ data: { ...capabilities, actions: [zoom] } })
  await render({ graphVersion: 2, entryNodeId: 'root', nodes: [{ id: 'root', type: 'sequence', children: [] }] })
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Page Zoom', exact: true })))
  await expect.poll(() => graph().nodes.length).toBe(2)
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Edit Page Zoom', exact: true })))
  await act(async () => userEvent.fill(page.getByRole('spinbutton', { name: 'Zoom level (%) (required)' }), '80'))
  expect(graph().nodes.find(item => item.actionType === zoom.actionType)?.zoomLevel).toBe(80)
  await act(async () => userEvent.click(page.getByRole('button', { name: 'Reset to 100%' })))
  expect(graph().nodes.find(item => item.actionType === zoom.actionType)?.zoomLevel).toBe(100)
  expect(window.visualViewport?.scale ?? 1).toBe(1)
})
