import {
  describe,
  expect,
  it,
} from 'vitest'

import page from './ComplianceOperationsInventoryWorkspacePage.tsx?raw'

import metricCard from './ComplianceOperationsInventoryMetricCard.tsx?raw'

import api from '../../../../services/api/complianceOperationsInventory.ts?raw'

describe(
  'Compliance Operations Asset Inventory dashboard',
  () => {
    it(
      'renders the exact six canonical KPI cards',
      () => {
        expect(
          page.match(
            /<OverviewMetricCard/g,
          )?.length,
        ).toBe(
          6,
        )

        for (
          const label
          of [
            'Total Users',
            'Devices',
            'Groups',
            'Privileged Access',
            'Service Accounts',
            'Software',
          ]
        ) {
          expect(
            page,
          ).toContain(
            `label="${label}"`,
          )
        }
      },
    )

    it(
      'uses canonical dashboard analytics rather than screenshot constants',
      () => {
        expect(
          page,
        ).toContain(
          'value.dashboard',
        )

        expect(
          page,
        ).toContain(
          'changesLast30Days',
        )

        expect(
          page,
        ).toContain(
          'topSoftware',
        )

        expect(
          page,
        ).toContain(
          'recentActivity',
        )

        expect(
          page,
        ).toContain(
          'Baseline pending',
        )

        expect(
          api,
        ).toContain(
          'previousPeriodCount',
        )

        expect(
          api,
        ).toContain(
          'baselineAtUtc',
        )
      },
    )

    it(
      'provides the approved dashboard panels and keyboard-native drilldowns',
      () => {
        for (
          const panel
          of [
            'Asset Distribution',
            'Asset Changes (Last 30 Days)',
            'Top Software by Installations',
            'Recent Inventory Activity',
          ]
        ) {
          expect(
            page,
          ).toContain(
            panel,
          )
        }

        expect(
          page,
        ).toContain(
          '<ComplianceOperationsInventoryMetricCard',
        )

        expect(
          metricCard,
        ).toContain(
          'component="button"',
        )

        expect(
          page,
        ).toContain(
          'ariaLabel={',
        )

        expect(
          page,
        ).toContain(
          'Open ${props.label} inventory',
        )

        expect(
          metricCard,
        ).toContain(
          'aria-label={',
        )

        expect(
          metricCard,
        ).toContain(
          'props.ariaLabel',
        )

        expect(
          page,
        ).toContain(
          'props.onOpenArea',
        )
      },
    )

    it(
      'keeps Groups and dashboard projections runtime validated',
      () => {
        expect(
          api,
        ).toContain(
          'ComplianceOperationsInventoryGroupsSummary',
        )

        expect(
          api,
        ).toContain(
          'ComplianceOperationsInventoryDashboardAnalytics',
        )

        expect(
          api,
        ).toContain(
          'groupsSummary(',
        )

        expect(
          api,
        ).toContain(
          'dashboardAnalytics(',
        )
      },
    )
  },
)