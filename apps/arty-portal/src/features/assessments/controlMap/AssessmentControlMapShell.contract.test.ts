import {
  describe,
  expect,
  it,
} from 'vitest'

import shellSource
  from './AssessmentControlMapShell.tsx?raw'

describe(
  'Assessment Control Map shared shell',
  () => {
    it(
      'uses a modal overlay instead of navigating away from the Assessment',
      () => {
        expect(
          shellSource,
        ).toContain(
          '<Dialog',
        )

        expect(
          shellSource,
        ).toContain(
          'onClose={',
        )

        expect(
          shellSource,
        ).not.toContain(
          'useNavigate',
        )

        expect(
          shellSource,
        ).not.toContain(
          '<Link',
        )
      },
    )

    it(
      'shows the Framework identity supplied by the current Assessment projection',
      () => {
        expect(
          shellSource,
        ).toContain(
          'projection.scope.frameworkName',
        )

        expect(
          shellSource,
        ).toContain(
          'projection.scope.frameworkLevel',
        )

        expect(
          shellSource,
        ).toContain(
          'projection.scope.frameworkRevision',
        )

        expect(
          shellSource,
        ).not.toContain(
          'services/api/frameworks',
        )
      },
    )

    it(
      'provides interactive Families Controls and Sub Objectives metrics',
      () => {
        for (
          const marker
          of [
            'label="Families"',
            'label="Controls"',
            'label="Sub Objectives"',
            "onLevelChange(",
            "'families'",
            "'controls'",
            "'objectives'",
          ]
        ) {
          expect(
            shellSource,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'provides all three approved visualization selectors',
      () => {
        expect(
          shellSource,
        ).toContain(
          'value="orbital"',
        )

        expect(
          shellSource,
        ).toContain(
          'value="half-bubble"',
        )

        expect(
          shellSource,
        ).toContain(
          'value="swimlane"',
        )

        expect(
          shellSource,
        ).toContain(
          'onVisualizationChange',
        )
      },
    )

    it(
      'provides Trending Evidence and Both display modes',
      () => {
        for (
          const value
          of [
            'value="trending"',
            'value="evidence"',
            'value="both"',
          ]
        ) {
          expect(
            shellSource,
          ).toContain(
            value,
          )
        }
      },
    )

    it(
      'owns search filters current location and Assessment Objective navigation',
      () => {
        expect(
          shellSource,
        ).toContain(
          'Search families, controls, or objectives...',
        )

        expect(
          shellSource,
        ).toContain(
          'activeFilterCount',
        )

        expect(
          shellSource,
        ).toContain(
          'Current:',
        )

        expect(
          shellSource,
        ).toContain(
          'View Assessment Objectives',
        )
      },
    )

    it(
      'provides map-only zoom and reset controls',
      () => {
        expect(
          shellSource,
        ).toContain(
          'presentation.zoomPercent',
        )

        expect(
          shellSource,
        ).toContain(
          'onZoomChange',
        )

        expect(
          shellSource,
        ).toContain(
          'Reset View',
        )

        expect(
          shellSource,
        ).toContain(
          'Fit Control Map to view',
        )
      },
    )

    it(
      'implements deliberate responsive and reduced-motion behavior',
      () => {
        expect(
          shellSource,
        ).toContain(
          "'(max-width:599px)'",
        )

        expect(
          shellSource,
        ).toContain(
          "'(prefers-reduced-motion: reduce)'",
        )

        expect(
          shellSource,
        ).toContain(
          "'min(92vw,1760px)'",
        )

        expect(
          shellSource,
        ).toContain(
          "'min(90vh,1100px)'",
        )
      },
    )
  },
)