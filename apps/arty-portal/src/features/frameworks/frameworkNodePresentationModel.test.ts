import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  frameworkNodePresentationType,
  isCmmcFrameworkPresentation,
} from './frameworkNodePresentationModel'

describe(
  'framework node presentation',
  () => {
    it(
      'recognizes CMMC framework codes',
      () => {
        expect(
          isCmmcFrameworkPresentation(
            ' cmmc-l2-r2 ',
          ),
        ).toBe(true)
      },
    )

    it(
      'preserves non-CMMC display terminology',
      () => {
        expect(
          frameworkNodePresentationType(
            {
              canonicalType:
                'Requirement',
              displayType:
                'Security Requirement',
            },
            false,
          ),
        ).toBe(
          'Security Requirement',
        )
      },
    )

    it(
      'presents CMMC requirements as controls',
      () => {
        expect(
          frameworkNodePresentationType(
            {
              canonicalType:
                'Requirement',
              displayType:
                'Security Requirement',
            },
            true,
          ),
        ).toBe('Control')
      },
    )

    it(
      'presents CMMC objectives as objectives',
      () => {
        expect(
          frameworkNodePresentationType(
            {
              canonicalType:
                'Objective',
              displayType:
                'Assessment Objective',
            },
            true,
          ),
        ).toBe('Objective')
      },
    )

    it(
      'presents CMMC sub-objectives as objectives',
      () => {
        expect(
          frameworkNodePresentationType(
            {
              canonicalType:
                'SubObjective',
              displayType:
                'Sub-objective',
            },
            true,
          ),
        ).toBe('Objective')
      },
    )
  },
)