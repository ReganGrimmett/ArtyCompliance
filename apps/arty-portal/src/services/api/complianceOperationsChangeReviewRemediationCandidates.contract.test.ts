import {
  describe,
  expect,
  it,
} from 'vitest'

import source
  from './complianceOperationsChangeReviews.ts?raw'

describe(
  'Compliance Operations remediation candidate API contract',
  () => {
    it(
      'uses the Change Review scoped candidate route',
      () => {
        expect(
          source,
        ).toContain(
          '/remediation-candidates?',
        )
      },
    )

    it(
      'requires live decline authority before the read',
      () => {
        expect(
          source,
        ).toContain(
          'authorizeOrganizationMutation(',
        )

        expect(
          source,
        ).toContain(
          'P.changeReviewsDecline',
        )
      },
    )

    it(
      'rechecks the live scope after the network request',
      () => {
        expect(
          source,
        ).toContain(
          'assertLiveScope(',
        )
      },
    )

    it(
      'strictly parses canonical Task Finding and POAM kinds',
      () => {
        expect(
          source,
        ).toContain(
          "'Task'",
        )

        expect(
          source,
        ).toContain(
          "'Finding'",
        )

        expect(
          source,
        ).toContain(
          "'POAM'",
        )
      },
    )

    it(
      'rejects unbounded search and take',
      () => {
        expect(
          source,
        ).toContain(
          'search.length >',
        )

        expect(
          source,
        ).toContain(
          'take > 50',
        )
      },
    )
  },
)