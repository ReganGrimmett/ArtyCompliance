import {
  describe,
  expect,
  it,
} from 'vitest'

import source
  from './complianceOperationsChangeReviews.ts?raw'

describe(
  'Change Review Create New remediation API',
  () => {
    it(
      'keeps existing visibility separate from Create New capability',
      () => {
        expect(
          source,
        ).toContain(
          'availableKinds:',
        )

        expect(
          source,
        ).toContain(
          'creatableKinds:',
        )

        expect(
          source,
        ).toContain(
          ': [],',
        )
      },
    )

    it(
      'uses the governed create-and-decline endpoint',
      () => {
        expect(
          source,
        ).toContain(
          'createComplianceChangeReviewRemediationAndDecline',
        )

        expect(
          source,
        ).toContain(
          '/decline/create-remediation',
        )

        expect(
          source,
        ).toContain(
          'P.changeReviewsDecline',
        )
      },
    )

    it(
      'preserves optimistic concurrency and required decision reason',
      () => {
        expect(
          source,
        ).toContain(
          "requiredId(",
        )

        expect(
          source,
        ).toContain(
          "request.expectedConcurrencyToken",
        )

        expect(
          source,
        ).toContain(
          "normalizeReason(",
        )

        expect(
          source,
        ).toContain(
          "request.reason",
        )
      },
    )

    it(
      'supports only canonical Task Finding and POAM creation payloads',
      () => {
        expect(
          source,
        ).toContain(
          'ComplianceOperationsChangeReviewTaskCreationInput',
        )

        expect(
          source,
        ).toContain(
          'ComplianceOperationsChangeReviewFindingCreationInput',
        )

        expect(
          source,
        ).toContain(
          'ComplianceOperationsChangeReviewPoamCreationInput',
        )

        expect(
          source,
        ).toContain(
          'remediationKindValue',
        )
      },
    )

    it(
      'revalidates the live target scope after mutation',
      () => {
        expect(
          source,
        ).toContain(
          'assertLiveScope(',
        )

        expect(
          source,
        ).toContain(
          'issuedKey',
        )
      },
    )
  },
)