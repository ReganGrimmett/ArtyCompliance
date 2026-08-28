import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  assessmentConfigurationAssessorsPath,
  assessmentConfigurationDirectoryPath,
  assessmentConfigurationPath,
} from './assessmentConfiguration'

describe(
  'assessment configuration API paths',
  () => {
    const organizationId =
      '11111111-1111-1111-1111-111111111111'

    const assessmentId =
      '22222222-2222-2222-2222-222222222222'

    it(
      'builds the tenant scoped configuration path',
      () => {
        expect(
          assessmentConfigurationPath(
            organizationId,
            assessmentId,
          ),
        ).toBe(
          `/api/organizations/${organizationId}/assessments/${assessmentId}/configuration`,
        )
      },
    )

    it(
      'builds all canonical directory paths',
      () => {
        expect(
          assessmentConfigurationDirectoryPath(
            organizationId,
            assessmentId,
            'c3paos',
          ),
        ).toBe(
          `/api/organizations/${organizationId}/assessments/${assessmentId}/configuration/directory/c3paos`,
        )

        expect(
          assessmentConfigurationDirectoryPath(
            organizationId,
            assessmentId,
            'assessors',
          ),
        ).toBe(
          `/api/organizations/${organizationId}/assessments/${assessmentId}/configuration/directory/assessors`,
        )

        expect(
          assessmentConfigurationDirectoryPath(
            organizationId,
            assessmentId,
            'resources',
          ),
        ).toBe(
          `/api/organizations/${organizationId}/assessments/${assessmentId}/configuration/directory/resources`,
        )
      },
    )

    it(
      'builds the assessor replacement path',
      () => {
        expect(
          assessmentConfigurationAssessorsPath(
            organizationId,
            assessmentId,
          ),
        ).toBe(
          `/api/organizations/${organizationId}/assessments/${assessmentId}/configuration/assessors`,
        )
      },
    )
  },
)