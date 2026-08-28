import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  assessmentTypeOptions,
  isAssessmentTypeOption,
} from './assessmentTypes'

describe(
  'assessment type catalog',
  () => {
    it(
      'exposes the approved assessment types',
      () => {
        expect(
          assessmentTypeOptions,
        ).toEqual([
          'Gap',
          'Mock',
          'Official',
          'Self-Assessment',
        ])

        expect(
          isAssessmentTypeOption(
            'Official',
          ),
        ).toBe(
          true,
        )

        expect(
          isAssessmentTypeOption(
            'Certification',
          ),
        ).toBe(
          false,
        )
      },
    )
  },
)