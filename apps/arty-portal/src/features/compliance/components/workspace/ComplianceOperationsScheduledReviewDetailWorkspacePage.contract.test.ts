import {
  describe,
  expect,
  it,
} from 'vitest'

import source
  from './ComplianceOperationsScheduledReviewDetailWorkspacePage.tsx?raw'

describe(
  'Scheduled Review detail execution workspace contract',
  () => {
    it(
      'loads the canonical server-backed detail projection',
      () => {
        expect(
          source,
        ).toContain(
          'getComplianceOperationsScheduledReviewDetail(',
        )
      },
    )

    it(
      'keeps governed mutations Organization-target only',
      () => {
        expect(
          source,
        ).toContain(
          "activeScope?.target.kind ===\n    'Organization'",
        )
      },
    )

    it(
      'gates item decisions by the execute capability',
      () => {
        expect(
          source,
        ).toContain(
          '.canExecute',
        )

        expect(
          source,
        ).toContain(
          'canExecute &&',
        )
      },
    )

    it(
      'uses only Approved and Exception terminal decisions',
      () => {
        expect(
          source,
        ).toContain(
          "'Approved'",
        )

        expect(
          source,
        ).toContain(
          "'Exception'",
        )

        expect(
          source,
        ).not.toContain(
          "'NotApplicable'",
        )
      },
    )

    it(
      'requires an Exception reason',
      () => {
        expect(
          source,
        ).toContain(
          "!reason.trim()",
        )

        expect(
          source,
        ).toContain(
          'Record Certification Exception',
        )
      },
    )

    it(
      'does not expose raw remediation identifier entry',
      () => {
        expect(
          source,
        ).not.toContain(
          'Remediation ID',
        )

        expect(
          source,
        ).not.toContain(
          'label="Linked Work',
        )
      },
    )

    it(
      'supports canonical bulk approval with a 100-item selection ceiling',
      () => {
        expect(
          source,
        ).toContain(
          'bulkApproveComplianceScheduledReviewItems(',
        )

        expect(
          source,
        ).toContain(
          '.slice(\n                  0,\n                  100,',
        )
      },
    )

    it(
      'requires pending items to be completed before attestation',
      () => {
        expect(
          source,
        ).toContain(
          'overview.pendingItemCount ===\n        0',
        )

        expect(
          source,
        ).toContain(
          'must be dispositioned before attestation',
        )
      },
    )

    it(
      'requires explicit attestation and communicates immutable completion',
      () => {
        expect(
          source,
        ).toContain(
          'Attestation Statement',
        )

        expect(
          source,
        ).toContain(
          'Attest and Complete',
        )

        expect(
          source,
        ).toContain(
          'immutable certification snapshot',
        )
      },
    )

    it(
      'renders immutable item snapshots as structured fields',
      () => {
        expect(
          source,
        ).toContain(
          'function snapshotRows(',
        )

        expect(
          source,
        ).toContain(
          'Frozen value',
        )

        expect(
          source,
        ).not.toContain(
          '<pre>',
        )
      },
    )

    it(
      'shows routing and audit provenance without raw tenant identifiers',
      () => {
        expect(
          source,
        ).toContain(
          'Review Recipients',
        )

        expect(
          source,
        ).toContain(
          'History',
        )

        expect(
          source,
        ).not.toContain(
          'Principal ID',
        )

        expect(
          source,
        ).not.toContain(
          'Actor Organization ID',
        )
      },
    )

    it(
      'navigates to canonical inventory and Finding workspaces rather than duplicating records',
      () => {
        expect(
          source,
        ).toContain(
          'buildComplianceScheduledReviewSubjectPath(',
        )

        expect(
          source,
        ).toContain(
          '/findings/${encodeURIComponent(',
        )
      },
    )
  },
)