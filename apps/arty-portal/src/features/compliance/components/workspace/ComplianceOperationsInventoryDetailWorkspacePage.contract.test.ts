import {
  retainComplianceInventoryDetail,
} from '../../models/complianceOperationsInventoryDetailSessionModel'

import {
  describe,
  expect,
  it,
} from 'vitest'

import source
  from './ComplianceOperationsInventoryDetailWorkspacePage.tsx?raw'

describe(
  'Compliance Operations inventory detail workspace shell contract',
  () => {
    it(
      'binds the route to the active Arty workspace security scope',
      () => {
        for (
          const marker
          of [
            'useParams',
            'useArtySession',
            'complianceOperationsRequestScope',
            'complianceScopeKey',
            'complianceInventoryDetailVisible',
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
      'loads through the canonical target-aware detail client and rejects stale publication by request key',
      () => {
        expect(
          source,
        ).toContain(
          'getComplianceOperationsInventoryDetail(',
        )

        // STEP240OBR33CR2AVR1_DETAIL_PUBLICATION_CONTRACT
        const publicationSource = source.replace(/\s+/g, '')

        expect(publicationSource).toContain(
          'constresult=retainComplianceInventoryDetail(resultState,resourceKey,requestKey,completedKey,)',
        )

        expect(publicationSource).toContain(
          'if(active&&!controller.signal.aborted){setResultState({key:requestKey,resourceKey,value,})',
        )

        expect(publicationSource).toContain(
          'return()=>{active=falsecontroller.abort()}',
        )

        expect(publicationSource).toContain(
          '<ComplianceOperationsInventoryGovernanceActionskey={resourceKey}',
        )

        const openingDetail = { concurrencyToken: 'opening-token' }
        const publishedDetail = {
          key: 'request-1',
          resourceKey: 'organization-a|session-a|users|user-a',
          value: openingDetail,
        }

        // A refresh may retain only the same authorized resource.
        expect(retainComplianceInventoryDetail(
          publishedDetail,
          publishedDetail.resourceKey,
          'request-2',
          'request-1',
        )).toBe(openingDetail)

        // A completed failed refresh must remove retained content.
        expect(retainComplianceInventoryDetail(
          publishedDetail,
          publishedDetail.resourceKey,
          'request-2',
          'request-2',
        )).toBeNull()

        // Resource isolation must hold even if request keys match.
        for (const otherResource of [
          null,
          'organization-b|session-a|users|user-a',
          'organization-a|session-b|users|user-a',
          'organization-a|session-a|users|user-b',
          'organization-a|session-a|devices|user-a',
        ]) {
          expect(retainComplianceInventoryDetail(
            publishedDetail,
            otherResource,
            'request-1',
            'request-1',
          )).toBeNull()
        }

        // A completed successful refresh publishes its new authority.
        const refreshedDetail = { concurrencyToken: 'refreshed-token' }

        expect(retainComplianceInventoryDetail(
          {
            ...publishedDetail,
            key: 'request-2',
            value: refreshedDetail,
          },
          publishedDetail.resourceKey,
          'request-2',
          'request-2',
        )).toBe(refreshedDetail)

        expect(
          source,
        ).toContain(
          'errorState?.key ===',
        )

        expect(
          source,
        ).toContain(
          'AbortController',
        )
      },
    )

    it(
      'renders explicit invalid route, unavailable scope, and unauthorized area states',
      () => {
        expect(
          source,
        ).toContain(
          'The requested Asset Inventory detail route is invalid.',
        )

        expect(
          source,
        ).toContain(
          'Inventory detail is unavailable for the current workspace access path.',
        )

        expect(
          source,
        ).toContain(
          'The current security context does not include',
        )
      },
    )

    it(
      'preserves target context and canonical return navigation',
      () => {
        expect(
          source,
        ).toContain(
          'targetOrganizationName',
        )

        expect(
          source,
        ).toContain(
          'Provider delegated',
        )

        expect(
          source,
        ).toContain(
          'Provider self',
        )

        expect(
          source,
        ).toContain(
          'complianceInventoryReturnPath(',
        )

        expect(
          source,
        ).toContain(
          'Back to Asset Inventory',
        )
      },
    )

    it(
      'renders responsive summary cards and delegates fail-closed domain sections without raw JSON',
      () => {
        expect(
          source,
        ).toContain(
          '<ComplianceOperationsInventoryDetailPanels',
        )

        expect(
          source,
        ).toContain(
          'onOpenInventoryRecord={',
        )

        expect(
          source,
        ).toContain(
          "'repeat(4,minmax(0,1fr))'",
        )

        expect(
          source,
        ).not.toContain(
          'JSON.stringify(',
        )

        expect(
          source,
        ).not.toContain(
          'NormalizedPayloadJson',
        )
      },
    )
  },
)
