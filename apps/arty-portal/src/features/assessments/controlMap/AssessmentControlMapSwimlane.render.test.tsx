import { describe, expect, it } from 'vitest'
import { renderToStaticMarkup } from 'react-dom/server'
import AssessmentControlMapDiagram from './AssessmentControlMapDiagram'
import { testProjection } from './assessmentControlMapTestFixtures'
import { createAssessmentControlMapPresentationState, type AssessmentControlMapPresentationState } from './assessmentControlMapState'
import boundary from './AssessmentControlMapWorkspaceBoundary.tsx?raw'
import swimlane from './AssessmentControlMapSwimlane.tsx?raw'

function markup(overrides: Partial<AssessmentControlMapPresentationState> = {}) {
  return renderToStaticMarkup(<AssessmentControlMapDiagram projection={testProjection()}
    presentation={{ ...createAssessmentControlMapPresentationState(null), visualization: 'swimlane', level: 'controls', ...overrides }}
    evidenceAvailable evidenceRequests={[]} nowUtc={0} onFocusFamily={() => undefined}
    onFocusControl={() => undefined} onPreviewControl={() => undefined} onSelectControl={() => undefined}
    onNavigate={() => undefined} onLevelChange={() => undefined} />)
}
describe('Swimlane shared-shell rendered contract', () => {
  it('renders the real lane matrix in the existing shared diagram', () => {
    expect(markup()).toContain('assessment-control-map-swimlane-canvas')
    expect(markup()).not.toContain('assessment-control-map-half-bubble-canvas')
    expect(boundary).toContain("availableVisualizations={['orbital', 'half-bubble', 'swimlane']}")
  })
  it('renders short single-line Control identifiers beneath accessible nodes', () => {
    const html = markup()
    expect(html).toContain('>3.1.1</span>')
    expect(html).toContain('data-swimlane-node="control-311"')
    expect(html).toContain('Control 3.1.1, Access Control')
  })
  it('renders Family summaries without inventing Evidence counts from status labels', () => {
    const html = markup({ level: 'families' })
    expect(html).toContain('data-swimlane-summary="family-ac"')
    expect(html).toContain('0 outstanding Evidence Requests')
    expect(html).not.toContain('data-swimlane-node="control-311"')
  })
  it('renders Objective groups while keeping canonical identities and status descriptions', () => {
    const html = markup({ level: 'objectives' })
    expect(html).toContain('data-swimlane-control-group="control-311"')
    expect(html).toContain('data-swimlane-node="objective-a"')
    expect(html).toContain('data-swimlane-node="objective-b"')
  })
  it('uses the existing full requirement preview and protected explicit actions', () => {
    const html = markup({ focusedControlAssessmentNodeId: 'control-311' })
    expect(html).toContain('data-preview-control-id="control-311"')
    expect(html).toContain('Go to Objectives')
    expect(swimlane).not.toContain('window.location')
    expect(swimlane).not.toContain('pushState')
    expect(swimlane).not.toContain('apiClient')
  })
  it('renders evidence patterns separately from selection and current-location rings', () => {
    const html = markup({ displayMode: 'both', focusedControlAssessmentNodeId: 'control-311' })
    expect(html).toContain('data-evidence-pattern=')
    expect(html).toContain('data-swimlane-selection-ring')
    expect(html).toContain('data-swimlane-current-ring')
    expect(swimlane).toContain('prefers-reduced-motion')
  })
  it('renders hostile canonical text as text and never as executable markup', () => {
    const p = testProjection()
    p.families[0]!.title = '<script>window.invalid=true</script>'
    const html = renderToStaticMarkup(<AssessmentControlMapDiagram projection={p}
      presentation={{ ...createAssessmentControlMapPresentationState(null), visualization: 'swimlane', level: 'controls' }}
      evidenceAvailable={false} nowUtc={0} onFocusFamily={() => undefined} onFocusControl={() => undefined}
      onPreviewControl={() => undefined} onNavigate={() => undefined} />)
    expect(html).not.toContain('<script>')
    expect(html).toContain('&lt;script&gt;')
  })
})
