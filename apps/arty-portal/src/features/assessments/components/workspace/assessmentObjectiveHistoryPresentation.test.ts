import {
  describe,
  expect,
  it,
} from 'vitest'

import type {
  AssessmentObjectiveAggregateHistoryItem,
} from '../../../../services/api/assessmentObjectiveConnected'

import {
  objectiveHistoryActionLabel,
  objectiveHistoryActorLabel,
  objectiveHistoryChangeRows,
  objectiveHistoryOrganizationLabel,
  objectiveHistoryRawPayload,
} from './assessmentObjectiveHistoryPresentation'

function historyItem(
  overrides:
    Partial<
      AssessmentObjectiveAggregateHistoryItem
    > = {},
):
  AssessmentObjectiveAggregateHistoryItem {
  return {
    id:
      '11111111-1111-1111-1111-111111111111',

    source:
      'Objective',

    entityType:
      'AssessmentObjectiveOperationalState',

    entityId:
      '22222222-2222-2222-2222-222222222222',

    action:
      'PreparationStatusesUpdated',

    beforeJson:
      null,

    afterJson:
      null,

    detailJson:
      null,

    actorUserId:
      null,

    actorDisplayName:
      null,

    actorOrganizationId:
      null,

    actorOrganizationName:
      null,

    targetOrganizationId:
      null,

    targetOrganizationName:
      null,

    accessPath:
      null,

    designation:
      null,

    accessGrantId:
      null,

    occurredAtUtc:
      '2026-08-30T14:00:00Z',

    ...overrides,
  }
}

describe(
  'Objective History presentation',
  () => {
    it(
      'uses canonical human-readable action labels',
      () => {
        expect(
          objectiveHistoryActionLabel(
            'PreparationStatusesUpdated',
          ),
        ).toBe(
          'Preparation Status updated',
        )

        expect(
          objectiveHistoryActionLabel(
            'C3PaoEvidenceStatusesUpdated',
          ),
        ).toBe(
          'C3PAO Evidence Status updated',
        )

        expect(
          objectiveHistoryActionLabel(
            'FinalDeterminationUpdated',
          ),
        ).toBe(
          'Final Determination updated',
        )
      },
    )

    it(
      'projects only meaningful changed fields from Objective snapshots',
      () => {
        const rows =
          objectiveHistoryChangeRows(
            historyItem({
              beforeJson:
                JSON.stringify({
                  PreparationStatuses: [
                    'NeedsDocumentation',
                  ],
                  ConcurrencyToken:
                    'old-token',
                  UpdatedAtUtc:
                    '2026-08-30T13:00:00Z',
                }),

              afterJson:
                JSON.stringify({
                  PreparationStatuses: [
                    'Complete',
                  ],
                  ConcurrencyToken:
                    'new-token',
                  UpdatedAtUtc:
                    '2026-08-30T14:00:00Z',
                }),
            }),
          )

        expect(
          rows,
        ).toEqual([
          {
            field:
              'Preparation Status',

            previous:
              'Needs Documentation',

            next:
              'Complete',
          },
        ])
      },
    )

    it(
      'resolves human-readable actor fallbacks without presenting GUIDs as names',
      () => {
        expect(
          objectiveHistoryActorLabel(
            historyItem({
              actorUserId:
                '33333333-3333-3333-3333-333333333333',
              actorDisplayName:
                'Sarah Reviewer',
            }),
          ),
        ).toBe(
          'Sarah Reviewer',
        )

        expect(
          objectiveHistoryActorLabel(
            historyItem({
              actorUserId:
                null,
              actorDisplayName:
                null,
            }),
          ),
        ).toBe(
          'System / service',
        )

        expect(
          objectiveHistoryActorLabel(
            historyItem({
              actorUserId:
                '33333333-3333-3333-3333-333333333333',
              actorDisplayName:
                null,
            }),
          ),
        ).toBe(
          'Unknown user',
        )
      },
    )

    it(
      'resolves organization display labels with safe fallback',
      () => {
        expect(
          objectiveHistoryOrganizationLabel(
            'Summit 7',
            '44444444-4444-4444-4444-444444444444',
          ),
        ).toBe(
          'Summit 7',
        )

        expect(
          objectiveHistoryOrganizationLabel(
            null,
            '44444444-4444-4444-4444-444444444444',
          ),
        ).toBe(
          'Unknown organization',
        )
      },
    )

    it(
      'retains forensic provenance in the collapsed raw payload',
      () => {
        const payload =
          objectiveHistoryRawPayload(
            historyItem({
              actorUserId:
                '33333333-3333-3333-3333-333333333333',

              actorOrganizationId:
                '44444444-4444-4444-4444-444444444444',

              targetOrganizationId:
                '55555555-5555-5555-5555-555555555555',

              accessPath:
                'ProviderDelegated',

              designation:
                'Assessor',

              accessGrantId:
                '66666666-6666-6666-6666-666666666666',
            }),
          )

        for (
          const expected of [
            '33333333-3333-3333-3333-333333333333',
            '44444444-4444-4444-4444-444444444444',
            '55555555-5555-5555-5555-555555555555',
            'ProviderDelegated',
            'Assessor',
            '66666666-6666-6666-6666-666666666666',
          ]
        ) {
          expect(
            payload,
          ).toContain(
            expected,
          )
        }
      },
    )
  },
)