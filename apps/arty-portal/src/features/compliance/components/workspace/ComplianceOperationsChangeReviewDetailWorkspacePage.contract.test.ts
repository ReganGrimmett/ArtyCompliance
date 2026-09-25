import {
  describe,
  expect,
  it,
} from 'vitest'

import source
  from './ComplianceOperationsChangeReviewDetailWorkspacePage.tsx?raw'

describe(
  'Compliance Operations Change Review detail workspace contract',
  () => {
    it(
      'loads the dedicated server-backed detail projection',
      () => {
        expect(
          source,
        ).toContain(
          'getComplianceOperationsChangeReviewDetail(',
        )
        expect(
          source,
        ).toContain(
          'changeReviewId',
        )
        expect(
          source,
        ).toContain(
          'complianceChangeReviewReturnPath(',
        )
      },
    )

    it(
      'records viewed state separately from the pure detail GET',
      () => {
        expect(
          source,
        ).toContain(
          'recordComplianceChangeReviewViewed(',
        )
        expect(
          source,
        ).toContain(
          'viewedKeys',
        )
        expect(
          source,
        ).toContain(
          "activeScope\n                ?.target\n                .kind ===\n                'Organization'",
        )
      },
    )

    it(
      'uses canonical inventory subject navigation only when a strict mapping exists',
      () => {
        expect(
          source,
        ).toContain(
          'buildComplianceChangeReviewSubjectPath(',
        )
        expect(
          source,
        ).toContain(
          'Open subject in Asset Inventory',
        )
      },
    )

    it(
      'renders source evidence only through explicit row capability',
      () => {
        expect(
          source,
        ).toContain(
          '.canViewSourceEvidence',
        )
        expect(
          source,
        ).toContain(
          'Restricted. Source evidence requires',
        )
        expect(
          source,
        ).toContain(
          '<SnapshotEvidence',
        )
      },
    )

    it(
      'presents structured before and after evidence instead of raw JSON',
      () => {
        expect(
          source,
        ).toContain(
          'Change Review before and after evidence',
        )
        expect(
          source,
        ).toContain(
          'Before',
        )
        expect(
          source,
        ).toContain(
          'After',
        )
        expect(
          source,
        ).not.toContain(
          '<pre>',
        )
      },
    )

    it(
      'gates every governed action by Organization target and row capabilities',
      () => {
        expect(
          source,
        ).toContain(
          'organizationTarget &&',
        )
        expect(
          source,
        ).toContain(
          '.canApprove',
        )
        expect(
          source,
        ).toContain(
          '.canDecline',
        )
        expect(
          source,
        ).toContain(
          '.canManageSupportCase',
        )
      },
    )

    it(
      'requires an existing remediation or complete Create New remediation when decline is submitted',
      () => {
        expect(
          source,
        ).toContain(
          "Select an existing remediation or create a new remediation before declining.",
        )
        expect(
          source,
        ).toMatch(
          /overview\s*\.linkedWork/,
        )
      },
    )

    it(
      'does not create a raw remediation identifier entry surface',
      () => {
        expect(
          source,
        ).not.toContain(
          'Remediation ID',
        )
        expect(
          source,
        ).not.toContain(
          'Linked Work ID',
        )
        expect(
          source,
        ).not.toContain(
          'linkedWorkId\n                  value=',
        )
      },
    )

    it(
      'keeps support-case input bounded and resolution semantics explicit',
      () => {
        expect(
          source,
        ).toContain(
          'slotProps={{',
        )
        expect(
          source,
        ).toContain(
          'htmlInput: {',
        )
        expect(
          source,
        ).toMatch(
          /maxLength:\s*500/,
        )
        expect(
          source,
        ).toMatch(
          /maxLength:\s*2000/,
        )
        expect(
          source,
        ).toContain(
          'Resolve succeeds only after the linked Task is complete',
        )
      },
    )
  },
)