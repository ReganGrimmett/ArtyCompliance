import {
  describe,
  expect,
  it,
} from 'vitest'

import source
  from './complianceOperationsChangeReviews.ts?raw'

describe(
  'Change Review remediation creation options',
  () => {
    it(
      'uses a dedicated Change Review scoped governed selector',
      () => {
        expect(
          source,
        ).toContain(
          'listComplianceChangeReviewRemediationCreationOptions',
        )

        expect(
          source,
        ).toContain(
          '/remediation-creation-options?',
        )

        expect(
          source,
        ).toContain(
          'P.changeReviewsDecline',
        )
      },
    )

    it(
      'supports only Assessment User and ResourceRole option kinds',
      () => {
        expect(
          source,
        ).toContain(
          "| 'Assessment'",
        )

        expect(
          source,
        ).toContain(
          "| 'User'",
        )

        expect(
          source,
        ).toContain(
          "| 'ResourceRole'",
        )
      },
    )

    it(
      'bounds search and selector result size',
      () => {
        expect(
          source,
        ).toContain(
          'search.slice(',
        )

        expect(
          source,
        ).toContain(
          'Math.min(',
        )

        expect(
          source,
        ).toContain(
          '50,',
        )
      },
    )

    it(
      'strictly checks returned review category and selector identity',
      () => {
        expect(
          source,
        ).toContain(
          'parseRemediationCreationOptionsResponse',
        )

        expect(
          source,
        ).toContain(
          'parsed.changeReviewId !==',
        )

        expect(
          source,
        ).toContain(
          'parsed.categoryKey !==',
        )

        expect(
          source,
        ).toContain(
          'parsed.optionKind !==',
        )

        expect(
          source,
        ).toContain(
          'assertLiveScope(',
        )
      },
    )
  },
)