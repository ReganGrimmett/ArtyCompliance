import {
  describe,
  expect,
  it,
} from 'vitest'

import inventorySource
  from './ComplianceOperationsInventoryWorkspacePage.tsx?raw'

import detailSource
  from './ComplianceOperationsInventoryDetailWorkspacePage.tsx?raw'

describe(
  'Compliance Operations Asset Inventory drill-down contract',
  () => {
    it(
      'opens records from canonical list-row identifiers',
      () => {
        expect(
          inventorySource,
        ).toContain(
          'complianceInventoryRecordId(',
        )

        expect(
          inventorySource,
        ).toContain(
          'buildComplianceInventoryDetailPath(',
        )

        expect(
          inventorySource,
        ).toContain(
          'onOpenRecord',
        )
      },
    )

    it(
      'preserves the current inventory query as detail return state',
      () => {
        expect(
          inventorySource,
        ).toContain(
          'serializeComplianceInventoryQueryState(',
        )

        expect(
          detailSource,
        ).toContain(
          "searchParams.get(",
        )

        expect(
          detailSource,
        ).toContain(
          "'from'",
        )
      },
    )

    it(
      'makes openable inventory rows keyboard accessible',
      () => {
        expect(
          inventorySource,
        ).toContain(
          "event.key ===",
        )

        expect(
          inventorySource,
        ).toContain(
          "'Enter'",
        )

        expect(
          inventorySource,
        ).toContain(
          "' '",
        )

        expect(
          inventorySource,
        ).toContain(
          "'link'",
        )
      },
    )

    it(
      'keeps detail tab selection URL stable in the same session',
      () => {
        expect(
          detailSource,
        ).toContain(
          "'tab'",
        )

        expect(
          detailSource,
        ).toContain(
          'setSearchParams(',
        )

        expect(
          detailSource,
        ).toContain(
          'replace:',
        )
      },
    )

    it(
      'renders domain panels instead of the temporary section availability table',
      () => {
        expect(
          detailSource,
        ).toContain(
          '<ComplianceOperationsInventoryDetailPanels',
        )

        expect(
          detailSource,
        ).not.toContain(
          'Inventory detail section availability',
        )
      },
    )
  },
)
