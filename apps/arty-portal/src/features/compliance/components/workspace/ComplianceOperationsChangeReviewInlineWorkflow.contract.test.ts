import {
  describe,
  expect,
  it,
} from 'vitest'

import queueSource
  from './ComplianceOperationsChangeReviewWorkspacePage.tsx?raw'

import dialogSource
  from './ComplianceOperationsChangeReviewInlineActionDialog.tsx?raw'

describe(
  'Compliance Operations Change Review inline workflow',
  () => {
    it(
      'adds row-level decision commands to the persistent Change Review queue',
      () => {
        expect(
          queueSource,
        ).toContain(
          'STEP240OBR34D_INLINE_ROW_ACTIONS',
        )

        expect(
          queueSource,
        ).toContain(
          'Approve',
        )

        expect(
          queueSource,
        ).toContain(
          'Decline',
        )
      },
    )

    it(
      'gates row decisions on server-derived row capabilities and Organization target',
      () => {
        expect(
          queueSource,
        ).toContain(
          '.canApprove',
        )

        expect(
          queueSource,
        ).toContain(
          '.canDecline',
        )

        expect(
          queueSource,
        ).toContain(
          "item.status ===",
        )

        expect(
          queueSource,
        ).toContain(
          'organizationTarget',
        )
      },
    )

    it(
      'prevents inline controls from triggering row navigation',
      () => {
        expect(
          queueSource,
        ).toContain(
          'event.stopPropagation()',
        )

        expect(
          queueSource,
        ).toContain(
          '`${inlineAction.kind}:${inlineAction.item.id}`',
        )

        expect(
          dialogSource,
        ).not.toContain(
          'useNavigate(',
        )

        expect(
          dialogSource,
        ).not.toContain(
          'navigate(',
        )
      },
    )

    it(
      'submits approval through the canonical concurrency-protected API',
      () => {
        expect(
          dialogSource,
        ).toContain(
          'approveComplianceChangeReview(',
        )

        expect(
          dialogSource,
        ).toContain(
          'expectedConcurrencyToken:',
        )

        expect(
          dialogSource,
        ).toContain(
          'item.concurrencyToken',
        )
      },
    )

    it(
      'requires canonical remediation and reason for inline decline',
      () => {
        expect(
          dialogSource,
        ).toContain(
          'declineComplianceChangeReview(',
        )

        expect(
          dialogSource,
        ).toContain(
          '<ComplianceOperationsChangeReviewRemediationPicker',
        )

        expect(
          dialogSource,
        ).toContain(
          'A reason is required when declining a Change Review.',
        )

        expect(
          dialogSource,
        ).toContain(
          'linkedWorkKind:',
        )

        expect(
          dialogSource,
        ).toContain(
          'linkedWorkId:',
        )
      },
    )

    it(
      'preserves bounded canonical bulk approval independently of row actions',
      () => {
        expect(
          queueSource,
        ).toContain(
          'bulkApproveComplianceChangeReviews(',
        )

        expect(
          queueSource,
        ).toContain(
          '.canBulkApprove',
        )

        expect(
          queueSource,
        ).toContain(
          'next.size >=',
        )

        expect(
          queueSource,
        ).toContain(
          '100',
        )
      },
    )

    it(
      're-reads the server queue after a successful inline decision',
      () => {
        expect(
          queueSource,
        ).toContain(
          'STEP240OBR34D_MUTATION_REFRESH',
        )

        expect(
          queueSource,
        ).toContain(
          'setRefreshVersion(',
        )

        expect(
          queueSource,
        ).toContain(
          'next.delete(',
        )
      },
    )
  },
)