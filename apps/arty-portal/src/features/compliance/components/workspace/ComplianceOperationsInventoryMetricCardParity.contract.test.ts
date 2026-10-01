import sharedCard
  from './ComplianceOperationsInventoryMetricCard.tsx?raw'

import overview
  from './ComplianceOperationsInventoryWorkspacePage.tsx?raw'

import privileged
  from './ComplianceOperationsPrivilegedAccessInventorySurface.tsx?raw'

import {
  describe,
  expect,
  it,
} from 'vitest'

describe(
  'Asset Inventory canonical metric-card parity',
  () => {
    it(
      'uses one shared metric-card implementation for Overview and Privileged Access',
      () => {
        expect(
          overview,
        ).toContain(
          '<ComplianceOperationsInventoryMetricCard',
        )

        expect(
          privileged,
        ).toContain(
          '<ComplianceOperationsInventoryMetricCard',
        )
      },
    )

    it(
      'preserves the canonical Overview hover interaction',
      () => {
        for (
          const token
          of [
            "'transform 150ms ease, box-shadow 150ms ease, border-color 150ms ease'",
            "'&:hover'",
            "'translateY(-2px)'",
            'boxShadow:',
            '4',
            'borderColor:',
            'props.accent',
          ]
        ) {
          expect(
            sharedCard,
          ).toContain(
            token,
          )
        }
      },
    )

    it(
      'preserves canonical Overview card geometry and typography',
      () => {
        for (
          const token
          of [
            'component="button"',
            "'background.paper'",
            "'1px solid'",
            'borderRadius:',
            '2.5',
            'width:',
            '38',
            'height:',
            '38',
            'spacing={1.5}',
            'variant="subtitle2"',
            'variant="h4"',
            'fontVariantNumeric:',
            "'tabular-nums'",
          ]
        ) {
          expect(
            sharedCard,
          ).toContain(
            token,
          )
        }
      },
    )

    it(
      'keeps Privileged Access baseline presentation in the same Overview indicator position',
      () => {
        expect(
          privileged,
        ).toContain(
          '<BaselineIndicator />',
        )

        expect(
          privileged,
        ).toContain(
          'Baseline pending',
        )

        expect(
          privileged,
        ).toContain(
          'vs. last 30 days',
        )
      },
    )
  },
)