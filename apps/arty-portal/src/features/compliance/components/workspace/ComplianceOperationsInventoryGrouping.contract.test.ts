import {
  describe,
  expect,
  it,
} from 'vitest'

import pageSource
  from './ComplianceOperationsInventoryWorkspacePage.tsx?raw'
import filterBarSource
  from './ComplianceOperationsInventoryFilterBar.tsx?raw'

import {
  buildComplianceInventoryApiQuery,
  complianceInventoryAreaDefinition,
  complianceInventoryAreaDefinitions,
  defaultComplianceInventoryQueryState,
  parseComplianceInventoryQueryState,
  serializeComplianceInventoryQueryState,
} from '../../models/complianceOperationsInventoryWorkspaceModel'

describe(
  'Compliance Operations shared Asset Inventory grouping',
  () => {
    it(
      'defines reusable grouping metadata for every list inventory area',
      () => {
        const areas =
          complianceInventoryAreaDefinitions.filter(
            value =>
              value.key !==
              'overview',
          )

        expect(
          areas.every(
            area =>
              area.groupFields.length >
                0,
          ),
        ).toBe(
          true,
        )

        for (
          const area
          of areas
        ) {
          expect(
            new Set(
              area.groupFields.map(
                value =>
                  value.key,
              ),
            ).size,
          ).toBe(
            area.groupFields.length,
          )

          for (
            const group
            of area.groupFields
          ) {
            expect(
              area.sortFields,
            ).toContain(
              group.sort,
            )
          }
        }
      },
    )

    it(
      'persists valid grouping in browser URL state and normalizes the server sort',
      () => {
        const state = {
          ...defaultComplianceInventoryQueryState(
            'users',
          ),
          groupBy:
            'classification',
          sort:
            'name',
        }

        const url =
          serializeComplianceInventoryQueryState(
            state,
          )

        expect(
          url.get(
            'groupBy',
          ),
        ).toBe(
          'classification',
        )

        expect(
          url.get(
            'sort',
          ),
        ).toBe(
          'classification',
        )
      },
    )

    it(
      'keeps presentation-only groupBy out of the backend API query',
      () => {
        const state = {
          ...defaultComplianceInventoryQueryState(
            'users',
          ),
          groupBy:
            'classification',
        }

        const query =
          buildComplianceInventoryApiQuery(
            state,
          )

        expect(
          query.has(
            'groupBy',
          ),
        ).toBe(
          false,
        )

        expect(
          query.get(
            'sort',
          ),
        ).toBe(
          'classification',
        )
      },
    )

    it(
      'rejects unsupported grouping state instead of trusting arbitrary URL values',
      () => {
        const state =
          parseComplianceInventoryQueryState(
            new URLSearchParams(
              'area=devices&groupBy=drop-table&sort=name',
            ),
          )

        expect(
          state.groupBy,
        ).toBe(
          '',
        )

        expect(
          state.sort,
        ).toBe(
          'name',
        )
      },
    )

    it(
      'maps grouping metadata to canonical inventory fields',
      () => {
        expect(
          complianceInventoryAreaDefinition(
            'privileged-access',
          ).groupFields.map(
            value =>
              value.field,
          ),
        ).toEqual([
          'roleDisplayName',
          'assignmentState',
          'assignmentPath',
          'scopeDisplayName',
        ])

        expect(
          complianceInventoryAreaDefinition(
            'service-accounts',
          ).groupFields.map(
            value =>
              value.field,
          ),
        ).toEqual([
          'detectionStatus',
          'subtype',
        ])

        expect(
          complianceInventoryAreaDefinition(
            'software',
          ).groupFields.map(
            value =>
              value.field,
          ),
        ).toEqual([
          'publisher',
          'governanceStatus',
        ])
      },
    )

    it(
      'renders one reusable Group By experience and visible active state',
      () => {
        expect(
          filterBarSource,
        ).toContain(
          'Group by',
        )

        expect(
          filterBarSource,
        ).toContain(
          'No grouping',
        )

        expect(
          filterBarSource,
        ).toContain(
          'Clear all',
        )

        expect(
          filterBarSource,
        ).toContain(
          '.groupFields',
        )

        expect(
          pageSource,
        ).toContain(
          'aria-label="Active Asset Inventory view state"',
        )

        expect(
          pageSource,
        ).toContain(
          'Grouped by {groupDefinition.label}',
        )
      },
    )

    it(
      'preserves server-backed pagination and safe contiguous grouping',
      () => {
        expect(
          pageSource,
        ).toContain(
          'Grouping follows canonical server-side sort and pagination.',
        )

        expect(
          pageSource,
        ).toContain(
          'inventoryGroupSpans(',
        )

        expect(
          pageSource,
        ).toContain(
          'rowSpan={',
        )

        expect(
          pageSource,
        ).toContain(
          '<TablePagination',
        )

        expect(
          pageSource,
        ).toContain(
          "groupBy:\n          '',",
        )
      },
    )
  },
)