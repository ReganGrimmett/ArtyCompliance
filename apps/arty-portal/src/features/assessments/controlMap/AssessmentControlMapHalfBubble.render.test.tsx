import { describe, expect, it } from 'vitest'
import { renderToStaticMarkup } from 'react-dom/server'
import AssessmentControlMapDiagram from './AssessmentControlMapDiagram'
import { createAssessmentControlMapPresentationState } from './assessmentControlMapState'
import type { AssessmentControlMapPresentationState } from './assessmentControlMapState'
import { testProjection } from './assessmentControlMapTestFixtures'
import diagramSource from './AssessmentControlMapDiagram.tsx?raw'
import boundarySource from './AssessmentControlMapWorkspaceBoundary.tsx?raw'

function markup(overrides: Partial<AssessmentControlMapPresentationState> = {}) {
  const p = testProjection()
  return renderToStaticMarkup(<AssessmentControlMapDiagram projection={p}
    presentation={{ ...createAssessmentControlMapPresentationState(null), visualization: 'half-bubble', level: 'controls', ...overrides }}
    nowUtc={0} evidenceAvailable onFocusFamily={() => undefined} onFocusControl={() => undefined}
    onPreviewControl={() => undefined} onSelectControl={() => undefined}
    onNavigate={() => undefined} onLevelChange={() => undefined} />)
}
describe('Half Bubble rendered integration', () => {
  it('renders the second visualization within the same shared diagram', () => {
    expect(markup()).toContain('assessment-control-map-half-bubble-canvas')
    expect(markup()).not.toContain('assessment-control-map-orbital-canvas')
    expect(boundarySource).toContain('<AssessmentControlMapDiagram')
    expect(boundarySource).toContain("availableVisualizations={['orbital', 'half-bubble', 'swimlane']}")
  })
  it('renders only Control identifiers in Control bubble text with canonical accessible labels', () => {
    const html = markup()
    expect(html).toContain('>3.1.1</tspan>')
    expect(html).toContain('>3.3.1</tspan>')
    expect(html).toContain('Authorized system access')
    expect(html).toContain('tabindex="0"')
  })
  it('renders clickable outside Domain labels rather than decorative family headings', () => {
    const html = markup()
    expect(html).toContain('Focus Domain AC Access Control')
    expect(html).toContain('Half Bubble Domains key')
    expect(html).toContain('data-domain-arc="family-ac"')
  })
  it('renders the selected Domain alone with a full-view return action', () => {
    const html = markup({ focusedFamilyAssessmentNodeId: 'family-ac' })
    expect(html).not.toContain('data-node-id="control-331"')
    expect(html).toContain('data-node-id="control-311"')
    expect(html).toContain('All Controls')
  })
  it('keeps the same preview component and Evidence patterns in Both mode', () => {
    const html = markup({ displayMode: 'both', focusedControlAssessmentNodeId: 'control-311' })
    expect(html).toContain('data-preview-control-id="control-311"')
    expect(html).toContain('Go to Objectives')
    expect(html).toContain('Under Review')
    expect(html).toContain('<pattern')
    expect(diagramSource).toContain('<AssessmentControlMapPreview key={preview.assessmentFrameworkNodeId}')
  })
  it('respects reduced motion and provides the shared mobile hierarchy', () => {
    expect(diagramSource).toContain('(prefers-reduced-motion: reduce)')
    expect(diagramSource).toContain("reducedMotion ? 'none'")
    expect(diagramSource).toContain('Assessment hierarchy for small screens')
    expect(diagramSource).not.toContain('dangerouslySetInnerHTML')
  })
})

describe('Half Bubble stable render contract', () => {
  it('offers distinct Domain and Assessment status encodings with an explicit legend', () => {
    const html = markup()
    expect(html).toContain('data-color-encoding="domain"')
    expect(html).toContain('Domain colors')
    expect(html).toContain('Assessment status colors')
    expect(html).toContain('Fill: Domain. Small dot: Assessment status.')
  })
  it('renders a canonical status indicator separately from Domain color', () => {
    expect(markup()).toContain('data-status-dot="true"')
    expect(markup()).toContain('data-domain-swatch="family-ac"')
    expect(markup()).toContain('data-domain-swatch="family-au"')
  })
  it('uses stable hit targets and a pointer-transparent enlargement layer', () => {
    expect(markup()).toContain('data-node-hit-target="true"')
    expect(diagramSource).toContain('pointerEvents="none" data-testid="control-map-hover-lens"')
    expect(diagramSource).not.toContain('activeKey === node.key ? emphasis(node) : 1')
  })
  it('uses typed arc geometry and reserved scrollbars without whole-page focus scrolling', () => {
    expect(diagramSource).toContain('useMemo<ControlMapCanvasLayout>')
    expect(diagramSource).not.toContain("'arcs' in layout")
    expect(diagramSource).not.toContain('scrollIntoView')
    expect(diagramSource).toContain("overflow: 'scroll'")
    expect(diagramSource).toContain('controlMapCameraKey(layout)')
  })
})
