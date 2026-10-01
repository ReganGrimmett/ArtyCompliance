import surface from './ComplianceOperationsUsersInventorySurface.tsx?raw'
import workspace from './ComplianceOperationsInventoryWorkspacePage.tsx?raw'
import {
  describe,
  expect,
  it,
} from 'vitest'

describe(
  'Asset Inventory Users GUI mockup alignment',
  () => {
    it(
      'uses the dedicated mockup-aligned Users surface',
      () => {
        expect(
          surface,
        ).toContain(
          'STEP240_USERS_MOCKUP_ALIGNMENT',
        )

        expect(
          workspace,
        ).toContain(
          '<ComplianceOperationsUsersInventorySurface',
        )
      },
    )

    it(
      'renders all six required Users KPI cards',
      () => {
        for (
          const label of
          [
            'Total Users',
            'Active Users',
            'Guests',
            'Privileged Users',
            'Pending Review',
            'Inactive Users',
          ]
        ) {
          expect(
            surface,
          ).toContain(
            `label:\n              '${label}'`,
          )
        }
      },
    )

    it(
      'matches the Overview six-column desktop card grid',
      () => {
        expect(
          surface,
        ).toContain(
          "'repeat(6, minmax(0, 1fr))'",
        )

        expect(
          surface,
        ).toContain(
          "borderRadius:\n          2.5",
        )
      },
    )

    it(
      'provides the mockup user-table columns',
      () => {
        for (
          const label of
          [
            'User',
            'Status',
            'Access / Role',
            'Groups',
            'Last Sign-in',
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
      },
    )

    it(
      'provides column selection export and list-grid controls',
      () => {
        expect(
          surface,
        ).toContain(
          'Columns',
        )

        expect(
          surface,
        ).toContain(
          'Export',
        )

        expect(
          surface,
        ).toContain(
          'List view',
        )

        expect(
          surface,
        ).toContain(
          'Grid view',
        )
      },
    )

    it(
      'keeps user export permission aware',
      () => {
        expect(
          surface,
        ).toContain(
          'disabled={\n                !props.canExport',
        )

        expect(
          workspace,
        ).toContain(
          'P.usersExport',
        )
      },
    )

    it(
      'uses backend-projected group and privileged counts rather than invented labels',
      () => {
        expect(
          surface,
        ).toContain(
          'row.groupCount',
        )

        expect(
          surface,
        ).toContain(
          'row.privilegedRoleCount',
        )

        expect(
          surface,
        ).not.toContain(
          "'Compliance', 'Security'",
        )
      },
    )

    it(
      'retains canonical pagination sorting and detail navigation',
      () => {
        expect(
          surface,
        ).toContain(
          '<TablePagination',
        )

        expect(
          surface,
        ).toContain(
          'props.onSort(',
        )

        expect(
          workspace,
        ).toContain(
          'buildComplianceInventoryDetailPath(',
        )
      },
    )
  },
)