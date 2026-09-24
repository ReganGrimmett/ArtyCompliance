import {
  describe,
  expect,
  it,
} from 'vitest'

import actionsSource
  from './ComplianceOperationsInventoryGovernanceActions.tsx?raw'

import panelsSource
  from './ComplianceOperationsInventoryDetailPanels.tsx?raw'

import {
  serviceAccountGovernanceSnapshot,
} from '../../models/complianceOperationsInventoryGovernanceModel'

import type {
  ComplianceOperationsInventoryDetailResponse,
} from '../../../../services/api/complianceOperationsInventoryDetail'

const profileId =
  '11111111-1111-4111-8111-111111111111'

const ownerId =
  '22222222-2222-4222-8222-222222222222'

const technicalOwnerId =
  '33333333-3333-4333-8333-333333333333'

const concurrencyToken =
  '44444444-4444-4444-8444-444444444444'

function detail(
  data:
    Record<string, unknown>,
): ComplianceOperationsInventoryDetailResponse {
  return {
    area:
      'service-accounts',
    recordId:
      profileId,
    summary: {
      title:
        'Service Account',
      subtitle:
        null,
      status:
        'Likely',
      classification:
        null,
      lastObservedAtUtc:
        '2026-09-24T00:00:00Z',
    },
    sections:
      [],
    data,
  }
}

function owner(
  id:
    string,
  name:
    string,
) {
  return {
    visible:
      true,
    userId:
      id,
    canonicalUserAvailable:
      true,
    displayName:
      name,
    userPrincipalName:
      `${name.toLowerCase().replaceAll(
        ' ',
        '.',
      )}@contoso.test`,
  }
}

describe(
  'Compliance Operations Service Account Batch F contract',
  () => {
    it(
      'reports exactly which confirmation requirements are missing',
      () => {
        const snapshot =
          serviceAccountGovernanceSnapshot(
            detail({
              concurrencyToken,
              purpose:
                '',
              businessOwner: {
                visible:
                  false,
              },
              technicalOwner:
                owner(
                  technicalOwnerId,
                  'Technical Owner',
                ),
              associatedApplicationService:
                '',
              reviewCadence:
                '',
              detectionStatus:
                'Likely',
            }),
          )

        expect(
          snapshot
            ?.confirmationReady,
        ).toBe(
          false,
        )

        expect(
          snapshot
            ?.confirmationMissingFields,
        ).toEqual([
          'Purpose',
          'Business Owner',
          'Associated Application / Service',
          'Review Cadence',
        ])

        expect(
          snapshot
            ?.confirmationBlockedReason,
        ).toBe(
          'Complete Purpose, Business Owner, Associated Application / Service, Review Cadence before confirming this Service Account.',
        )
      },
    )

    it(
      'marks a complete governance profile ready for confirmation',
      () => {
        const snapshot =
          serviceAccountGovernanceSnapshot(
            detail({
              concurrencyToken,
              purpose:
                'Automation',
              businessOwner:
                owner(
                  ownerId,
                  'Business Owner',
                ),
              technicalOwner:
                owner(
                  technicalOwnerId,
                  'Technical Owner',
                ),
              associatedApplicationService:
                'Arty Worker',
              reviewCadence:
                'Quarterly',
              detectionStatus:
                'Likely',
            }),
          )

        expect(
          snapshot
            ?.confirmationReady,
        ).toBe(
          true,
        )

        expect(
          snapshot
            ?.confirmationMissingFields,
        ).toEqual(
          [],
        )

        expect(
          snapshot
            ?.confirmationBlockedReason,
        ).toBeNull()
      },
    )

    it(
      'exposes confirmation requirements accessibly while opening the integrated confirmation form',
      () => {
        for (
          const marker
          of [
            'STEP240OBR33CR2B2LR1_CONFIRM_INFO_ICON',
            'aria-label="Service Account confirmation requirements"',
            'Complete governance details in the confirmation form.',
            'openServiceConfirmation',
            'serviceAccountGovernanceFormErrors(form, policy, confirming)',
          ]
        ) {
          expect(
            actionsSource,
          ).toContain(
            marker,
          )
        }

        expect(
          actionsSource,
        ).not.toContain(
          'confirmationBlockedReason',
        )

        expect(
          actionsSource,
        ).not.toContain(
          'Confirm Service Account is unavailable.',
        )
      },
    )
    it(
      'renders configured detection signals with explicit current evidence state',
      () => {
        expect(
          panelsSource,
        ).toContain(
          'title="Detection Signals"',
        )

        expect(
          panelsSource,
        ).toContain(
          'data.detectionSignals',
        )

        expect(
          panelsSource,
        ).toContain(
          "'State'",
        )

        expect(
          panelsSource,
        ).toContain(
          'Not Observed means the configured signal is not currently supported by canonical evidence',
        )

        expect(
          panelsSource,
        ).not.toContain(
          'No candidate signals are present.',
        )
      },
    )
  },
)