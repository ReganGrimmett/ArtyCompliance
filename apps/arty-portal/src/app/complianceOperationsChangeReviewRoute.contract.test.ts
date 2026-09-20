import {
  describe,
  expect,
  it,
} from 'vitest'

import routerSource
  from './router.tsx?raw'

describe(
  'Compliance Operations Change Review routes',
  () => {
    it(
      'registers one Change Review Center route and one subordinate detail route',
      () => {
        expect(
          routerSource.match(
            /path:\s*['"]compliance\/change-reviews['"]/g,
          )?.length,
        ).toBe(
          1,
        )

        expect(
          routerSource.match(
            /path:\s*['"]compliance\/change-reviews\/:changeReviewId['"]/g,
          )?.length,
        ).toBe(
          1,
        )
      },
    )

    it(
      'routes through dedicated Change Review workspace pages',
      () => {
        expect(
          routerSource,
        ).toContain(
          '<ComplianceOperationsChangeReviewWorkspacePage />',
        )
        expect(
          routerSource,
        ).toContain(
          '<ComplianceOperationsChangeReviewDetailWorkspacePage />',
        )
      },
    )

    it(
      'keeps the canonical outer workspace permission gate on both routes',
      () => {
        for (
          const route
          of [
            "path: 'compliance/change-reviews'",
            "path: 'compliance/change-reviews/:changeReviewId'",
          ]
        ) {
          const start =
            routerSource.indexOf(
              route,
            )
          const block =
            routerSource.slice(
              start,
              start +
                520,
            )

          expect(
            start,
          ).toBeGreaterThan(
            -1,
          )
          expect(
            block,
          ).toContain(
            '.complianceWorkspaceView',
          )
        }
      },
    )
  },
)