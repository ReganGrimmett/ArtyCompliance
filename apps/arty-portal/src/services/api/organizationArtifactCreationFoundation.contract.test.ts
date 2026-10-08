import {
  describe,
  expect,
  it,
} from 'vitest'

import source from './organizationArtifacts.ts?raw'

function typeBlock(
  typeName: string,
) {
  const expression =
    new RegExp(
      `export type ${typeName} = \\{[\\s\\S]*?\\n\\}`,
    )

  const match =
    source.match(
      expression,
    )

  expect(
    match,
  ).not.toBeNull()

  return match?.[0] ??
    ''
}

describe(
  'canonical Organization Artifact creation API',
  () => {
    it(
      'exposes mappings, applicability, and creation-owned configuration',
      () => {
        const createRequest =
          typeBlock(
            'CreateOrganizationArtifactRequest',
          )

        expect(
          createRequest,
        ).toContain(
          'objectiveMappings?:',
        )

        expect(
          createRequest,
        ).toContain(
          'configuration?:',
        )

        expect(
          createRequest,
        ).toContain(
          'applicabilitySelections?:',
        )

        expect(
          createRequest,
        ).toContain(
          'authenticationSourceId?:',
        )

        expect(
          createRequest,
        ).not.toContain(
          'assessmentAssociations',
        )
      },
    )

    it(
      'keeps technical automation bindings out of the human-readable configuration input',
      () => {
        const configuration =
          typeBlock(
            'OrganizationArtifactConfigurationInput',
          )

        expect(
          configuration,
        ).toContain(
          'expectedFileNamePattern',
        )

        expect(
          configuration,
        ).toContain(
          'collectionInstructions',
        )

        expect(
          configuration,
        ).not.toContain(
          'artimationDefinitionId',
        )

        expect(
          configuration,
        ).not.toContain(
          'artimationVersionId',
        )

        expect(
          configuration,
        ).not.toContain(
          'integrationConnectionId',
        )

        expect(
          configuration,
        ).not.toContain(
          'scheduleExpression',
        )
      },
    )

    it(
      'still projects later automation state from canonical Artifact detail',
      () => {
        const configuration =
          typeBlock(
            'OrganizationArtifactConfiguration',
          )

        expect(
          configuration,
        ).toContain(
          'artimationVersionId',
        )

        expect(
          configuration,
        ).toContain(
          'integrationConnectionId',
        )

        expect(
          configuration,
        ).toContain(
          'scheduleExpression',
        )
      },
    )
  },
)
