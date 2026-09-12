import {
  describe,
  expect,
  it,
} from 'vitest'

import apiSource from '../../../../services/api/frameworks.ts?raw'
import workspaceSource from './FrameworkWorkspacePage.tsx?raw'
import lifecycleSource from './FrameworkLifecycleSettings.tsx?raw'
import panelSource from './drilldown/FrameworkDeletionPanel.tsx?raw'
import legacySource from '../../FrameworksPage.tsx?raw'

describe(
  'Framework permanent deletion',
  () => {
    it(
      'uses server-authoritative deletion eligibility',
      () => {
        expect(apiSource)
          .toContain(
            'getFrameworkDeletionEligibility',
          )

        expect(apiSource)
          .toContain(
            '/deletion-eligibility',
          )

        expect(panelSource)
          .toContain(
            'getFrameworkDeletionEligibility',
          )
      },
    )

    it(
      'requires exact Framework code confirmation',
      () => {
        expect(panelSource)
          .toContain(
            'confirmation.trim()',
          )

        expect(panelSource)
          .toContain(
            'framework.code',
          )

        expect(panelSource)
          .toContain(
            'Exact match required.',
          )
      },
    )

    it(
      'shows downstream reference blockers',
      () => {
        for (
          const marker
          of [
            'assessmentCount',
            'organizationArtifactMappingCount',
            'semanticBridgeCount',
            'totalReferenceCount',
          ]
        ) {
          expect(panelSource)
            .toContain(
              marker,
            )
        }
      },
    )

    it(
      'only exposes permanent deletion from canonical Settings for authored organization configuration',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          '<FrameworkLifecycleSettings',
        )

        expect(
          workspaceSource,
        ).toContain(
          'canAdministerSelectedFramework',
        )

        expect(
          workspaceSource,
        ).toContain(
          "'OrganizationConfiguration'",
        )

        expect(
          workspaceSource,
        ).toContain(
          'framework.originOrganizationId ===',
        )

        expect(
          workspaceSource,
        ).toContain(
          'activeAuthoringOrganizationId',
        )

        expect(
          lifecycleSource,
        ).toContain(
          '<FrameworkDeletionPanel',
        )

        expect(
          lifecycleSource,
        ).toContain(
          'data-testid="organization-framework-settings"',
        )
      },
    )
    it(
      'suppresses the duplicate embedded builder delete action',
      () => {
        expect(legacySource)
          .toContain(
            '!embedded && canDeleteUnusedFramework',
          )
      },
    )
  },
)