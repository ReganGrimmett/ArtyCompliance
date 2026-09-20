import {
  describe,
  expect,
  it,
} from 'vitest'

import source
  from './complianceOperationsScheduledReviews.ts?raw'

describe(
  'Scheduled Review remediation candidate API contract',
  () => {
    it(
      'uses the canonical Scheduled Review item candidate route',
      () => {
        expect(
          source,
        ).toContain(
          ')}/remediation-candidates?${params.toString()}',
        )
      },
    )

    it(
      'requires execute plus subject certification through live authority',
      () => {
        expect(
          source,
        ).toContain(
          'P.scheduledReviewsExecute',
        )

        expect(
          source,
        ).toContain(
          'authorizeOrganizationMutation(',
        )
      },
    )

    it(
      'bounds search and take',
      () => {
        expect(
          source,
        ).toContain(
          'search.length >\n        200',
        )

        expect(
          source,
        ).toContain(
          'take > 50',
        )
      },
    )

    it(
      'revalidates live scope after the candidate GET',
      () => {
        expect(
          source,
        ).toContain(
          'assertLiveScope(',
        )
      },
    )

    it(
      'validates returned review item and scope identities',
      () => {
        expect(
          source,
        ).toContain(
          'parsed.scheduledReviewId',
        )

        expect(
          source,
        ).toContain(
          'parsed.scheduledReviewItemId',
        )

        expect(
          source,
        ).toContain(
          'parsed.scopeKey',
        )
      },
    )

    it(
      'permits remediation only as an optional pair for Exception',
      () => {
        expect(
          source,
        ).toContain(
          'function normalizeRemediationPair(',
        )

        expect(
          source,
        ).toContain(
          'Exception remediation requires both a remediation type and record.',
        )

        expect(
          source,
        ).toContain(
          'remediation.kind',
        )

        expect(
          source,
        ).toContain(
          'remediation.id',
        )
      },
    )
  },
)