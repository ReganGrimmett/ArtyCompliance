import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  buildOrganizationArtifactLibraryQuery,
  organizationArtifactLibraryItemRoute,
} from './organizationArtifacts'

describe(
  'Organization Artifact applicability API',
  () => {
    it(
      'serializes applicability as repeated server query parameters',
      () => {
        const query =
          buildOrganizationArtifactLibraryQuery({
            applicability: [
              'operating-system:windows',
              'operating-system:linux',
              'environment:production',
            ],
          })

        expect(
          query.getAll(
            'applicability',
          ),
        ).toEqual([
          'operating-system:windows',
          'operating-system:linux',
          'environment:production',
        ])
      },
    )

    it(
      'uses the canonical Artifact item route for applicability replacement',
      () => {
        expect(
          `${organizationArtifactLibraryItemRoute(
            'org-1',
            'artifact-1',
          )}/applicability`,
        ).toBe(
          '/api/organizations/org-1/artifacts/library/artifact-1/applicability',
        )
      },
    )
  },
)
