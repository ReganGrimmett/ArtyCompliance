import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  buildArtifactWorkspaceRoute,
  getArtifactWorkspaceTabs,
  resolveArtifactWorkspaceTab,
} from './artifactWorkspaceRouteModel'

describe(
  'Artifact workspace route model',
  () => {
    it(
      'provides the complete non-automation workspace for manual Artifacts',
      () => {
        expect(
          getArtifactWorkspaceTabs(
            'Manual',
          ),
        ).toEqual([
          'overview',
          'control-mappings',
          'assessments-using',
          'details',
          'versions',
          'history',
        ])
      },
    )

    it(
      'adds Automation only for Automatic collection Artifacts',
      () => {
        expect(
          getArtifactWorkspaceTabs(
            'Automatic',
          ),
        ).toEqual([
          'overview',
          'control-mappings',
          'assessments-using',
          'details',
          'versions',
          'automation',
          'history',
        ])
      },
    )

    it(
      'fails closed when a Manual Artifact receives an Automation deep link',
      () => {
        expect(
          resolveArtifactWorkspaceTab(
            'automation',
            'Manual',
          ),
        ).toBe(
          'overview',
        )
      },
    )

    it(
      'permits the Automation deep link for Automatic collection',
      () => {
        expect(
          resolveArtifactWorkspaceTab(
            'automation',
            'Automatic',
          ),
        ).toBe(
          'automation',
        )
      },
    )

    it(
      'builds routes for all canonical workspace domains',
      () => {
        expect(
          buildArtifactWorkspaceRoute(
            'artifact-123',
            'control-mappings',
          ),
        ).toBe(
          '/artifacts/artifact-123?tab=control-mappings',
        )

        expect(
          buildArtifactWorkspaceRoute(
            'artifact-123',
            'history',
          ),
        ).toBe(
          '/artifacts/artifact-123?tab=history',
        )
      },
    )
  },
)
