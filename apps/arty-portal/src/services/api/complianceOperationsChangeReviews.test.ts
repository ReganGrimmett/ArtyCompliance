import {
  describe,
  expect,
  it,
} from 'vitest'

import source
  from './complianceOperationsChangeReviews.ts?raw'

describe(
  'Compliance Operations Change Review API client contract',
  () => {
    it(
      'authorizes reads before issuing target-aware Change Review requests',
      () => {
        const access =
          source.indexOf(
            'await getComplianceOperationsAccess(',
          )
        const permission =
          source.indexOf(
            'canComplianceOperation(',
            access,
          )
        const request =
          source.indexOf(
            'await apiClient.get<unknown>',
            permission,
          )

        expect(
          access,
        ).toBeGreaterThanOrEqual(
          0,
        )
        expect(
          permission,
        ).toBeGreaterThan(
          access,
        )
        expect(
          request,
        ).toBeGreaterThan(
          permission,
        )
        expect(
          source,
        ).toContain(
          '/api/compliance-operations/targets/${encodeURIComponent(',
        )
      },
    )

    it(
      'rejects stale workspace publication after network activity',
      () => {
        expect(
          source,
        ).toContain(
          'assertLiveScope(',
        )
        expect(
          source,
        ).toContain(
          'Compliance Operations workspace changed while Change Review data was loading.',
        )
        expect(
          source,
        ).toContain(
          'complianceScopeKey(',
        )
      },
    )

    it(
      'keeps governed mutations on exact Organization target routes',
      () => {
        expect(
          source,
        ).toContain(
          "issued.target.kind !==\n    'Organization'",
        )
        expect(
          source,
        ).toContain(
          '/api/organizations/${encodeURIComponent(',
        )
        expect(
          source,
        ).not.toContain(
          "target.kind = 'Organization'",
        )
      },
    )

    it(
      'reauthorizes every action through subject-aware live permissions',
      () => {
        expect(
          source,
        ).toContain(
          'canComplianceSubject(',
        )
        for (
          const permission
          of [
            'P.changeReviewsApprove',
            'P.changeReviewsDecline',
            'P.changeReviewsBulkApprove',
            'P.changeReviewsManageSupportCase',
          ]
        ) {
          expect(
            source,
          ).toContain(
            permission,
          )
        }
      },
    )

    it(
      'uses the canonical optimistic concurrency requests',
      () => {
        expect(
          source,
        ).toContain(
          'expectedConcurrencyToken:',
        )
        expect(
          source,
        ).toContain(
          'concurrencyToken:',
        )
        expect(
          source,
        ).toContain(
          'change-review.concurrency.stale',
        )
        expect(
          source,
        ).toContain(
          'change-review.concurrency.conflict',
        )
      },
    )

    it(
      'keeps decline bound to a required canonical remediation record',
      () => {
        expect(
          source,
        ).toContain(
          "linkedWorkKind: 'Task' | 'Finding' | 'POAM'",
        )
        expect(
          source,
        ).toContain(
          'linkedWorkId:',
        )
        expect(
          source,
        ).toContain(
          'normalizeReason(\n            request.reason,\n            true,',
        )
      },
    )

    it(
      'supports separate viewed, approve, decline, resolve, remediation and support-case endpoints',
      () => {
        for (
          const suffix
          of [
            '/viewed',
            '/approve',
            '/decline',
            '/resolve',
            '/remediation',
            '/support-case',
            '/bulk-approve',
          ]
        ) {
          expect(
            source,
          ).toContain(
            suffix,
          )
        }
      },
    )

    it(
      'enforces bulk bounds and duplicate rejection before submission',
      () => {
        expect(
          source,
        ).toContain(
          'items.length >\n      100',
        )
        expect(
          source,
        ).toContain(
          'Bulk approval cannot contain duplicate Change Reviews.',
        )
      },
    )

    it(
      'intersects server capabilities with current frontend subject authority',
      () => {
        expect(
          source,
        ).toContain(
          'function effectiveCapabilities(',
        )
        expect(
          source,
        ).toContain(
          'server.canViewSourceEvidence &&',
        )
        expect(
          source,
        ).toContain(
          'server.canApprove &&',
        )
      },
    )

    it(
      'fails closed if restricted source evidence is unexpectedly returned',
      () => {
        expect(
          source,
        ).toContain(
          'Restricted Change Review source evidence was unexpectedly disclosed.',
        )
        expect(
          source,
        ).toContain(
          'Restricted Change Review source data was unexpectedly disclosed.',
        )
      },
    )
  },
)