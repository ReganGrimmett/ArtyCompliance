import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  complianceInventoryClassificationLabel,
  complianceInventoryHumanLabel,
  complianceInventoryStatusPresentation,
} from './complianceOperationsInventoryPresentationModel'

describe(
  'Compliance Operations inventory presentation model',
  () => {
    it(
      'uses semantic presentation for lifecycle states',
      () => {
        expect(
          complianceInventoryStatusPresentation(
            'Active',
          ),
        ).toEqual({
          label:
            'Active',
          tone:
            'success',
        })

        expect(
          complianceInventoryStatusPresentation(
            'Disabled',
          ),
        ).toEqual({
          label:
            'Disabled',
          tone:
            'error',
        })

        expect(
          complianceInventoryStatusPresentation(
            'Inactive',
          ),
        ).toEqual({
          label:
            'Inactive',
          tone:
            'warning',
        })

        expect(
          complianceInventoryStatusPresentation(
            'Stale',
          ),
        ).toEqual({
          label:
            'Stale',
          tone:
            'warning',
        })
      },
    )

    it(
      'keeps governance state understandable without color alone',
      () => {
        expect(
          complianceInventoryStatusPresentation(
            'PendingReview',
          ),
        ).toEqual({
          label:
            'Pending Review',
          tone:
            'warning',
        })

        expect(
          complianceInventoryStatusPresentation(
            'ReviewRequired',
          ).label,
        ).toBe(
          'Review Required',
        )
      },
    )

    it(
      'preserves supported classification abbreviations',
      () => {
        for (
          const classification
          of [
            'CUI',
            'SPA',
            'CRMA',
            'SA',
            'OT',
            'GFE',
            'OOS',
          ]
        ) {
          expect(
            complianceInventoryClassificationLabel(
              classification,
            ),
          ).toBe(
            classification,
          )
        }

        expect(
          complianceInventoryClassificationLabel(
            'Unclassified',
          ),
        ).toBe(
          'Unclassified',
        )
      },
    )

    it(
      'humanizes compound governance values',
      () => {
        expect(
          complianceInventoryHumanLabel(
            'GroupBased',
          ),
        ).toBe(
          'Group Based',
        )

        expect(
          complianceInventoryHumanLabel(
            'InProgress',
          ),
        ).toBe(
          'In Progress',
        )
      },
    )
  },
)