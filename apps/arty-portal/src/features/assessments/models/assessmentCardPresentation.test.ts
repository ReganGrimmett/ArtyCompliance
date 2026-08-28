import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  getAssessmentCardPresentation,
} from './assessmentCardPresentation'

describe(
  'assessment card presentation',
  () => {
    it(
      'keeps small cards compact',
      () => {
        expect(
          getAssessmentCardPresentation(
            'small',
          ),
        ).toEqual({
          fullWidth: false,
          minWidth: 300,
          gap: 1.5,
          showExtendedDetails: false,
        })
      },
    )

    it(
      'adds extended detail to medium cards',
      () => {
        expect(
          getAssessmentCardPresentation(
            'medium',
          ),
        ).toEqual({
          fullWidth: false,
          minWidth: 360,
          gap: 1.75,
          showExtendedDetails: true,
        })
      },
    )

    it(
      'makes large cards full width',
      () => {
        expect(
          getAssessmentCardPresentation(
            'large',
          ),
        ).toEqual({
          fullWidth: true,
          minWidth: 0,
          gap: 1.5,
          showExtendedDetails: true,
        })
      },
    )
  },
)