import { describe, expect, it } from 'vitest'
import type { AuthoringAction, GraphNode } from './artimationGraphModel'
import { normalizeLegacyBrowserStep, projectLegacyBrowserStep } from './artimationSemanticCompatibility'

const action = (version: number, primary: boolean): AuthoringAction => ({
  actionType: 'browser.screenshot', version, label: 'Screenshot', category: 'Browser', requiredPermission: null,
  supportedRunnerTypes: ['Web'], serviceTypePrefixes: [], riskClassification: 'ReadOnly', isAuthorable: true,
  enabledForPublication: true, availabilityReason: null, maximumTimeoutSeconds: 300, isPrimaryAuthoring: primary,
  inputs: version === 5 ? [
    { name: 'capture', valueType: 'string', required: false, maximumLength: 260, minimumInteger: null, maximumInteger: null },
    { name: 'captureMode', valueType: 'string', required: true, maximumLength: 32, minimumInteger: null, maximumInteger: null, defaultValue: 'Visible application window' },
    { name: 'area', valueType: 'string', required: false, maximumLength: 512, minimumInteger: null, maximumInteger: null },
  ] : [],
  outputs: [{ name: 'file', valueType: 'screenshot', required: true }],
})

const legacy = action(4, false)
const current = action(5, true)
const node = (values: Partial<GraphNode> = {}): GraphNode => ({
  id: 'capture', type: 'action', actionType: 'browser.screenshot', actionVersion: 4,
  fileName: 'Entra Device Settings.png', ...values,
})

describe('legacy screenshot compatibility', () => {
  it.each([
    [{ fullPage: false }, 'Visible application window'],
    [{ fullPage: true }, 'Full page'],
    [{ selector: 'text="Device settings"' }, 'Named area'],
  ])('projects old screenshot intent into the reusable current action', (legacyValues, expectedMode) => {
    const projection = projectLegacyBrowserStep(node(legacyValues), legacy, [legacy, current])

    expect(projection).not.toBeNull()
    expect(projection?.action.version).toBe(5)
    expect(projection?.values).toMatchObject({ capture: 'Entra Device Settings', captureMode: expectedMode })
  })

  it('normalizes to the current action without retaining legacy runtime fields', () => {
    const projection = projectLegacyBrowserStep(node({ fullPage: false }), legacy, [legacy, current])!

    const normalized = normalizeLegacyBrowserStep(node({ fullPage: false }), legacy, projection, 'captureMode', 'Full page')

    expect(normalized).toMatchObject({ actionType: 'browser.screenshot', actionVersion: 5, capture: 'Entra Device Settings', captureMode: 'Full page' })
    expect(normalized).not.toHaveProperty('fullPage')
    expect(normalized).not.toHaveProperty('fileName')
    expect(normalized).not.toHaveProperty('selector')
  })
})