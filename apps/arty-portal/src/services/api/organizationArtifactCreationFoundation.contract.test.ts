import {
  describe,
  expect,
  it,
} from 'vitest'

import source from './organizationArtifacts.ts?raw'

describe(
  'canonical Organization Artifact creation API',
  () => {
    it(
      'exposes Objective mappings, configuration, applicability, and Assessment relationships on create',
      () => {
        expect(
          source,
        ).toContain(
          'OrganizationArtifactObjectiveMappingInput',
        )

        expect(
          source,
        ).toContain(
          'OrganizationArtifactConfigurationInput',
        )

        expect(
          source,
        ).toContain(
          'OrganizationArtifactAssessmentAssociationInput',
        )

        expect(
          source,
        ).toContain(
          'objectiveMappings?:',
        )

        expect(
          source,
        ).toContain(
          'configuration?:',
        )

        expect(
          source,
        ).toContain(
          'assessmentAssociations?:',
        )

        expect(
          source,
        ).toContain(
          'applicabilitySelections?:',
        )
      },
    )

    it(
      'projects persisted mappings and configuration from canonical Artifact detail',
      () => {
        expect(
          source,
        ).toContain(
          'objectiveMappings?:',
        )

        expect(
          source,
        ).toContain(
          'OrganizationArtifactObjectiveMapping[]',
        )

        expect(
          source,
        ).toContain(
          'OrganizationArtifactConfiguration | null',
        )
      },
    )
  },
)
