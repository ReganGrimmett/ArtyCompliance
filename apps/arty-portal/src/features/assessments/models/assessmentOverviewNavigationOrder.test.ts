import {
  describe,
  expect,
  it,
} from 'vitest'

import containerSource
  from '../components/workspace/AssessmentWorkspaceContainer.tsx?raw'

import routerSource
  from '../components/workspace/AssessmentWorkspaceContentRouter.tsx?raw'

import overviewSource
  from '../components/workspace/AssessmentWorkspaceOverview.tsx?raw'

describe(
  'assessment Overview navigation placement',
  () => {
    it(
      'injects navigation into Overview instead of placing it after the entire Overview route',
      () => {
        expect(
          containerSource,
        ).toContain(
          'overviewNavigation={',
        )

        expect(
          containerSource,
        ).not.toContain(
          'assessment-overview-content-before-navigation',
        )
      },
    )

    it(
      'projects the Overview navigation through the content router',
      () => {
        expect(
          routerSource,
        ).toContain(
          'navigation={overviewNavigation}',
        )
      },
    )

    it(
      'renders the selector after the five Home cards and before downstream Overview panels',
      () => {
        const primaryResources =
          overviewSource.indexOf(
            'title="Assigned Primary Resources"',
          )

        const navigation =
          overviewSource.indexOf(
            '{navigation}',
          )

        const executionStatus =
          overviewSource.indexOf(
            '<AssessmentExecutionStatusPanel',
          )

        const history =
          overviewSource.indexOf(
            '<AssessmentHistoryPanel',
          )

        expect(
          primaryResources,
        ).toBeGreaterThanOrEqual(
          0,
        )

        expect(
          navigation,
        ).toBeGreaterThan(
          primaryResources,
        )

        expect(
          executionStatus,
        ).toBeGreaterThan(
          navigation,
        )

        expect(
          history,
        ).toBeGreaterThan(
          navigation,
        )
      },
    )

    it(
      'keeps navigation before routed content for non-Overview sections',
      () => {
        const alternate =
          containerSource.indexOf(
            ') : (',
          )

        const nonOverview =
          containerSource.slice(
            alternate,
          )

        expect(
          nonOverview.indexOf(
            '<AssessmentWorkspaceNavigation',
          ),
        ).toBeLessThan(
          nonOverview.indexOf(
            '<AssessmentWorkspaceErrorBoundary',
          ),
        )
      },
    )
  },
)