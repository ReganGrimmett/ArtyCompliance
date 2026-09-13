import { describe, expect, it } from 'vitest'
import { renderToStaticMarkup } from 'react-dom/server'
import AssessmentControlMapOrbital from './AssessmentControlMapOrbital'
import { createAssessmentControlMapPresentationState } from './assessmentControlMapState'
import { testProjection } from './assessmentControlMapTestFixtures'

describe('Orbital rendered structure', () => {
  function markup(preview = false, both = false, maliciousTitle = false) {
    const projection = testProjection()
    if (maliciousTitle) projection.objectives.find(item => item.assessmentFrameworkNodeId === 'objective-a')!.title = '<img src=x onerror=alert(1)>'
    const presentation = createAssessmentControlMapPresentationState(preview ? projection.currentLocation : null)
    if (preview) {
      presentation.level = 'controls'
      presentation.focusedFamilyAssessmentNodeId = 'family-ac'
    }
    if (both) presentation.displayMode = 'both'
    return renderToStaticMarkup(<AssessmentControlMapOrbital projection={projection} presentation={presentation}
      evidenceAvailable nowUtc={Date.parse('2026-09-13T12:00:00Z')}
      onFocusFamily={() => undefined} onFocusControl={() => undefined}
      onPreviewControl={() => undefined} onNavigate={() => undefined} />)
  }
  it('renders real keyboard-accessible hierarchy nodes', () => {
    const html = markup()
    expect(html).toContain('data-node-kind="framework"')
    expect(html).toContain('data-node-id="family-ac"')
    expect(html).not.toContain('data-node-kind="control"')
    expect(html).not.toContain('data-node-kind="objective"')
    expect(html).toContain('tabindex="0"')
  })
  it('renders all Objectives for the active preview without truncating the list', () => {
    const html = markup(true)
    expect(html).toContain('Identify authorized users')
    expect(html).toContain('Limit permitted transactions')
    expect(html).toContain('Go to Objectives')
    expect(html).toContain('aria-current="location"')
  })
  it('renders the Evidence pattern legend in Both mode', () => {
    const html = markup(true, true)
    expect(html).toContain('Pattern: outstanding Evidence Request status.')
    expect(html).toContain('Under Review')
    expect(html).toContain('<pattern')
  })
  it('escapes canonical text rather than interpreting it as HTML', () => {
    const html = markup(true, false, true)
    expect(html).toContain('&lt;img')
    expect(html).not.toContain('<img src=x')
  })
})
