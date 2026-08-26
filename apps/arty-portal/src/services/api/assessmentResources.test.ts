import {
  describe,
  expect,
  test,
} from 'vitest'

import {
  assessmentResourceEndPath,
  assessmentResourcePrimaryPath,
  assessmentResourcesPath,
  resourceRolesPath,
} from './assessmentResources'

describe(
  'assessment resource API paths',
  () => {
    test(
      'builds role path',
      () => {
        expect(
          resourceRolesPath(
            'org-1',
          ),
        ).toBe(
          '/api/organizations/org-1/work/resource-roles',
        )
      },
    )

    test(
      'builds assignment path',
      () => {
        expect(
          assessmentResourcesPath(
            'org-1',
            'assessment-1',
          ),
        ).toBe(
          '/api/organizations/org-1/work/assessments/assessment-1/resources',
        )
      },
    )

    test(
      'builds assignment mutation paths',
      () => {
        expect(
          assessmentResourcePrimaryPath(
            'org-1',
            'assignment-1',
          ),
        ).toBe(
          '/api/organizations/org-1/work/assessment-resource-assignments/assignment-1/primary',
        )

        expect(
          assessmentResourceEndPath(
            'org-1',
            'assignment-1',
          ),
        ).toBe(
          '/api/organizations/org-1/work/assessment-resource-assignments/assignment-1/end',
        )
      },
    )
  },
)
