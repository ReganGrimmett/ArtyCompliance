import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  buildComplianceScheduledReviewApiQuery,
  buildComplianceScheduledReviewSubjectPath,
  complianceScheduledReviewReturnPath,
  defaultComplianceScheduledReviewQuery,
  readComplianceScheduledReviewQuery,
} from './complianceOperationsScheduledReviewWorkspaceModel'

describe(
  'Scheduled Review workspace model',
  () => {
    it(
      'uses due ascending as the canonical queue default',
      () => {
        expect(
          defaultComplianceScheduledReviewQuery.sort,
        ).toBe(
          'due',
        )

        expect(
          defaultComplianceScheduledReviewQuery.direction,
        ).toBe(
          'asc',
        )
      },
    )

    it(
      'reads governed backend filters from URL state',
      () => {
        const result =
          readComplianceScheduledReviewQuery(
            new URLSearchParams(
              'search=quarterly&statuses=Pending,InProgress&scopeKeys=Users,Devices&assignedToMeOnly=true&overdueOnly=true&page=3&pageSize=50&sort=updated&direction=desc',
            ),
          )

        expect(
          result,
        ).toMatchObject({
          search:
            'quarterly',

          statuses: [
            'Pending',
            'InProgress',
          ],

          scopeKeys: [
            'Users',
            'Devices',
          ],

          assignedToMeOnly:
            true,

          overdueOnly:
            true,

          page:
            3,

          pageSize:
            50,

          sort:
            'updated',

          direction:
            'desc',
        })
      },
    )

    it(
      'drops invalid status and sort values',
      () => {
        const result =
          readComplianceScheduledReviewQuery(
            new URLSearchParams(
              'statuses=Pending,Bogus&sort=unsafe&direction=sideways',
            ),
          )

        expect(
          result.statuses,
        ).toEqual([
          'Pending',
        ])

        expect(
          result.sort,
        ).toBe(
          'due',
        )

        expect(
          result.direction,
        ).toBe(
          'asc',
        )
      },
    )

    it(
      'bounds page and page size',
      () => {
        const result =
          readComplianceScheduledReviewQuery(
            new URLSearchParams(
              'page=0&pageSize=999',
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
      },
    )

    it(
      'serializes every governed queue filter',
      () => {
        const query =
          buildComplianceScheduledReviewApiQuery({
            ...defaultComplianceScheduledReviewQuery,

            search:
              'access',

            statuses: [
              'Pending',
            ],

            scopeKeys: [
              'Users',
            ],

            assignedToMeOnly:
              true,

            overdueOnly:
              true,
          })

        expect(
          query.get(
            'search',
          ),
        ).toBe(
          'access',
        )

        expect(
          query.get(
            'statuses',
          ),
        ).toBe(
          'Pending',
        )

        expect(
          query.get(
            'scopeKeys',
          ),
        ).toBe(
          'Users',
        )

        expect(
          query.get(
            'assignedToMeOnly',
          ),
        ).toBe(
          'true',
        )

        expect(
          query.get(
            'overdueOnly',
          ),
        ).toBe(
          'true',
        )
      },
    )

    it(
      'maps only canonical inventory subject routes',
      () => {
        expect(
          buildComplianceScheduledReviewSubjectPath(
            'User',
            'record-1',
          ),
        ).toBe(
          '/compliance/inventory/users/record-1',
        )

        expect(
          buildComplianceScheduledReviewSubjectPath(
            'Unknown',
            'record-1',
          ),
        ).toBeNull()
      },
    )

    it(
      'permits only Scheduled Review return paths',
      () => {
        expect(
          complianceScheduledReviewReturnPath(
            '/compliance/scheduled-reviews?overdueOnly=true',
          ),
        ).toBe(
          '/compliance/scheduled-reviews?overdueOnly=true',
        )

        expect(
          complianceScheduledReviewReturnPath(
            '/findings',
          ),
        ).toBe(
          '/compliance/scheduled-reviews',
        )
      },
    )

    it(
      'bounds search text at the backend contract limit',
      () => {
        const result =
          readComplianceScheduledReviewQuery(
            new URLSearchParams(
              `search=${'x'.repeat(
                250,
              )}`,
            ),
          )

        expect(
          result.search,
        ).toHaveLength(
          200,
        )
      },
    )
  },
)