import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  isApplicabilityNode,
  resolveEffectiveTechnologyIds,
} from './assessmentApplicabilityModel'

describe(
  'assessment applicability model',
  () => {
    it(
      'allows only assessable controls and requirements',
      () => {
        expect(
          isApplicabilityNode({
            isAssessable: true,
            canonicalType: 'Control',
          }),
        ).toBe(true)

        expect(
          isApplicabilityNode({
            isAssessable: true,
            canonicalType: 'Requirement',
          }),
        ).toBe(true)

        expect(
          isApplicabilityNode({
            isAssessable: true,
            canonicalType: 'Objective',
          }),
        ).toBe(false)

        expect(
          isApplicabilityNode({
            isAssessable: false,
            canonicalType: 'Control',
          }),
        ).toBe(false)
      },
    )

    it(
      'inherits the assessment baseline when no requirement override exists',
      () => {
        expect(
          resolveEffectiveTechnologyIds(
            ['windows', 'linux'],
            false,
            [],
          ),
        ).toEqual([
          'windows',
          'linux',
        ])
      },
    )

    it(
      'replaces the baseline with a requirement override',
      () => {
        expect(
          resolveEffectiveTechnologyIds(
            ['windows'],
            true,
            ['linux'],
          ),
        ).toEqual([
          'linux',
        ])
      },
    )

    it(
      'preserves an explicit empty requirement override',
      () => {
        expect(
          resolveEffectiveTechnologyIds(
            ['windows'],
            true,
            [],
          ),
        ).toEqual([])
      },
    )
  },
)