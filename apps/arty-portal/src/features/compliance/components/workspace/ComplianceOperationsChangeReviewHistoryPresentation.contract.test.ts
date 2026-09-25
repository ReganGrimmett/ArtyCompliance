import {
  describe,
  expect,
  it,
} from 'vitest'

import detailSource
  from './ComplianceOperationsChangeReviewDetailWorkspacePage.tsx?raw'

import apiSource
  from '../../../../services/api/complianceOperationsChangeReviews.ts?raw'

describe(
  'Compliance Operations Change Review canonical decision and history presentation',
  () => {
    it(
      'derives decision security context from the persisted decision event',
      () => {
        expect(
          detailSource,
        ).toContain(
          'STEP240OBR34C_CANONICAL_DECISION_EVENT',
        )

        expect(
          detailSource,
        ).toContain(
          'complianceChangeReviewDecisionEvent(',
        )

        expect(
          detailSource,
        ).toContain(
          'detail.events',
        )
      },
    )

    it(
      'shows decision actor context without rendering raw security GUIDs',
      () => {
        for (
          const marker
          of [
            'label="Decision Actor"',
            'label="Actor Organization"',
            'label="Access Context"',
            'complianceChangeReviewActorOrganizationLabel(',
            'complianceChangeReviewAccessContextLabel(',
          ]
        ) {
          expect(
            detailSource,
          ).toContain(
            marker,
          )
        }

        expect(
          detailSource,
        ).not.toContain(
          'event.actorOrganizationId}',
        )

        expect(
          detailSource,
        ).not.toContain(
          'event.accessGrantId}',
        )
      },
    )

    it(
      'retains canonical audit security fields in the API contract',
      () => {
        expect(
          apiSource,
        ).toContain(
          'actorOrganizationId: string | null',
        )

        expect(
          apiSource,
        ).toContain(
          'accessPath: string | null',
        )

        expect(
          apiSource,
        ).toContain(
          'designation: string | null',
        )

        expect(
          apiSource,
        ).toContain(
          'accessGrantId: string | null',
        )
      },
    )

    it(
      'presents persisted lifecycle events as understandable immutable history',
      () => {
        expect(
          detailSource,
        ).toContain(
          'Canonical Change Review history',
        )

        expect(
          detailSource,
        ).toContain(
          'complianceChangeReviewEventSummary(',
        )

        expect(
          detailSource,
        ).toContain(
          'complianceChangeReviewEventTransitionLabel(',
        )
      },
    )
  },
)