import {
  describe,
  expect,
  it,
} from 'vitest'

import source
  from './ComplianceOperationsInventoryGovernanceActions.tsx?raw'

describe(
  'Compliance Operations inventory governance actions contract',
  () => {
    it(
      'renders only canonical Service Account governance actions',
      () => {
        for (
          const marker
          of [
            'Edit Governance',
            'Confirm Service Account',
            'Not a Service Account',
          ]
        ) {
          expect(
            source,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'renders canonical Software product and version decisions',
      () => {
        for (
          const marker
          of [
            'Authorize Product',
            'Approve Exception',
            'Mark Unauthorized',
            'Manage Version',
          ]
        ) {
          expect(
            source,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'uses a canonical Users picker instead of raw owner GUID entry',
      () => {
        expect(
          source,
        ).toContain(
          '<OwnerPicker',
        )

        expect(
          source,
        ).toContain(
          'searchComplianceInventoryOwnerCandidates(',
        )

        expect(
          source,
        ).not.toContain(
          'Business Owner User ID',
        )

        expect(
          source,
        ).not.toContain(
          'Technical Owner User ID',
        )
      },
    )

    it(
      'keeps observed Microsoft data read-only and governance explicit',
      () => {
        expect(
          source,
        ).toContain(
          'Microsoft observed identity data remains read-only.',
        )

        expect(
          source,
        ).toContain(
          'updates only Arty governance metadata',
        )
      },
    )

    it(
      'shows missing governance requirements while allowing authorized confirmation entry',
      () => {
        for (
          const marker
          of [
            'openServiceConfirmation',
            "kind: 'service-confirm'",
            'Complete governance details in the confirmation form.',
            'Service Account confirmation requirements',
            'Complete Purpose, Business Owner, Technical Owner, Associated Application / Service, Review Cadence before confirming this Service Account.',
            'serviceAccountGovernanceFormErrors(form, policy, confirming)',
          ]
        ) {
          expect(
            source,
          ).toContain(
            marker,
          )
        }

        expect(
          source,
        ).not.toContain(
          'confirmationReady',
        )

        expect(
          source,
        ).not.toContain(
          'confirmationBlockedReason',
        )

        expect(
          source,
        ).not.toContain(
          'Confirm Service Account is unavailable.',
        )
      },
    )
    it(
      'requires reason-driven adverse and exception decisions',
      () => {
        expect(
          source,
        ).toContain(
          'reasonRequired',
        )

        expect(
          source,
        ).toContain(
          "versionDecision !==",
        )

        expect(
          source,
        ).toContain(
          "'authorize'",
        )
      },
    )

    it(
      'refreshes the canonical detail after a successful mutation',
      () => {
        expect(
          source,
        ).toContain(
          'props.onMutated()',
        )

        expect(
          source,
        ).toContain(
          'Service Account governance was updated.',
        )
      },
    )

    it(
      'does not invent User Device Finding Task or Review mutation actions',
      () => {
        for (
          const forbidden
          of [
            'Classify User',
            'Classify Device',
            'Reconcile Device',
            'Create Finding',
            'Create Task',
            'Approve Change',
          ]
        ) {
          expect(
            source,
          ).not.toContain(
            forbidden,
          )
        }
      },
    )
  },
)
