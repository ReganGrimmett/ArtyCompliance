import {
  describe,
  expect,
  it,
} from 'vitest'

import chrome
  from './ComplianceOperationsWorkspaceChrome.tsx?raw'

import banner
  from './ComplianceOperationsPendingChangeBanner.tsx?raw'

import overview
  from './ComplianceOperationsWorkspacePage.tsx?raw'

import metricCard
  from './ComplianceOperationsMetricCard.tsx?raw'

describe(
  'Compliance Operations canonical Arty visual scale contract',
  () => {
    it(
      'inherits the global Arty visual system instead of defining a parallel workspace theme',
      () => {
        expect(
          chrome,
        ).toContain(
          'data-testid="compliance-operations-density-root"',
        )

        for (
          const forbidden
          of [
            "'& .MuiTypography-h4'",
            "'& .MuiTypography-h5'",
            "'& .MuiTypography-h6'",
            "'& .MuiTypography-body1'",
            "'& .MuiTypography-body2'",
            "'& .MuiTypography-caption'",
            "'& .MuiTypography-overline'",
            "'& .MuiButton-root'",
            "'& .MuiChip-root'",
            "'& .MuiCardContent-root'",
            "'& .MuiAlert-root'",
          ]
        ) {
          expect(
            chrome,
          ).not.toContain(
            forbidden,
          )
        }
      },
    )

    it(
      'renders Overview metrics through the shared canonical metric card',
      () => {
        expect(
          overview,
        ).toContain(
          '<ComplianceOperationsMetricCard',
        )

        expect(
          overview,
        ).not.toContain(
          'function MetricTile(',
        )

        expect(
          metricCard,
        ).toContain(
          '<CardContent',
        )

        expect(
          metricCard,
        ).toContain(
          'variant="overline"',
        )

        expect(
          metricCard,
        ).toContain(
          'variant="h4"',
        )

        expect(
          metricCard,
        ).toContain(
          'variant="body2"',
        )
      },
    )

    it(
      'does not use the oversized standalone KPI typography from the earlier Compliance GUI',
      () => {
        expect(
          metricCard,
        ).not.toContain(
          "'2.4rem'",
        )

        expect(
          metricCard,
        ).not.toContain(
          "'3rem'",
        )

        expect(
          metricCard,
        ).not.toContain(
          'minHeight: 88',
        )

        expect(
          metricCard,
        ).toContain(
          'minHeight: 56',
        )
      },
    )

    it(
      'keeps the pending-change disclosure on canonical Arty control sizing',
      () => {
        expect(
          banner,
        ).toMatch(
          /minWidth:\s*38,[\s\S]*?width:\s*38,/,
        )
      },
    )
  },
)