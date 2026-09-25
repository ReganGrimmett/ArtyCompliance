import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  complianceChangeReviewActorOrganizationLabel,
  complianceChangeReviewDecisionEvent,
  complianceChangeReviewDecisionLabel,
  complianceChangeReviewEventSummary,
  complianceChangeReviewEventTransitionLabel,
  complianceChangeReviewLinkedWorkKindLabel,
} from './complianceOperationsChangeReviewHistoryPresentationModel'

describe(
  'Compliance Operations Change Review immutable history presentation',
  () => {
    it(
      'selects the latest canonical approval or decline event as the decision event',
      () => {
        const result =
          complianceChangeReviewDecisionEvent(
            [
              {
                eventType:
                  'Approved',
                accessPath:
                  'DirectMember',
                designation:
                  null,
                detailsJson:
                  null,
                occurredAtUtc:
                  '2026-09-24T10:00:00Z',
              },
              {
                eventType:
                  'Viewed',
                accessPath:
                  'DirectMember',
                designation:
                  null,
                detailsJson:
                  null,
                occurredAtUtc:
                  '2026-09-24T13:00:00Z',
              },
              {
                eventType:
                  'Declined',
                accessPath:
                  'ProviderDelegated',
                designation:
                  'Assessor',
                detailsJson:
                  null,
                occurredAtUtc:
                  '2026-09-24T12:00:00Z',
              },
            ],
          )

        expect(
          result?.eventType,
        ).toBe(
          'Declined',
        )
      },
    )

    it(
      'distinguishes target-member, provider-delegated and system actor organizations',
      () => {
        expect(
          complianceChangeReviewActorOrganizationLabel(
            'DirectMember',
          ),
        ).toBe(
          'Target organization',
        )

        expect(
          complianceChangeReviewActorOrganizationLabel(
            'ProviderDelegated',
          ),
        ).toBe(
          'Provider organization',
        )

        expect(
          complianceChangeReviewActorOrganizationLabel(
            'System',
          ),
        ).toBe(
          'Arty system',
        )
      },
    )

    it(
      'presents lifecycle transition details without exposing raw JSON',
      () => {
        expect(
          complianceChangeReviewEventTransitionLabel(
            JSON.stringify({
              previousStatus:
                'Pending',
              newStatus:
                'Approved',
            }),
          ),
        ).toBe(
          'Pending → Approved',
        )
      },
    )

    it(
      'fails closed to no transition for malformed event details',
      () => {
        expect(
          complianceChangeReviewEventTransitionLabel(
            '{not-json',
          ),
        ).toBeNull()
      },
    )

    it(
      'uses business terminology for linked remediation',
      () => {
        expect(
          complianceChangeReviewLinkedWorkKindLabel(
            'POAM',
          ),
        ).toBe(
          'POA&M',
        )

        expect(
          complianceChangeReviewEventSummary(
            'Declined',
            JSON.stringify({
              linkedWorkKind:
                'Finding',
            }),
          ),
        ).toContain(
          'Finding remediation',
        )
      },
    )

    it(
      'distinguishes an actual decision from a review with no decision',
      () => {
        expect(
          complianceChangeReviewDecisionLabel(
            'Approved',
          ),
        ).toBe(
          'Approved',
        )

        expect(
          complianceChangeReviewDecisionLabel(
            null,
          ),
        ).toBe(
          'No decision recorded',
        )
      },
    )
  },
)