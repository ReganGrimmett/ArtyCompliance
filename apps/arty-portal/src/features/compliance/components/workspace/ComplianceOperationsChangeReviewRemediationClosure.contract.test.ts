import {
  describe,
  expect,
  it,
} from 'vitest'

import detailSource
  from './ComplianceOperationsChangeReviewDetailWorkspacePage.tsx?raw'

import inlineSource
  from './ComplianceOperationsChangeReviewInlineActionDialog.tsx?raw'

import pickerSource
  from './ComplianceOperationsChangeReviewRemediationPicker.tsx?raw'

import apiSource
  from '../../../../services/api/complianceOperationsChangeReviews.ts?raw'

describe(
  'Compliance Operations Change Review remediation closure',
  () => {
    it(
      'reads existing candidates through live governed decline authority',
      () => {
        expect(
          apiSource,
        ).toContain(
          'listComplianceChangeReviewRemediationCandidates',
        )

        expect(
          apiSource,
        ).toContain(
          'P.changeReviewsDecline',
        )

        expect(
          apiSource,
        ).toContain(
          'assertLiveScope(',
        )
      },
    )

    it(
      'keeps remediation selection local until a governed decline command',
      () => {
        expect(
          pickerSource,
        ).toContain(
          'props.onChange(',
        )

        expect(
          pickerSource,
        ).not.toContain(
          'declineComplianceChangeReview(',
        )

        expect(
          pickerSource,
        ).not.toContain(
          'createComplianceChangeReviewRemediationAndDecline(',
        )

        expect(
          pickerSource,
        ).not.toContain(
          'associateComplianceChangeReviewRemediation',
        )
      },
    )

    it(
      'submits Link Existing as canonical linked work',
      () => {
        expect(
          detailSource,
        ).toMatch(
          /selectedRemediation\s*\?\.mode\s*===\s*'existing'/,
        )

        expect(
          detailSource,
        ).toContain(
          'linkedWorkKind:',
        )

        expect(
          detailSource,
        ).toContain(
          'remediation.kind',
        )

        expect(
          detailSource,
        ).toContain(
          'linkedWorkId:',
        )

        expect(
          detailSource,
        ).toContain(
          'remediation.id',
        )

        expect(
          inlineSource,
        ).toMatch(
          /selectedRemediation\s*\?\.mode\s*===\s*'existing'/,
        )
      },
    )

    it(
      'preserves an already linked remediation when Link Existing has no replacement',
      () => {
        expect(
          detailSource,
        ).toMatch(
          /:\s*overview\.linkedWork/,
        )

        expect(
          inlineSource,
        ).toMatch(
          /:\s*item\.linkedWork/,
        )

        expect(
          detailSource,
        ).toContain(
          'leave the picker empty to retain it',
        )

        expect(
          inlineSource,
        ).toContain(
          'leave the picker empty to retain it',
        )
      },
    )

    it(
      'submits Create New through the atomic create-and-decline command',
      () => {
        for (
          const source of [
            detailSource,
            inlineSource,
          ]
        ) {
          expect(
            source,
          ).toContain(
            'createComplianceChangeReviewRemediationAndDecline',
          )

          expect(
            source,
          ).toMatch(
            /selectedRemediation\s*\?\.mode\s*===\s*'create'/,
          )

          expect(
            source,
          ).toContain(
            'remediationKind:',
          )
        }
      },
    )

    it(
      'fails closed unless decline has a reason and complete remediation choice',
      () => {
        expect(
          detailSource,
        ).toContain(
          '!reason.trim()',
        )

        expect(
          detailSource,
        ).toContain(
          'isComplianceOperationsRemediationSelectionComplete',
        )

        expect(
          detailSource,
        ).toContain(
          'overview',
        )

        expect(
          detailSource,
        ).toContain(
          '?.linkedWork',
        )

        expect(
          inlineSource,
        ).toContain(
          '!declineRemediationReady',
        )

        expect(
          inlineSource,
        ).toContain(
          'isComplianceOperationsRemediationSelectionComplete',
        )
      },
    )

    it(
      'does not expose raw remediation assignment identifiers',
      () => {
        for (
          const forbidden of [
            'Remediation ID',
            'Linked Work ID',
            'Assessment ID',
            'Owner User ID',
            'Resource Role ID',
          ]
        ) {
          expect(
            pickerSource,
          ).not.toContain(
            forbidden,
          )
        }

        expect(
          pickerSource,
        ).toContain(
          'Search existing remediation',
        )

        expect(
          pickerSource,
        ).toContain(
          'listComplianceChangeReviewRemediationCreationOptions',
        )
      },
    )

    it(
      'cancels stale selector reads and binds responses to live scope',
      () => {
        expect(
          pickerSource,
        ).toContain(
          'new AbortController()',
        )

        expect(
          pickerSource,
        ).toContain(
          'controller.abort()',
        )

        expect(
          pickerSource,
        ).toContain(
          'requestKey',
        )

        expect(
          apiSource,
        ).toContain(
          'assertLiveScope(',
        )
      },
    )
  },
)