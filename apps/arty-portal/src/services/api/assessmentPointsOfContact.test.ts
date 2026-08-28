import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  assessmentPointOfContactBasePath,
} from './assessmentPointsOfContact'

describe(
  'assessment point of contact API',
  () => {
    it(
      'builds the assessment scoped target organization route',
      () => {
        expect(
          assessmentPointOfContactBasePath(
            'organization-1',
            'assessment-1',
          ),
        ).toBe(
          '/api/organizations/organization-1/assessments/assessment-1/points-of-contact',
        )
      },
    )

    it(
      'does not route through a provider workspace',
      () => {
        expect(
          assessmentPointOfContactBasePath(
            'organization-1',
            'assessment-1',
          ),
        ).not.toContain(
          '/providers/',
        )
      },
    )
  },
)