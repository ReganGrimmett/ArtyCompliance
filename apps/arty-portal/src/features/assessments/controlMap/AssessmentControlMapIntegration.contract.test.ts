import { describe, expect, it } from 'vitest'
import boundary from './AssessmentControlMapWorkspaceBoundary.tsx?raw'
import requirements from '../components/workspace/AssessmentRequirementsWorkspace.tsx?raw'
import objective from '../components/workspace/AssessmentObjectiveWorkspace.tsx?raw'
import shell from './AssessmentControlMapShell.tsx?raw'
import page from '../AssessmentWorkspacePage.tsx?raw'

describe('Orbital existing-workspace integration', () => {
  it('uses the canonical permission context and rekeys on resolved security-context changes', () => {
    expect(boundary).toContain('canAccessAssessmentWorkspaceSection')
    expect(boundary).toContain('artyPermissions.assessmentView')
    expect(boundary).toContain('context?.targetOrganizationId === organizationId')
    expect(page).toContain('AssessmentWorkspaceSession')
    expect(page).toContain('JSON.stringify([assessmentId, context])')
  })
  it('does not replace the route, Requirements component or editor on map opening', () => {
    expect(boundary).toContain('{children}')
    expect(boundary).not.toContain('window.location.assign')
    expect(boundary).not.toContain('window.location.href =')
    expect(boundary).not.toContain('useNavigate')
    expect(boundary).not.toContain('PopStateEvent')
  })
  it('registers the actual Requirements selection and navigation functions', () => {
    expect(requirements).toContain('controlMapBridge?.registerRequirements')
    expect(requirements).toContain('read: () => selection')
    expect(requirements).toContain('select: navigate')
    expect(requirements).toContain("url.searchParams.set('section', 'requirements')")
    expect(requirements).toContain('window.history.state')
  })
  it('flushes and checks real Objective dirty, failure, conflict and provider-note state', () => {
    expect(objective).toContain('prepareToLeaveForControlMap')
    expect(objective).toContain('registerLeaveGuard')
    expect(objective).toContain('await flushNarrative()')
    expect(objective).toContain('canLeaveAssessmentObjectiveForControlMap')
    expect(objective).toContain('narrativeDirty: hasNarrativeDraftChanges()')
    expect(objective).toContain('mutationFailed: mutationFailedRef.current')
    expect(objective).toContain('providerNotesSettled')
  })
  it('enables only implemented views and uses current Material UI slot props', () => {
    expect(boundary).toContain("availableVisualizations={['orbital', 'half-bubble', 'swimlane']}")
    expect(shell).toContain('!availableVisualizations.includes')
    expect(shell).toContain('disabled={!evidenceAvailable}')
    expect(shell).toContain('htmlInput:')
    expect(shell).not.toContain('inputProps={{')
  })
})
