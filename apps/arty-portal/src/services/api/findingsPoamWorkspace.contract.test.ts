import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  buildFindingInventoryQuery,
} from './findingsWorkspace'

import {
  buildPoamInventoryQuery,
} from './poamWorkspace'

import findingSource
  from './findingsWorkspace.ts?raw'

import poamSource
  from './poamWorkspace.ts?raw'

import legacyPoamSource
  from './poam.ts?raw'

describe(
  'Findings / POA&M API contracts',
  () => {
    it(
      'serializes canonical Finding portfolio query state',
      () => {
        const query =
          buildFindingInventoryQuery({
            search:
              'access',
            status:
              'Open',
            severity:
              'High',
            includeArchived:
              true,
            sortBy:
              'updated',
            sortDirection:
              'desc',
            page:
              2,
            pageSize:
              100,
          })

        expect(
          query,
        ).toContain(
          'search=access',
        )

        expect(
          query,
        ).toContain(
          'status=Open',
        )

        expect(
          query,
        ).toContain(
          'severity=High',
        )

        expect(
          query,
        ).toContain(
          'includeArchived=true',
        )
      },
    )

    it(
      'serializes canonical POA&M portfolio query state',
      () => {
        const query =
          buildPoamInventoryQuery({
            search:
              'mfa',
            status:
              'Active',
            purpose:
              'CMMC',
            overdueOnly:
              true,
            includeArchived:
              true,
            sortBy:
              'due',
            sortDirection:
              'asc',
            page:
              3,
            pageSize:
              50,
          })

        for (
          const marker
          of [
            'search=mfa',
            'status=Active',
            'purpose=CMMC',
            'overdueOnly=true',
            'includeArchived=true',
            'sortBy=due',
            'sortDirection=asc',
            'page=3',
            'pageSize=50',
          ]
        ) {
          expect(
            query,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'uses target organization routes for both canonical portfolios',
      () => {
        expect(
          findingSource,
        ).toContain(
          '/api/organizations/${organizationId}/findings/inventory',
        )

        expect(
          findingSource,
        ).toContain(
          '/api/organizations/${organizationId}/findings/summary',
        )

        expect(
          poamSource,
        ).toContain(
          '/api/organizations/${organizationId}/poam/inventory',
        )

        expect(
          poamSource,
        ).toContain(
          '/api/organizations/${organizationId}/poam/summary',
        )
      },
    )

    it(
      'corrects the legacy POA&M detail client to the canonical target scoped route',
      () => {
        expect(
          legacyPoamSource,
        ).toContain(
          '`/api/organizations/${organizationId}/poam/${planId}`',
        )

        expect(
          legacyPoamSource,
        ).not.toContain(
          '`${poamBase(',
        )
      },
    )
  },
)
