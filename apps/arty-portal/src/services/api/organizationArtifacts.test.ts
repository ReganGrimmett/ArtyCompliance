import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  buildOrganizationArtifactLibraryQuery,
  organizationArtifactLibraryBase,
  organizationArtifactLibraryItemRoute,
} from './organizationArtifacts'

describe(
  'canonical Organization Artifact Library API',
  () => {
    it(
      'uses the Organization canonical Artifact Library',
      () => {
        expect(
          organizationArtifactLibraryBase(
            'org-1',
          ),
        ).toBe(
          '/api/organizations/org-1/artifacts/library',
        )

        expect(
          organizationArtifactLibraryItemRoute(
            'org-1',
            'artifact-1',
          ),
        ).toBe(
          '/api/organizations/org-1/artifacts/library/artifact-1',
        )
      },
    )

    it(
      'serializes library search and paging',
      () => {
        const params =
          buildOrganizationArtifactLibraryQuery({
            search:
              'Quarterly access review',
            includeArchived:
              false,
            page:
              3,
            pageSize:
              25,
          })

        expect(
          params.get(
            'search',
          ),
        ).toBe(
          'Quarterly access review',
        )

        expect(
          params.get(
            'includeArchived',
          ),
        ).toBe(
          'false',
        )

        expect(
          params.get(
            'page',
          ),
        ).toBe(
          '3',
        )

        expect(
          params.get(
            'pageSize',
          ),
        ).toBe(
          '25',
        )
      },
    )
  },
)