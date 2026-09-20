import {
  describe,
  expect,
  it,
} from 'vitest'

import detailSource
  from './ComplianceOperationsScheduledReviewDetailWorkspacePage.tsx?raw'

import apiSource
  from '../../../../services/api/complianceOperationsScheduledReviews.ts?raw'

describe(
  'Scheduled Review remediation closure contract',
  () => {
    it(
      'shows the picker only during Exception disposition',
      () => {
        expect(
          detailSource,
        ).toContain(
          "actionKind ===\n              'exception'",
        )

        expect(
          detailSource,
        ).toContain(
          '<ComplianceOperationsScheduledReviewRemediationPicker',
        )
      },
    )

    it(
      'submits selected remediation only with the final disposition mutation',
      () => {
        expect(
          detailSource,
        ).toContain(
          'selectedRemediation\n                        ?.kind',
        )

        expect(
          detailSource,
        ).toContain(
          'selectedRemediation\n                        ?.id',
        )
      },
    )

    it(
      'keeps remediation optional for Exception',
      () => {
        expect(
          detailSource,
        ).toContain(
          '?.kind ??',
        )

        expect(
          detailSource,
        ).toContain(
          '?.id ??',
        )
      },
    )

    it(
      'clears selection when action state is closed or completed',
      () => {
        expect(
          detailSource.match(
            /setSelectedRemediation\(/g,
          )?.length,
        ).toBeGreaterThanOrEqual(
          3,
        )
      },
    )

    it(
      'Approved disposition cannot carry Exception remediation',
      () => {
        expect(
          apiSource,
        ).toContain(
          'Approved Scheduled Review items cannot carry Exception remediation.',
        )
      },
    )

    it(
      'contains no raw remediation identifier control',
      () => {
        expect(
          detailSource,
        ).not.toContain(
          'Remediation ID',
        )

        expect(
          detailSource,
        ).not.toContain(
          'Linked Work ID',
        )
      },
    )
  },
)