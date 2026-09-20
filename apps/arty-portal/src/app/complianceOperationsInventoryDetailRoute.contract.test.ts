import {
  describe,
  expect,
  it,
} from 'vitest'

import routerSource
  from './router.tsx?raw'

describe(
  'Compliance Operations inventory detail route contract',
  () => {
    it(
      'mounts one subordinate canonical inventory detail route',
      () => {
        expect(
          routerSource.match(
            /path:\s*['"]compliance\/inventory\/:area\/:recordId['"]/g,
          )?.length,
        ).toBe(
          1,
        )
      },
    )

    it(
      'routes detail through the dedicated inventory detail workspace page',
      () => {
        expect(
          routerSource,
        ).toContain(
          'ComplianceOperationsInventoryDetailWorkspacePage',
        )

        expect(
          routerSource,
        ).toContain(
          '<ComplianceOperationsInventoryDetailWorkspacePage />',
        )
      },
    )

    it(
      'keeps the outer workspace permission gate on the detail route',
      () => {
        const routeIndex =
          routerSource.indexOf(
            "path: 'compliance/inventory/:area/:recordId'",
          )

        const nextRoute =
          routerSource.indexOf(
            'path:',
            routeIndex +
              10,
          )

        const routeBlock =
          routerSource.slice(
            routeIndex,
            nextRoute >
              routeIndex
              ? nextRoute
              : undefined,
          )

        expect(
          routeBlock,
        ).toContain(
          'PermissionRoute',
        )

        expect(
          routeBlock,
        ).toContain(
          '.complianceWorkspaceView',
        )
      },
    )
  },
)
