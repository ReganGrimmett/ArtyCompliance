import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  applicabilityModes,
  artifactApplicabilityBase,
  assessmentApplicabilityBase,
} from './applicability'

describe(
  'artifact applicability API contract',
  () => {
    it(
      'builds the target-organization catalog route',
      () => {
        const organizationId =
          '11111111-2222-3333-4444-555555555555'

        expect(
          artifactApplicabilityBase(
            organizationId,
          ),
        ).toBe(
          `/api/organizations/${organizationId}/artifact-applicability`,
        )
      },
    )

    it(
      'builds the assessment applicability route inside the target organization',
      () => {
        const organizationId =
          '11111111-2222-3333-4444-555555555555'

        const assessmentId =
          'aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee'

        expect(
          assessmentApplicabilityBase(
            organizationId,
            assessmentId,
          ),
        ).toBe(
          `/api/organizations/${organizationId}/assessments/${assessmentId}/applicability`,
        )
      },
    )

    it(
      'exposes only explicit applicability modes',
      () => {
        expect(
          applicabilityModes,
        ).toEqual([
          'Unrestricted',
          'Restricted',
        ])
      },
    )
  },
)