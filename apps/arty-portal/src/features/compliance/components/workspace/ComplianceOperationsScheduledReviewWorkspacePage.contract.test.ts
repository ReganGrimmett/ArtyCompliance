import {
  describe,
  expect,
  it,
} from 'vitest'

import source
  from './ComplianceOperationsScheduledReviewWorkspacePage.tsx?raw'

describe(
  'Scheduled Review queue workspace contract',
  () => {
    it(
      'loads the server-backed Scheduled Review queue',
      () => {
        expect(
          source,
        ).toContain(
          'getComplianceOperationsScheduledReviews(',
        )
      },
    )

    it(
      'binds request state to the live workspace scope',
      () => {
        expect(
          source,
        ).toContain(
          'complianceScopeKey(',
        )

        expect(
          source,
        ).toContain(
          'requestKey',
        )
      },
    )

    it(
      'cancels stale queue reads',
      () => {
        expect(
          source,
        ).toContain(
          'new AbortController()',
        )

        expect(
          source,
        ).toContain(
          'controller.abort()',
        )
      },
    )

    it(
      'exposes canonical governed filters',
      () => {
        for (
          const marker
          of [
            'Search scheduled reviews',
            'Assigned to me',
            'Overdue only',
            'Certification scope',
          ]
        ) {
          expect(
            source,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'exposes canonical server sort controls',
      () => {
        expect(
          source,
        ).toContain(
          'value="due"',
        )

        expect(
          source,
        ).toContain(
          'value="scheduled"',
        )

        expect(
          source,
        ).toContain(
          'value="updated"',
        )
      },
    )

    it(
      'renders permission-aware backend summary counts',
      () => {
        expect(
          source,
        ).toContain(
          'summary.assignedToCurrentUser',
        )

        expect(
          source,
        ).toContain(
          'summary.overdue',
        )
      },
    )

    it(
      'uses server pagination rather than local result slicing',
      () => {
        expect(
          source,
        ).toContain(
          '<TablePagination',
        )

        expect(
          source,
        ).toContain(
          'response.totalCount',
        )

        expect(
          source,
        ).not.toContain(
          '.slice(query',
        )
      },
    )

    it(
      'opens persistent Scheduled Review detail routes',
      () => {
        expect(
          source,
        ).toContain(
          '/compliance/scheduled-reviews/${encodeURIComponent(',
        )
      },
    )
  },
)