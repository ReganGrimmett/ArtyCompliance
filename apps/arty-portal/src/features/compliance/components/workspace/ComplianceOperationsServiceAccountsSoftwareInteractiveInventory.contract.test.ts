import sharedCard
  from './ComplianceOperationsInventoryMetricCard.tsx?raw'

import serviceAccounts
  from './ComplianceOperationsServiceAccountsInventorySurface.tsx?raw'

import software
  from './ComplianceOperationsSoftwareInventorySurface.tsx?raw'

import workspace
  from './ComplianceOperationsInventoryWorkspacePage.tsx?raw'

import {
  describe,
  expect,
  it,
} from 'vitest'

describe(
  'Service Accounts and Software interactive Asset Inventory contract',
  () => {
    it(
      'uses the canonical Overview metric-card geometry and hover behavior',
      () => {
        for (
          const token
          of [
            'STEP240_ASSET_INVENTORY_CANONICAL_METRIC_CARD',
            'component="button"',
            "'translateY(-2px)'",
            'boxShadow:',
            '4',
            'borderColor:',
            'props.accent',
            'width:',
            '38',
            'variant="h4"',
          ]
        ) {
          expect(
            sharedCard,
          ).toContain(
            token,
          )
        }

        expect(
          serviceAccounts,
        ).toContain(
          '<ComplianceOperationsInventoryMetricCard',
        )

        expect(
          software,
        ).toContain(
          '<ComplianceOperationsInventoryMetricCard',
        )
      },
    )

    it(
      'renders all six Service Account KPI cards',
      () => {
        for (
          const label
          of [
            'Profiles',
            'Confirmed',
            'Candidates',
            'Inactive',
            'Privileged',
            'Pending Review',
          ]
        ) {
          expect(
            serviceAccounts,
          ).toContain(
            `'${label}'`,
          )
        }
      },
    )

    it(
      'renders the approved Service Account table',
      () => {
        for (
          const label
          of [
            'Account',
            'UPN',
            'Detection',
            'Subtype',
            'Privileged',
            'Signals',
            'Last Reviewed',
            'Next Review',
            'Risk / Review',
            'Actions',
          ]
        ) {
          expect(
            serviceAccounts,
          ).toContain(
            label,
          )
        }

        expect(
          serviceAccounts,
        ).toContain(
          'View',
        )

        expect(
          serviceAccounts,
        ).toContain(
          'props.onOpenRecord(',
        )
      },
    )

    it(
      'maps Service Account cards to canonical query authority',
      () => {
        for (
          const token
          of [
            'detectionStatuses:',
            "'Possible,Likely'",
            'privilegedOnly:',
            'inactiveOnly:',
            'pendingReviewOnly:',
            'props.onFilter(',
          ]
        ) {
          expect(
            serviceAccounts,
          ).toContain(
            token,
          )
        }
      },
    )

    it(
      'renders all six Software KPI cards',
      () => {
        for (
          const label
          of [
            'Products',
            'Installations',
            'Authorized',
            'Unauthorized',
            'Pending Review',
            'Publishers',
          ]
        ) {
          expect(
            software,
          ).toContain(
            `'${label}'`,
          )
        }
      },
    )

    it(
      'renders the approved Software table',
      () => {
        for (
          const label
          of [
            'Software',
            'Publisher',
            'Governance',
            'Versions',
            'Installations',
            'Devices',
            'Risk / Review',
            'Last Observed',
            'Actions',
          ]
        ) {
          expect(
            software,
          ).toContain(
            label,
          )
        }

        expect(
          software,
        ).toContain(
          'View',
        )

        expect(
          software,
        ).toContain(
          'props.onOpenRecord(',
        )
      },
    )

    it(
      'maps Software cards to canonical filter and grouping authority',
      () => {
        for (
          const token
          of [
            'governanceStatuses:',
            "'Authorized'",
            "'Unauthorized'",
            'focusOnly:',
            "groupBy:",
            "'publisher'",
            'pendingReviewOnly:',
            'props.onFilter(',
          ]
        ) {
          expect(
            software,
          ).toContain(
            token,
          )
        }
      },
    )

    it(
      'preserves table controls selection export list grid and paging',
      () => {
        for (
          const source
          of [
            serviceAccounts,
            software,
          ]
        ) {
          for (
            const token
            of [
              'Columns',
              'Export',
              'List view',
              'Grid view',
              '<TablePagination',
              '<Checkbox',
              '<MoreVertRoundedIcon',
              'props.canExport',
              'props.onOpenRecord(',
            ]
          ) {
            expect(
              source,
            ).toContain(
              token,
            )
          }
        }
      },
    )

    it(
      'uses dedicated Service Accounts and Software surfaces below the shared filter bar',
      () => {
        expect(
          workspace,
        ).toContain(
          '<ComplianceOperationsServiceAccountsInventorySurface',
        )

        expect(
          workspace,
        ).toContain(
          '<ComplianceOperationsSoftwareInventorySurface',
        )
      },
    )
  },
)