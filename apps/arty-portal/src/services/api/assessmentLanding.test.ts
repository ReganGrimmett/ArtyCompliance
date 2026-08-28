import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  buildAssessmentLandingQuery,
} from './assessmentLanding'

describe(
  'assessment landing API query',
  () => {
    it(
      'serializes combined structured filters',
      () => {
        const query =
          buildAssessmentLandingQuery({
            search:
              'CMMC',
            statuses: [
              'Scheduled',
              'In Progress',
            ],
            frameworkIds: [
              '11111111-1111-1111-1111-111111111111',
            ],
            serviceAgreementIds: [
              '22222222-2222-2222-2222-222222222222',
            ],
            technologyIds: [
              '33333333-3333-3333-3333-333333333333',
            ],
            assessmentDateFrom:
              '2026-08-01',
            assessmentDateTo:
              '2026-10-31',
            activeOnly:
              false,
            sort:
              'assessmentDate',
            direction:
              'asc',
            page:
              2,
            pageSize:
              25,
          })

        const parameters =
          new URLSearchParams(
            query.slice(1),
          )

        expect(
          parameters.get(
            'statuses',
          ),
        ).toBe(
          'Scheduled,In Progress',
        )

        expect(
          parameters.get(
            'frameworkIds',
          ),
        ).toBe(
          '11111111-1111-1111-1111-111111111111',
        )

        expect(
          parameters.get(
            'serviceAgreementIds',
          ),
        ).toBe(
          '22222222-2222-2222-2222-222222222222',
        )

        expect(
          parameters.get(
            'technologyIds',
          ),
        ).toBe(
          '33333333-3333-3333-3333-333333333333',
        )

        expect(
          parameters.get(
            'sort',
          ),
        ).toBe(
          'assessmentDate',
        )

        expect(
          parameters.get(
            'direction',
          ),
        ).toBe(
          'asc',
        )
      },
    )

    it(
      'uses an explicit active-only query instead of a fake Active status',
      () => {
        const query =
          buildAssessmentLandingQuery({
            search:
              '',
            statuses: [],
            frameworkIds: [],
            serviceAgreementIds: [],
            technologyIds: [],
            assessmentDateFrom:
              '',
            assessmentDateTo:
              '',
            activeOnly:
              true,
            sort:
              'updated',
            direction:
              'desc',
            page:
              1,
            pageSize:
              25,
          })

        const parameters =
          new URLSearchParams(
            query.slice(1),
          )

        expect(
          parameters.get(
            'activeOnly',
          ),
        ).toBe(
          'true',
        )

        expect(
          parameters.has(
            'statuses',
          ),
        ).toBe(
          false,
        )
      },
    )
  },
)