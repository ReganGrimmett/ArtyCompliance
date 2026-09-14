import { describe, expect, it } from 'vitest'
import { renderToStaticMarkup } from 'react-dom/server'
import { createTheme, ThemeProvider } from '@mui/material'
import AssessmentControlMapFilters from './AssessmentControlMapFilters'
import { buildAssessmentControlMapProjection } from './assessmentControlMapModel'
import { createAssessmentControlMapPresentationState } from './assessmentControlMapState'
import { testExecution } from './assessmentControlMapTestFixtures'

function render(available: boolean, value: 'any' | 'has' | 'none' = 'any', legacy = false) {
  const execution = testExecution()
  if (!legacy) {
    execution.canViewOpenWorkItems = available
    execution.openWorkItemViewPermission = 'fixture.canonical.task.read'
    execution.nodes = execution.nodes.map(node => ({ ...node, openWorkItemCount: available ? 0 : null }))
  }
  const projection = buildAssessmentControlMapProjection({
    organizationId: 'org-1', assessmentId: 'assessment-1', execution, openTasksPermitted: available,
  })
  return renderToStaticMarkup(<ThemeProvider theme={createTheme()}>
    <AssessmentControlMapFilters projection={projection}
      value={{ ...createAssessmentControlMapPresentationState(null).filters, openTasks: value }}
      assessorLabels={new Map()} evidenceAvailable={true} onChange={() => {}} onClose={() => {}} />
  </ThemeProvider>)
}
describe('Open-task filter capability and labeling', () => {
  it('labels the filter Open tasks rather than presenting all Tasks as open', () => {
    const html = render(true)
    expect(html).toContain('Open tasks')
    expect(html).toContain('canonical completion state')
    expect(html).not.toContain('Tasks uses the existing Objective work-item count')
  })
  it('renders the explicit Has open tasks selection', () => {
    expect(render(true, 'has')).toContain('Has open tasks')
  })
  it('renders a known-zero selection without claiming a total task count', () => {
    expect(render(true, 'none')).toContain('No open tasks')
  })
  it('disables unavailable task filtering and explains that unknown is not zero', () => {
    const html = render(false)
    expect(html).toContain('aria-disabled="true"')
    expect(html).toContain('Unknown is not zero')
    expect(html).toContain('Clear filters')
  })
  it('keeps an unsupported legacy snapshot explicit and permits clearing saved filters', () => {
    const html = render(false, 'has', true)
    expect(html).toContain('Open-task data is unavailable')
    expect(html).toContain('aria-disabled="true"')
    expect(html).toContain('Has open tasks')
    expect(html).toContain('Clear filters')
  })
})
