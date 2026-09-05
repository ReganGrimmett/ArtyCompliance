import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  buildArtifactApplicabilityFilterTokens,
  setArtifactApplicabilityFilter,
} from './ArtifactInventoryFilterModel'

describe(
  'Organization Artifact applicability filter model',
  () => {
    it(
      'adds normalized applicability selections',
      () => {
        const result =
          setArtifactApplicabilityFilter(
            {},
            'Operating-System',
            [
              'Windows',
              'Linux',
              'Windows',
            ],
          )

        expect(
          result.applicability,
        ).toEqual({
          'operating-system': [
            'linux',
            'windows',
          ],
        })
      },
    )

    it(
      'removes empty applicability fields',
      () => {
        const result =
          setArtifactApplicabilityFilter(
            {
              status:
                'Pending',
              applicability: {
                environment: [
                  'production',
                ],
              },
            },
            'environment',
            [],
          )

        expect(
          result,
        ).toEqual({
          status:
            'Pending',
        })
      },
    )

    it(
      'builds deterministic definition:value query tokens',
      () => {
        expect(
          buildArtifactApplicabilityFilterTokens({
            applicability: {
              'operating-system': [
                'windows',
                'linux',
              ],
              environment: [
                'production',
              ],
            },
          }),
        ).toEqual([
          'environment:production',
          'operating-system:linux',
          'operating-system:windows',
        ])
      },
    )
  },
)
