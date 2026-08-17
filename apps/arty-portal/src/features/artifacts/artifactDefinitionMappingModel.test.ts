import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  artifactDefinitionDirectMappingScope,
  isAssessableArtifactDefinitionNodeType,
  isDirectArtifactDefinitionMappingScope,
} from './artifactDefinitionMappingModel'

describe(
  'artifactDefinitionMappingModel',
  () => {
    it(
      'uses Node as the only direct mapping scope',
      () => {
        expect(
          artifactDefinitionDirectMappingScope,
        ).toBe('Node')
      },
    )

    it(
      'rejects whole framework direct mappings',
      () => {
        expect(
          isDirectArtifactDefinitionMappingScope(
            'WholeFramework',
          ),
        ).toBe(false)
      },
    )

    it(
      'allows Control nodes',
      () => {
        expect(
          isAssessableArtifactDefinitionNodeType(
            'Control',
          ),
        ).toBe(true)
      },
    )

    it(
      'allows Requirement nodes but rejects Objective nodes',
      () => {
        expect(
          isAssessableArtifactDefinitionNodeType(
            'Requirement',
          ),
        ).toBe(true)

        expect(
          isAssessableArtifactDefinitionNodeType(
            'Objective',
          ),
        ).toBe(false)
      },
    )
  },
)
