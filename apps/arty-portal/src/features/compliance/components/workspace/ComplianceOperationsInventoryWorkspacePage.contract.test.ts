import {
  describe,
  expect,
  it,
} from 'vitest'

import source
  from './ComplianceOperationsInventoryWorkspacePage.tsx?raw'

import modelSource
  from '../../models/complianceOperationsInventoryWorkspaceModel.ts?raw'

describe(
  'Compliance Operations Asset Inventory workspace contract',
  () => {
    it(
      'keeps all inventory areas inside one Asset Inventory workspace',
      () => {
        for (
          const label
          of [
            'Overview',
            'Users',
            'Devices',
            'Groups',
            'Privileged Access',
            'Service Accounts',
            'Software',
          ]
        ) {
          expect(
            modelSource,
          ).toContain(
            label,
          )
        }

        expect(
          source,
        ).toContain(
          'visibleAreas',
        )

        expect(
          source,
        ).toContain(
          'complianceInventoryAreaVisible',
        )
      },
    )

    it(
      'persists workspace query state in the URL and uses canonical server-backed paging and sorting',
      () => {
        expect(
          source,
        ).toContain(
          'useSearchParams',
        )

        expect(
          source,
        ).toContain(
          'serializeComplianceInventoryQueryState',
        )

        expect(
          source,
        ).toContain(
          'TablePagination',
        )

        expect(
          source,
        ).toContain(
          'TableSortLabel',
        )

        expect(
          source,
        ).toContain(
          'rowsPerPageOptions',
        )
      },
    )

    it(
      'preserves enterprise responsive table behavior without collapsing inventory semantics',
      () => {
        expect(
          source,
        ).toContain(
          'overflowX:',
        )

        expect(
          source,
        ).toContain(
          "minWidth:\n              980",
        )

        expect(
          source,
        ).toContain(
          'stickyHeader',
        )

        expect(
          source,
        ).toContain(
          "xs:",
        )

        expect(
          source,
        ).toContain(
          "xl:",
        )
      },
    )

    it(
      'does not implement record detail navigation before Step 240K',
      () => {
        expect(
          source,
        ).not.toContain(
          '/inventory/users/',
        )

        expect(
          source,
        ).not.toContain(
          '/inventory/devices/',
        )

        expect(
          source,
        ).not.toContain(
          'selectedRecordId',
        )
      },
    )
  },
)
