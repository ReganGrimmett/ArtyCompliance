import {
  describe,
  expect,
  it,
} from 'vitest'

import landingSource
  from '../components/AssessmentLandingExperience.tsx?raw'

import headerSource
  from '../components/workspace/AssessmentWorkspaceHeader.tsx?raw'

import overviewSource
  from '../components/workspace/AssessmentWorkspaceOverview.tsx?raw'

import toolbarSource
  from '../components/workspace/AssessmentWorkspaceActionToolbar.tsx?raw'

describe(
  'assessment GUI lifecycle reconciliation',
  () => {
    it(
      'uses the approved primary assessment action labels',
      () => {
        expect(
          toolbarSource,
        ).toContain(
          'Start Assessment',
        )

        expect(
          toolbarSource,
        ).toContain(
          'Send to QA',
        )

        expect(
          toolbarSource,
        ).toContain(
          'Close Assessment',
        )

        expect(
          headerSource,
        ).toContain(
          'AssessmentDetailsLauncher',
        )

        expect(
          toolbarSource,
        ).not.toContain(
          'Continue Assessment',
        )

        expect(
          toolbarSource,
        ).not.toContain(
          'Review Status',
        )

        expect(
          toolbarSource,
        ).not.toContain(
          'View Evidence',
        )

        expect(
          toolbarSource,
        ).not.toContain(
          'Assessment Actions',
        )
      },
    )

    it(
      'removes the duplicate action row under Assessment Home',
      () => {
        expect(
          overviewSource,
        ).not.toContain(
          'AssessmentWorkspaceOverviewActions',
        )
      },
    )

    it(
      'removes redundant header navigation chips',
      () => {
        expect(
          headerSource,
        ).not.toContain(
          'Section:',
        )

        expect(
          headerSource,
        ).not.toContain(
          'Evidence Management',
        )

        expect(
          headerSource,
        ).not.toContain(
          'Documentation',
        )

        expect(
          headerSource,
        ).not.toContain(
          'Assessment History',
        )
      },
    )

    it(
      'uses prominent unboxed Large-card Score and Progress metrics',
      () => {
        expect(
          landingSource,
        ).toContain(
          'assessment-large-score-progress',
        )

        expect(
          landingSource,
        ).toContain(
          'assessment-large-score-value',
        )

        expect(
          landingSource,
        ).toContain(
          'assessment-large-progress-value',
        )

        expect(
          landingSource,
        ).toContain(
          "fontWeight: 800",
        )

        expect(
          landingSource,
        ).toContain(
          "border: '0 !important'",
        )
      },
    )
  },
)