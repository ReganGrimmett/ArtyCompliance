import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  artifactTypeBase,
  artifactTypeItemPath,
  artifactTypeScopes,
} from './artifactTypes'

describe(
  'Artifact Type API contract',
  () => {
    it(
      'uses the target organization Artifact settings route',
      () => {
        expect(
          artifactTypeBase(
            'org-1',
          ),
        ).toBe(
          '/api/organizations/org-1/artifacts/settings/types',
        )
      },
    )

    it(
      'builds the canonical Artifact Type item route',
      () => {
        expect(
          artifactTypeItemPath(
            'org-1',
            'type-1',
          ),
        ).toBe(
          '/api/organizations/org-1/artifacts/settings/types/type-1',
        )
      },
    )

    it(
      'exposes only governed ownership scopes',
      () => {
        expect(
          artifactTypeScopes,
        ).toEqual([
          'Organization',
          'Provider',
        ])
      },
    )
  },
)
