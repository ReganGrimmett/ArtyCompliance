import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  buildComplianceChangeReviewApiQuery,
  buildComplianceChangeReviewDetailPath,
  buildComplianceChangeReviewSubjectPath,
  complianceChangeReviewReturnPath,
  defaultComplianceChangeReviewQueryState,
  parseComplianceChangeReviewQueryState,
  serializeComplianceChangeReviewQueryState,
} from './complianceOperationsChangeReviewWorkspaceModel'

describe(
  'Compliance Operations Change Review workspace model',
  () => {
    it(
      'uses the canonical server defaults',
      () => {
        expect(
          defaultComplianceChangeReviewQueryState,
        ).toEqual({
          search: '',
          statuses: [],
          categories: [],
          assignedToMeOnly: false,
          overdueOnly: false,
          page: 1,
          pageSize: 25,
          sort: 'detected',
          direction: 'desc',
        })
      },
    )

    it(
      'parses only canonical statuses and categories',
      () => {
        const result =
          parseComplianceChangeReviewQueryState(
            new URLSearchParams(
              'statuses=Resolved,Pending,Bogus&categories=Software,Users,Other',
            ),
          )

        expect(
          result.statuses,
        ).toEqual([
          'Pending',
          'Resolved',
        ])

        expect(
          result.categories,
        ).toEqual([
          'Users',
          'Software',
        ])
      },
    )

    it(
      'fails URL state back to bounded paging and sorting defaults',
      () => {
        const result =
          parseComplianceChangeReviewQueryState(
            new URLSearchParams(
              'page=-4&pageSize=500&sort=unknown&direction=sideways',
            ),
          )

        expect(
          result.page,
        ).toBe(
          1,
        )
        expect(
          result.pageSize,
        ).toBe(
          25,
        )
        expect(
          result.sort,
        ).toBe(
          'detected',
        )
        expect(
          result.direction,
        ).toBe(
          'desc',
        )
      },
    )

    it(
      'round trips server-backed filters without inventing client-only state',
      () => {
        const state = {
          ...defaultComplianceChangeReviewQueryState,
          search:
            'CR-104',
          statuses: [
            'Pending',
            'Declined',
          ] as const,
          categories: [
            'Devices',
            'Software',
          ] as const,
          assignedToMeOnly:
            true,
          overdueOnly:
            true,
          page:
            3,
          pageSize:
            100 as const,
          sort:
            'due' as const,
          direction:
            'asc' as const,
        }

        const serialized =
          serializeComplianceChangeReviewQueryState(
            state,
          )

        expect(
          parseComplianceChangeReviewQueryState(
            serialized,
          ),
        ).toEqual(
          state,
        )
      },
    )

    it(
      'sends explicit normalized paging and sort values to the read API',
      () => {
        const query =
          buildComplianceChangeReviewApiQuery(
            defaultComplianceChangeReviewQueryState,
          )

        expect(
          query.get(
            'page',
          ),
        ).toBe(
          '1',
        )
        expect(
          query.get(
            'pageSize',
          ),
        ).toBe(
          '25',
        )
        expect(
          query.get(
            'sort',
          ),
        ).toBe(
          'detected',
        )
        expect(
          query.get(
            'direction',
          ),
        ).toBe(
          'desc',
        )
      },
    )

    it(
      'preserves normalized list state on detail navigation and return',
      () => {
        const id =
          '10000000-0000-0000-0000-000000000001'

        const detail =
          buildComplianceChangeReviewDetailPath(
            id,
            'statuses=Pending&page=2',
          )

        expect(
          detail,
        ).toContain(
          `/compliance/change-reviews/${id}?from=`,
        )

        const from =
          new URL(
            `https://arty.invalid${detail}`,
          ).searchParams.get(
            'from',
          )

        expect(
          complianceChangeReviewReturnPath(
            from,
          ),
        ).toBe(
          '/compliance/change-reviews?statuses=Pending&page=2',
        )
      },
    )

    it(
      'maps only canonical inventory subject identities',
      () => {
        const id =
          '10000000-0000-0000-0000-000000000001'

        expect(
          buildComplianceChangeReviewSubjectPath(
            'User',
            id,
          ),
        ).toBe(
          `/compliance/inventory/users/${id}`,
        )

        expect(
          buildComplianceChangeReviewSubjectPath(
            'PrivilegedAssignment',
            id,
          ),
        ).toBe(
          `/compliance/inventory/privileged-access/${id}`,
        )
      },
    )

    it(
      'does not infer product detail from version or installation identities',
      () => {
        const id =
          '10000000-0000-0000-0000-000000000001'

        expect(
          buildComplianceChangeReviewSubjectPath(
            'SoftwareVersion',
            id,
          ),
        ).toBeNull()

        expect(
          buildComplianceChangeReviewSubjectPath(
            'SoftwareInstallation',
            id,
          ),
        ).toBeNull()
      },
    )
  },
)