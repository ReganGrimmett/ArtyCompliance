import {
  describe,
  expect,
  it,
} from 'vitest'

import type {
  FrameworkVersionDetail,
} from '../../../../../services/api/frameworks'

import {
  flattenFrameworkObjectives,
} from './ArtifactObjectiveSelectorModel'

describe(
  'Artifact Objective selector model',
  () => {
    it(
      'returns Objective and SubObjective nodes using stable logical identity',
      () => {
        const version = {
          id:
            'version-1',

          nodes: [
            {
              id:
                'domain-node',
              logicalNodeId:
                'domain-logical',
              parentNodeId:
                null,
              canonicalType:
                'Domain',
              displayType:
                'Domain',
              key:
                'AC',
              code:
                'AC',
              title:
                'Access Control',
            },

            {
              id:
                'control-node',
              logicalNodeId:
                'control-logical',
              parentNodeId:
                'domain-node',
              canonicalType:
                'Control',
              displayType:
                'Control',
              key:
                '3.1.1',
              code:
                '3.1.1',
              title:
                'Limit system access.',
            },

            {
              id:
                'objective-node',
              logicalNodeId:
                'objective-logical',
              parentNodeId:
                'control-node',
              canonicalType:
                'Objective',
              displayType:
                'Assessment Objective',
              key:
                '3.1.1-a',
              code:
                '3.1.1[a]',
              title:
                'Verify authorized users.',
            },
          ],
        } as unknown as
          FrameworkVersionDetail

        const result =
          flattenFrameworkObjectives(
            version,
          )

        expect(
          result,
        ).toHaveLength(
          1,
        )

        expect(
          result[0],
        ).toMatchObject({
          id:
            'objective-logical',
          frameworkNodeId:
            'objective-node',
          frameworkVersionId:
            'version-1',
          controlCode:
            '3.1.1',
          domainTitle:
            'Access Control',
        })
      },
    )
  },
)
