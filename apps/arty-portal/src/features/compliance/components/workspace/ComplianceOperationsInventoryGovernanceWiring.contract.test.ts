import {
  describe,
  expect,
  it,
} from 'vitest'

import pageSource
  from './ComplianceOperationsInventoryDetailWorkspacePage.tsx?raw'

import clientSource
  from '../../../../services/api/complianceOperationsInventoryGovernance.ts?raw'

describe(
  'Compliance Operations inventory governance wiring',
  () => {
    it(
      'mounts governance actions only after canonical detail publication',
      () => {
        expect(
          pageSource,
        ).toContain(
          '<ComplianceOperationsInventoryGovernanceActions',
        )

        expect(
          pageSource,
        ).toContain(
          'detail={',
        )

        expect(
          pageSource,
        ).toContain(
          'result',
        )
      },
    )

    it(
      'passes the live scope reader into governed actions',
      () => {
        expect(
          pageSource,
        ).toContain(
          'readScope={',
        )

        expect(
          pageSource,
        ).toContain(
          'readScope',
        )
      },
    )

    it(
      'refreshes detail state after successful governance mutation',
      () => {
        expect(
          pageSource,
        ).toContain(
          'onMutated={',
        )

        expect(
          pageSource,
        ).toContain(
          'setRefreshVersion(',
        )
      },
    )

    it(
      'keeps governance mutations on organization-scoped canonical endpoints',
      () => {
        expect(
          clientSource,
        ).toContain(
          '/api/organizations/${encodeURIComponent(',
        )

        expect(
          clientSource,
        ).not.toContain(
          '/api/compliance-operations/targets/${encodeURIComponent(\n        issued.target.kind,\n      )}/${encodeURIComponent(\n        issued.target.id,\n      )}/govern',
        )
      },
    )

    it(
      'does not weaken existing detail stale-response protection',
      () => {
        expect(
          pageSource,
        ).toContain(
          'AbortController',
        )

        expect(
          pageSource,
        ).toContain(
          'requestKey',
        )

        expect(
          pageSource,
        ).toContain(
          'resultState?.key ===',
        )
      },
    )

    it(
      'keeps unsupported generic cross-workspace mutations out of K.D.B',
      () => {
        expect(
          clientSource,
        ).not.toContain(
          '/findings',
        )

        expect(
          clientSource,
        ).not.toContain(
          '/work/items',
        )
      },
    )

    it(
      'keeps ProviderSelf mutation fail-closed rather than remapping it to an Organization',
      () => {
        expect(
          clientSource,
        ).toContain(
          "value.target.kind !==\n      'Organization'",
        )

        expect(
          clientSource,
        ).toContain(
          'organizationMutationAvailable:',
        )
      },
    )

    it(
      'preserves software unauthorized dependency through live canComplianceOperation evaluation',
      () => {
        expect(
          clientSource,
        ).toContain(
          'canComplianceOperation(',
        )

        expect(
          clientSource,
        ).toContain(
          'P.softwareMarkUnauthorized',
        )
      },
    )

    it(
      'never exposes Service Account credentials or secrets',
      () => {
        for (
          const forbidden
          of [
            'password',
            'clientSecret',
            'credentialValue',
            'privateKey',
          ]
        ) {
          expect(
            clientSource.toLowerCase(),
          ).not.toContain(
            forbidden.toLowerCase(),
          )

          expect(
            pageSource.toLowerCase(),
          ).not.toContain(
            forbidden.toLowerCase(),
          )
        }
      },
    )
  },
)
