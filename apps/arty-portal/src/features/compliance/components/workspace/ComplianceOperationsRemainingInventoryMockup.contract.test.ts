import {
  describe,
  expect,
  it,
} from 'vitest'

import surface
  from './ComplianceOperationsRemainingInventorySurface.tsx?raw'

import workspace
  from './ComplianceOperationsInventoryWorkspacePage.tsx?raw'

describe(
  'Asset Inventory remaining tab mockup alignment',
  () => {
    it(
      'uses the dedicated reusable remaining inventory surface',
      () => {
        expect(
          surface,
        ).toContain(
          'STEP240_REMAINING_INVENTORY_MOCKUP_ALIGNMENT',
        )

        expect(
          workspace,
        ).toContain(
          '<ComplianceOperationsRemainingInventorySurface',
        )

        expect(
          workspace,
        ).toContain(
          'isComplianceRemainingInventoryArea',
        )
      },
    )

    it(
      'uses six equal KPI cards for all five remaining inventory areas',
      () => {
        expect(
          surface,
        ).toContain(
          "'repeat(6, minmax(0, 1fr))'",
        )

        for (
          const label
          of [
            'Total Devices',
            'Managed Devices',
            'CUI Devices',
            'Missing Defender',
            'Missing Intune',
            'Total Groups',
            'Security Enabled',
            'Dynamic',
            'Role Assignable',
            'Privileged Groups',
            'Privileged Users',
            'Assignments',
            'Active',
            'Eligible',
            'PIM',
            'Profiles',
            'Confirmed',
            'Candidates',
            'Inactive',
            'Privileged',
            'Products',
            'Installations',
            'Authorized',
            'Unauthorized',
            'Pending Review',
            'Publishers',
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
      'uses first class tenant wide summary projections for managed devices publishers and pending reviews',
      () => {
        for (
          const field
          of [
            'managedDevices',
            'pendingReviewDevices',
            'pendingReviewGroups',
            'pendingReviewAssignments',
            'pendingReviewProfiles',
            'pendingReviewProducts',
            'publisherCount',
          ]
        ) {
          expect(
            surface,
          ).toContain(
            field,
          )
        }

        expect(
          surface,
        ).toMatch(
          /props\.response\s*\.summary/,
        )

        expect(
          surface,
        ).toMatch(
          /props\.response\s*\.totalCount/,
        )
      },
    )

    it(
      'renders the approved domain specific human readable table vocabulary',
      () => {
        for (
          const label
          of [
            'Owner / Primary User',
            'Management',
            'Risk / Review',
            'Access Profile',
            'Privileged Assignments',
            'Group / Source',
            'Detection',
            'Signals',
            'Next Review',
            'Governance',
            'Versions',
            'Devices',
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
      'preserves column selection list grid export grouping sorting and server pagination',
      () => {
        for (
          const marker
          of [
            'Columns',
            'Export',
            'List view',
            'Grid view',
            'groupFields',
            'props.state.groupBy',
            'TableSortLabel',
            'TablePagination',
            'rowsPerPageOptions',
            'props.onSort',
            'props.onPage',
            'props.onPageSize',
          ]
        ) {
          expect(
            surface,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'keeps export permission aware for every inventory domain',
      () => {
        for (
          const permission
          of [
            'P.usersExport',
            'P.devicesExport',
            'P.groupsExport',
            'P.privilegedAccessExport',
            'P.serviceAccountsExport',
            'P.softwareExport',
          ]
        ) {
          expect(
            workspace,
          ).toContain(
            permission,
          )
        }

        expect(
          surface,
        ).toContain(
          'disabled={\n                !props.canExport',
        )
      },
    )

    it(
      'preserves canonical record and change review drill down behavior',
      () => {
        expect(
          surface,
        ).toContain(
          'props.onOpenRecord',
        )

        expect(
          surface,
        ).toContain(
          "'changes'",
        )

        expect(
          surface,
        ).not.toContain(
          'roleStableKey',
        )

        expect(
          surface,
        ).toContain(
          'roleDisplayName',
        )
      },
    )
  },
)