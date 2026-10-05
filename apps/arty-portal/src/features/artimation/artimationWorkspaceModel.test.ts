import { describe, expect, it } from 'vitest'
import { artyPermissions as P } from '../../auth/permissions'
import { navigationForPermissions, primaryNavigation } from '../../app/navigation'
import { canEnterArtimation, canReadArtimationOverview, legacyArtimationDestination } from './artimationWorkspaceModel'

describe('Artimation workspace authority and routing', () => {
  it('uses granular permissions and rejects legacy or absent authority', () => {
    expect(canEnterArtimation([])).toBe(false)
    expect(canEnterArtimation(['artimation.view'])).toBe(false)
    expect(canEnterArtimation([P.artimationScriptView])).toBe(true)
    expect(canReadArtimationOverview([P.artimationAutomationView])).toBe(false)
    expect(canReadArtimationOverview([P.artimationAutomationView, P.artifactView])).toBe(true)
  })
  it('retains one Compliance primary navigation for Artimation-only users', () => {
    const paths = navigationForPermissions(primaryNavigation, [P.artimationRunsView]).map(item => item.path)
    expect(paths).toContain('/compliance')
    expect(paths.some(path => path.includes('artimation'))).toBe(false)
    expect(paths.filter(path => path === '/compliance')).toHaveLength(1)
  })
  it('preserves legacy deep links, search and fragment', () => {
    expect(legacyArtimationDestination('/artimation', '?filter=active', '#overview')).toBe('/compliance/artimation?filter=active#overview')
    expect(legacyArtimationDestination('/artimation/automations')).toBe('/compliance/artimation/automations')
  })
})