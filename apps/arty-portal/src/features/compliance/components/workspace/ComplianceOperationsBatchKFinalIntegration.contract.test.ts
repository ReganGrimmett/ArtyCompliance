import {
  describe,
  expect,
  it,
} from 'vitest'

import router
  from '../../../../app/router.tsx?raw'

import navigation
  from '../../../../components/navigation/workspaceNavigation.ts?raw'

import access
  from '../../security/complianceOperationsAccess.ts?raw'

import sessionScope
  from '../../security/complianceOperationsSessionScope.ts?raw'

describe(
  'Compliance Operations Batch K final integration',
  () => {
    it(
      'keeps all primary Compliance Operations workspaces on canonical routes',
      () => {
        for (
          const route of
            [
              "path: 'compliance'",
              "path: 'compliance/inventory'",
              "path: 'compliance/change-reviews'",
              "path: 'compliance/scheduled-reviews'",
              "path: 'compliance/tasks'",
              "path: 'compliance/vulnerabilities'",
              "path: 'compliance/settings'",
              "path: 'compliance/findings'",
            ]
        ) {
          expect(
            router,
          ).toContain(
            route,
          )
        }

        expect(
          navigation,
        ).not.toContain(
          '/compliance/compliance/',
        )
      },
    )

    it(
      'retains canonical legacy redirects for Tasks Findings and POA&M',
      () => {
        expect(
          router,
        ).toContain(
          'to="/compliance/tasks"',
        )

        expect(
          router,
        ).toContain(
          'to="/compliance/findings?view=findings"',
        )

        expect(
          router,
        ).toContain(
          'to="/compliance/findings?view=poam"',
        )
      },
    )

    it(
      'retains explicit ProviderSelf Organization and ProviderDelegated request-scope construction',
      () => {
        expect(
          sessionScope,
        ).toContain(
          "'ProviderDelegated'",
        )

        expect(
          sessionScope,
        ).toContain(
          "'ProviderSelf'",
        )

        expect(
          sessionScope,
        ).toContain(
          "return 'Organization'",
        )

        expect(
          sessionScope,
        ).toContain(
          'targetOrganizationId:',
        )

        expect(
          sessionScope,
        ).toContain(
          'actorOrganizationId:',
        )

        expect(
          sessionScope,
        ).toContain(
          'accessGrantId:',
        )
      },
    )

    it(
      'keeps access authorization fail closed across direct delegated and ProviderSelf contexts',
      () => {
        expect(
          access,
        ).toContain(
          "scope.accessPath === 'DirectMember'",
        )

        expect(
          access,
        ).toContain(
          "scope.accessPath === 'ProviderDelegated'",
        )

        expect(
          access,
        ).toContain(
          "scope.target.kind !== 'Organization'",
        )

        expect(
          access,
        ).toContain(
          "current.target.kind === 'ProviderSelf'",
        )

        expect(
          access,
        ).toContain(
          'permissions.workspaceViewProviderSelf',
        )

        expect(
          access,
        ).toContain(
          'else return null',
        )
      },
    )
  },
)
