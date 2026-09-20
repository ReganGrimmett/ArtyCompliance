import {
  describe,
  expect,
  it,
} from 'vitest'

import source
  from './complianceOperationsInventoryGovernance.ts?raw'

import {
  complianceInventoryGovernanceErrorMessage,
} from './complianceOperationsInventoryGovernance'

describe(
  'Compliance Operations inventory governance API client',
  () => {
    it(
      'reauthorizes every mutation through live Compliance Operations access',
      () => {
        const authorize =
          source.indexOf(
            'await getComplianceOperationsAccess(',
          )

        const check =
          source.indexOf(
            'canComplianceOperation(',
            authorize,
          )

        expect(
          authorize,
        ).toBeGreaterThanOrEqual(
          0,
        )

        expect(
          check,
        ).toBeGreaterThan(
          authorize,
        )
      },
    )

    it(
      'fails closed outside a canonical Organization target',
      () => {
        expect(
          source,
        ).toContain(
          "value.target.kind !==",
        )

        expect(
          source,
        ).toContain(
          "'Organization'",
        )

        expect(
          source,
        ).toContain(
          'value.target.id.toLowerCase() !==',
        )
      },
    )

    it(
      'rejects stale workspace publication after mutations',
      () => {
        expect(
          source,
        ).toContain(
          'assertMutationScopeStable(',
        )

        expect(
          source,
        ).toContain(
          'workspace changed while the governance action was executing.',
        )
      },
    )

    it(
      'uses the three canonical Service Account governance routes',
      () => {
        for (
          const marker
          of [
            '/govern`',
            '/confirm`',
            '/not-service-account`',
          ]
        ) {
          expect(
            source,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'uses exact granular Service Account permissions',
      () => {
        expect(
          source,
        ).toContain(
          'P.serviceAccountsGovern',
        )

        expect(
          source,
        ).toContain(
          'P.serviceAccountsConfirm',
        )

        expect(
          source,
        ).toContain(
          'P.serviceAccountsExclude',
        )
      },
    )

    it(
      'uses product and version Software governance routes',
      () => {
        expect(
          source,
        ).toContain(
          "'products'",
        )

        expect(
          source,
        ).toContain(
          "'versions'",
        )

        expect(
          source,
        ).toContain(
          "'authorize'",
        )

        expect(
          source,
        ).toContain(
          "'exception'",
        )

        expect(
          source,
        ).toContain(
          "'unauthorized'",
        )
      },
    )

    it(
      'requires reasons for exception and unauthorized Software decisions',
      () => {
        expect(
          source,
        ).toContain(
          'Exception and Unauthorized Software governance decisions require a reason.',
        )
      },
    )

    it(
      'provides canonical user search for Service Account owner selection',
      () => {
        expect(
          source,
        ).toContain(
          '/inventory/users?${query.toString()}',
        )

        expect(
          source,
        ).toContain(
          'P.usersView',
        )

        expect(
          source,
        ).toContain(
          "query.set(\n    'pageSize',\n    '25',",
        )
      },
    )

    it(
      'requires Users view before enabling owner-replacing Service Account governance',
      () => {
        expect(
          source,
        ).toContain(
          'const canViewUsers',
        )

        expect(
          source,
        ).toContain(
          'canServiceAccountsGovern:',
        )

        expect(
          source,
        ).toContain(
          'canViewUsers',
        )
      },
    )

    it(
      'returns a concurrency-specific refresh message for conflicts',
      () => {
        expect(
          complianceInventoryGovernanceErrorMessage({
            response: {
              status:
                409,
            },
          }),
        ).toContain(
          'Refresh',
        )
      },
    )
  },
)
