import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  artifactApplicabilityConfigurationBase,
  artifactApplicabilityDefinitionPath,
  artifactApplicabilitySelectionModes,
  artifactApplicabilityValuePath,
} from './artifactApplicabilityConfiguration'

describe(
  'Artifact applicability configuration API',
  () => {
    it(
      'uses the target Organization Artifact settings route',
      () => {
        expect(
          artifactApplicabilityConfigurationBase(
            'org-1',
          ),
        ).toBe(
          '/api/organizations/org-1/artifacts/settings/applicability',
        )
      },
    )

    it(
      'builds governed definition and value routes',
      () => {
        expect(
          artifactApplicabilityDefinitionPath(
            'org-1',
            'definition-1',
          ),
        ).toBe(
          '/api/organizations/org-1/artifacts/settings/applicability/definition-1',
        )

        expect(
          artifactApplicabilityValuePath(
            'org-1',
            'definition-1',
            'value-1',
          ),
        ).toBe(
          '/api/organizations/org-1/artifacts/settings/applicability/definition-1/values/value-1',
        )
      },
    )

    it(
      'supports single and multiple value selection behavior',
      () => {
        expect(
          artifactApplicabilitySelectionModes,
        ).toEqual([
          'Single',
          'Multiple',
        ])
      },
    )
  },
)