import surface
  from './ComplianceOperationsPrivilegedAccessInventorySurface.tsx?raw'

import workspace
  from './ComplianceOperationsInventoryWorkspacePage.tsx?raw'

import {
  describe,
  expect,
  it,
} from 'vitest'

describe(
  'Privileged Access interactive Asset Inventory contract',
  () => {
    it(
      'uses the dedicated mockup aligned Privileged Access surface',
      () => {
        expect(
          surface,
        ).toContain(
          'STEP240_PRIVILEGED_ACCESS_INTERACTIVE_MOCKUP_ALIGNMENT',
        )

        expect(
          workspace,
        ).toContain(
          '<ComplianceOperationsPrivilegedAccessInventorySurface',
        )
      },
    )

    it(
      'renders all six approved Privileged Access cards',
      () => {
        for (
          const label
          of [
            'Privileged Users',
            'Assignments',
            'Active',
            'Eligible',
            'PIM',
            'Pending Review',
          ]
        ) {
          expect(
            surface,
          ).toContain(
            `'${label}'`,
          )
        }
      },
    )

    it(
      'uses Overview equivalent six card geometry',
      () => {
        expect(
          surface,
        ).toContain(
          "'repeat(6, minmax(0, 1fr))'",
        )

        expect(
          surface,
        ).toContain(
          'borderRadius:',
        )

        expect(
          surface,
        ).toContain(
          '<CardActionArea',
        )

        expect(
          surface,
        ).toContain(
          'Baseline pending',
        )
      },
    )

    it(
      'maps interactive cards to canonical server backed filters',
      () => {
        for (
          const token
          of [
            'assignmentStates',
            "'Active'",
            "'Eligible'",
            'focusOnly:',
            'pendingReviewOnly:',
            'props.onFilter(',
          ]
        ) {
          expect(
            surface,
          ).toContain(
            token,
          )
        }
      },
    )

    it(
      'matches the approved Privileged Access table design',
      () => {
        for (
          const label
          of [
            'User',
            'Role',
            'State',
            'Path',
            'Scope',
            'Group / Source',
            'PIM',
            'Last Observed',
            'Risk / Review',
            'Actions',
          ]
        ) {
          expect(
            surface,
          ).toContain(
            label,
          )
        }

        expect(
          surface,
        ).toContain(
          'View',
        )

        expect(
          surface,
        ).toContain(
          '<MoreVertRoundedIcon',
        )
      },
    )

    it(
      'preserves columns export list grid paging and canonical drill down',
      () => {
        for (
          const token
          of [
            'Columns',
            'Export',
            'List view',
            'Grid view',
            '<TablePagination',
            'props.canExport',
            'props.onOpenRecord(',
          ]
        ) {
          expect(
            surface,
          ).toContain(
            token,
          )
        }
      },
    )

    it(
      'uses permission bounded review and group visibility rather than synthetic compliance data',
      () => {
        for (
          const token
          of [
            'pendingReviewCount',
            'groupDetailsVisible',
            'Restricted',
            'Review clear',
            'Group inherited',
          ]
        ) {
          expect(
            surface,
          ).toContain(
            token,
          )
        }

        expect(
          surface,
        ).not.toContain(
          "label=\"Compliant\"",
        )
      },
    )

    it(
      'renders the assignment summary separator through a JSX expression instead of raw escape text',
      () => {
        expect(
          surface,
        ).toContain(
          "assignments {' \\u00B7 '} {",
        )

        expect(
          surface,
        ).not.toContain(
          'assignments \\u00B7 {',
        )

        expect(
          surface,
        ).toContain(
          'STEP240R9D_PRIVILEGED_SEPARATOR_ENCODING',
        )
      },
    )  },
)