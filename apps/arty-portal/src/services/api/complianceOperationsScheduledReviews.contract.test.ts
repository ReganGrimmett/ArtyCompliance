import {
  describe,
  expect,
  it,
} from 'vitest'

import source
  from './complianceOperationsScheduledReviews.ts?raw'

describe(
  'Scheduled Review API contract',
  () => {
    it(
      'uses canonical target-scoped reads',
      () => {
        expect(
          source,
        ).toContain(
          '/api/compliance-operations/targets/',
        )

        expect(
          source,
        ).toContain(
          '/scheduled-reviews?',
        )
      },
    )

    it(
      'requires canonical Scheduled Review view authority',
      () => {
        expect(
          source,
        ).toContain(
          'P.scheduledReviewsView',
        )

        expect(
          source,
        ).toContain(
          'getComplianceOperationsAccess(',
        )
      },
    )

    it(
      'revalidates the live workspace scope after network requests',
      () => {
        expect(
          source,
        ).toContain(
          'function assertLiveScope(',
        )

        expect(
          source,
        ).toContain(
          'complianceScopeKey(',
        )
      },
    )

    it(
      'fails closed for non-Organization mutation targets',
      () => {
        expect(
          source,
        ).toContain(
          "issued.target.kind !==\n    'Organization'",
        )

        expect(
          source,
        ).toContain(
          'requires an Organization target',
        )
      },
    )

    it(
      'intersects execute bulk and attest with subject certification authority',
      () => {
        expect(
          source,
        ).toContain(
          'canComplianceSubject(',
        )

        expect(
          source,
        ).toContain(
          'P.scheduledReviewsExecute',
        )

        expect(
          source,
        ).toContain(
          'P.scheduledReviewsBulkApprove',
        )

        expect(
          source,
        ).toContain(
          'P.scheduledReviewsAttest',
        )
      },
    )

    it(
      'uses the canonical item disposition endpoint',
      () => {
        expect(
          source,
        ).toContain(
          ')}/disposition',
        )
      },
    )

    it(
      'requires and bounds Exception reasons',
      () => {
        expect(
          source,
        ).toContain(
          'A reason is required for an Exception disposition.',
        )

        expect(
          source,
        ).toContain(
          'Scheduled Review reason cannot exceed 4000 characters.',
        )
      },
    )

    it(
      'accepts remediation only through validated Exception pair normalization',
      () => {
        expect(
          source,
        ).toContain(
          'function normalizeRemediationPair(',
        )

        expect(
          source,
        ).toContain(
          'linkedWorkKind:\n          remediation.kind',
        )

        expect(
          source,
        ).toContain(
          'linkedWorkId:\n          remediation.id',
        )

        expect(
          source,
        ).toContain(
          'Approved Scheduled Review items cannot carry Exception remediation.',
        )

        expect(
          source,
        ).toContain(
          'Exception remediation requires both a remediation type and record.',
        )
      },
    )
    it(
      'enforces canonical bulk bounds and duplicate rejection',
      () => {
        expect(
          source,
        ).toContain(
          'request.items.length >\n      100',
        )

        expect(
          source,
        ).toContain(
          'Bulk approval cannot contain duplicate Scheduled Review items.',
        )
      },
    )

    it(
      'requires a bounded explicit attestation statement',
      () => {
        expect(
          source,
        ).toContain(
          'An explicit attestation statement is required.',
        )

        expect(
          source,
        ).toContain(
          'Attestation statement cannot exceed 4000 characters.',
        )
      },
    )
  },
)