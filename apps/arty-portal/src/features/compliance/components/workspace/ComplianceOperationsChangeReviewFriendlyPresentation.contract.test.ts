import {
  describe,
  expect,
  it,
} from 'vitest'

import queueSource
  from './ComplianceOperationsChangeReviewWorkspacePage.tsx?raw'

import detailSource
  from './ComplianceOperationsChangeReviewDetailWorkspacePage.tsx?raw'

import presentationSource
  from '../../models/complianceOperationsChangeReviewPresentationModel.ts?raw'

describe(
  'Compliance Operations Change Review friendly presentation integration',
  () => {
    it(
      'uses friendly canonical presentation in the Change Review queue',
      () => {
        for (
          const marker
          of [
            'complianceChangeReviewChangeTypeLabel(',
            'complianceChangeReviewCategoryLabel(',
            'complianceChangeReviewSubjectLabel(',
          ]
        ) {
          expect(
            queueSource,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'uses friendly source, evidence, routing and event presentation in detail',
      () => {
        for (
          const marker
          of [
            'complianceChangeReviewChangeTypeLabel(',
            'complianceChangeReviewCategoryLabel(',
            'complianceChangeReviewSubjectLabel(',
            'complianceChangeReviewSourceLabel(',
            'complianceChangeReviewSourceAuthorityLabel(',
            'complianceChangeReviewFieldLabel(',
            'complianceChangeReviewEventLabel(',
            'complianceChangeReviewRecipientKindLabel(',
            'complianceChangeReviewRecipientResolutionLabel(',
            'complianceChangeReviewAccessContextLabel(',
          ]
        ) {
          expect(
            detailSource,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'keeps canonical machine identities as presentation inputs rather than rewriting persisted semantics',
      () => {
        expect(
          presentationSource,
        ).toContain(
          "'privileged.directory-role-changed'",
        )

        expect(
          presentationSource,
        ).toContain(
          "'service-accounts.governance-changed'",
        )

        expect(
          presentationSource,
        ).toContain(
          'ComplianceOperationsGovernance:',
        )

        expect(
          queueSource,
        ).toContain(
          'item.changeType',
        )

        expect(
          detailSource,
        ).toContain(
          'props.evidence',
        )
      },
    )
  },
)