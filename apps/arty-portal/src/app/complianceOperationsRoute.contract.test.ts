import {
  describe,
  expect,
  it,
} from 'vitest'

import navigationSource
  from './navigation.ts?raw'

import routerSource
  from './router.tsx?raw'

describe(
  'Compliance Operations route and primary navigation contract',
  () => {
    it(
      'gates the primary navigation with Compliance Operations workspace authority',
      () => {
        const labelIndex =
          navigationSource.indexOf(
            "label: 'Compliance Operations'",
          )

        expect(
          labelIndex,
        ).toBeGreaterThanOrEqual(
          0,
        )

        const blockEnd =
          navigationSource.indexOf(
            '  },',
            labelIndex,
          )

        expect(
          blockEnd,
        ).toBeGreaterThan(
          labelIndex,
        )

        const block =
          navigationSource.slice(
            labelIndex,
            blockEnd,
          )

        expect(
          block,
        ).toContain(
          "path: '/compliance'",
        )

        expect(
          block,
        ).toContain(
          'artyPermissions.complianceWorkspaceView',
        )

        expect(
          block,
        ).not.toContain(
          'artyPermissions.assessmentView',
        )
      },
    )

    it(
      'routes compliance through the canonical permission guard and live workspace page',
      () => {
        expect(
          routerSource,
        ).toContain(
          "path: 'compliance'",
        )

        expect(
          routerSource,
        ).toContain(
          '.complianceWorkspaceView',
        )

        expect(
          routerSource,
        ).toContain(
          '<ComplianceOperationsWorkspacePage />',
        )
      },
    )

    it(
      'imports exactly one canonical Compliance Operations workspace page',
      () => {
        const marker =
          "import ComplianceOperationsWorkspacePage from '../features/compliance/components/workspace/ComplianceOperationsWorkspacePage'"

        expect(
          routerSource.split(
            marker,
          ).length -
            1,
        ).toBe(
          1,
        )
      },
    )
  },
)