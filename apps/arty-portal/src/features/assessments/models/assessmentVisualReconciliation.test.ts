import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  assessmentTypeOptions,
} from './assessmentTypes'

describe(
  'assessment visual reconciliation',
  () => {
    it(
      'uses the canonical Assessment Type choices',
      () => {
        expect(
          assessmentTypeOptions,
        ).toEqual([
          'Gap',
          'Mock',
          'Official',
          'Self-Assessment',
        ])
      },
    )
  },
)