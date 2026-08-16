import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  artifactDefinitionBase,
  artifactDefinitionVersionPath,
  artifactCollectionMethods,
  artifactMappingScopes,
  artifactRequirementLevels,
} from './artifactDefinitions'

describe(
  'Artifact Definition API contract',
  () => {
    it(
      'uses the organization-level definition registry route',
      () => {
        expect(
          artifactDefinitionBase(
            'org-1',
          ),
        ).toBe(
          '/api/organizations/org-1/artifact-definitions',
        )
      },
    )

    it(
      'builds immutable version routes independently of assessments',
      () => {
        expect(
          artifactDefinitionVersionPath(
            'org-1',
            'definition-1',
            'version-1',
          ),
        ).toBe(
          '/api/organizations/org-1/artifact-definitions/definition-1/versions/version-1',
        )
      },
    )

    it(
      'includes framework and node mapping scopes',
      () => {
        expect(
          artifactMappingScopes,
        ).toContain(
          'Framework',
        )

        expect(
          artifactMappingScopes,
        ).toContain(
          'Node',
        )
      },
    )

    it(
      'loads backend-governed requirement and collection values',
      () => {
        expect(
          artifactRequirementLevels
            .length,
        ).toBeGreaterThan(0)

        expect(
          artifactCollectionMethods
            .length,
        ).toBeGreaterThan(0)
      },
    )
  },
)