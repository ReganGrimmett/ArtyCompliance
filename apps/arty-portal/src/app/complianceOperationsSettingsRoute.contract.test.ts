import {
  describe,
  expect,
  it,
} from 'vitest'

import routerSource
  from './router.tsx?raw'

import workspaceSource
  from '../features/compliance/components/workspace/ComplianceOperationsWorkspacePage.tsx?raw'

describe(
  'Compliance Operations settings routing contract',
  () => {
    it(
      'registers the persistent Compliance Operations settings route',
      () => {
        expect(
          routerSource,
        ).toContain(
          "path: 'compliance/settings'",
        )

        expect(
          routerSource,
        ).toContain(
          '<ComplianceOperationsSettingsWorkspacePage />',
        )
      },
    )

    it(
      'protects settings with the existing Compliance Operations workspace boundary',
      () => {
        const index =
          routerSource.indexOf(
            "path: 'compliance/settings'",
          )

        expect(
          index,
        ).toBeGreaterThanOrEqual(
          0,
        )

        expect(
          routerSource.slice(
            index,
            index +
              500,
          ),
        ).toContain(
          '.complianceWorkspaceView',
        )
      },
    )

    it(
      'links Settings from the Compliance Operations subworkspace navigation',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          "'/compliance/settings'",
        )

        expect(
          workspaceSource,
        ).toContain(
          'Settings',
        )
      },
    )

    it(
      'does not create a separate top-level settings route for Compliance Operations',
      () => {
        expect(
          routerSource,
        ).not.toContain(
          "path: 'compliance-settings'",
        )
      },
    )
  },
)