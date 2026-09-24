import {
  describe,
  expect,
  it,
} from 'vitest'

import panels
  from './ComplianceOperationsInventoryDetailPanels.tsx?raw'

import {
  complianceInventoryDetailDefinition,
} from '../../models/complianceOperationsInventoryDetailModel'

describe(
  'Compliance Operations Source Details presentation',
  () => {
    it(
      'gives Users a dedicated Source Details section while preserving classification History',
      () => {
        const tabs =
          complianceInventoryDetailDefinition(
            'users',
          ).tabs

        expect(
          tabs,
        ).toContainEqual({
          key:
            'source-details',
          label:
            'Source Details',
          responseKey:
            'sourceDetails',
        })

        expect(
          tabs,
        ).toContainEqual({
          key:
            'history',
          label:
            'History',
          responseKey:
            'history',
        })
      },
    )

    it(
      'repairs Group History to the actual Source Details projection',
      () => {
        const tabs =
          complianceInventoryDetailDefinition(
            'groups',
          ).tabs

        expect(
          tabs,
        ).toContainEqual({
          key:
            'source-details',
          label:
            'Source Details',
          responseKey:
            'sourceDetails',
        })

        expect(
          tabs.some(
            tab =>
              tab.key ===
                'history' &&
              tab.responseKey ===
                'history',
          ),
        ).toBe(
          false,
        )
      },
    )

    it(
      'shows administrator-readable provenance as the primary source presentation',
      () => {
        for (
          const label
          of [
            'Source System',
            'Source Object Name',
            'Object Type',
            'Last Observed',
            'Last Successful Sync',
            'Source Status',
            'Relevant Source Relationship',
          ]
        ) {
          expect(
            panels,
          ).toContain(
            label,
          )
        }

        expect(
          panels,
        ).toContain(
          'complianceSourceLabel',
        )

        expect(
          panels,
        ).toContain(
          'sourceStatusPresentation',
        )
      },
    )

    it(
      'moves opaque identifiers into expandable copyable Technical Details',
      () => {
        expect(
          panels,
        ).toContain(
          'component="details"',
        )

        expect(
          panels,
        ).toContain(
          'component="summary"',
        )

        expect(
          panels,
        ).toContain(
          'Technical Details',
        )

        expect(
          panels,
        ).toContain(
          'Source Object ID',
        )

        expect(
          panels,
        ).toContain(
          'Sync Run ID',
        )

        expect(
          panels,
        ).toContain(
          'navigator.clipboard',
        )

        expect(
          panels,
        ).toContain(
          'Copy ${field.label}',
        )
      },
    )

    it(
      'does not render normalized payload or restricted technical metadata in normal Source Details UI',
      () => {
        expect(
          panels,
        ).not.toContain(
          'NormalizedPayloadJson',
        )

        expect(
          panels,
        ).not.toContain(
          'TechnicalMetadataJson',
        )

        expect(
          panels,
        ).not.toContain(
          'sourceColumns',
        )
      },
    )
  },
)