import {
  describe,
  expect,
  it,
} from 'vitest'

import landing from '../components/AssessmentLandingExperience.tsx?raw'
import details from '../components/details/AssessmentDetailsPage.tsx?raw'
import header from '../components/workspace/AssessmentWorkspaceHeader.tsx?raw'
import overview from '../components/workspace/AssessmentWorkspaceOverview.tsx?raw'

describe(
  'assessment UX reconciliation',
  () => {
    it(
      'does not repeat Organization in landing rows or cards',
      () => {
        expect(
          landing,
        ).not.toContain(
          'organizationLabel',
        )
      },
    )

    it(
      'keeps Large-card Score and Progress in the horizontal metric container',
      () => {
        expect(
          landing,
        ).toContain(
          'assessment-large-score-progress',
        )

        expect(
          landing,
        ).toContain(
          'direction="row"',
        )
      },
    )

    it(
      'places lifecycle and Details actions in the workspace header',
      () => {
        expect(
          header,
        ).toContain(
          'assessment-header-actions',
        )

        expect(
          header,
        ).toContain(
          '<AssessmentWorkspaceActionToolbar />',
        )

        expect(
          header,
        ).toContain(
          '<AssessmentDetailsLauncher />',
        )

        expect(
          overview,
        ).not.toContain(
          'AssessmentDetailsLauncher',
        )
      },
    )

    it(
      'mounts Organization Points of Contact in Assessment Details',
      () => {
        expect(
          details,
        ).toContain(
          '<AssessmentPointOfContactPanel',
        )
      },
    )
  },
)