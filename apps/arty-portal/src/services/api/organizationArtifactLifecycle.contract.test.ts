import {
  describe,
  expect,
  it,
} from 'vitest'

import source from './organizationArtifacts.ts?raw'

describe(
  'Organization Artifact lifecycle API',
  () => {
    it(
      'projects archive and tombstone state independently',
      () => {
        expect(
          source,
        ).toContain(
          'isArchived: boolean',
        )

        expect(
          source,
        ).toContain(
          'isDeleted: boolean',
        )

        expect(
          source,
        ).toContain(
          'deletedAtUtc: string | null',
        )

        expect(
          source,
        ).toContain(
          'archivedFromStatus: string | null',
        )
      },
    )

    it(
      'uses canonical Organization Artifact lifecycle routes',
      () => {
        expect(
          source,
        ).toContain(
          'updateOrganizationArtifact',
        )

        expect(
          source,
        ).toContain(
          'archiveOrganizationArtifact',
        )

        expect(
          source,
        ).toContain(
          'restoreOrganizationArtifact',
        )

        expect(
          source,
        ).toContain(
          'deleteOrganizationArtifact',
        )

        expect(
          source,
        ).toContain(
          'restoreDeletedOrganizationArtifact',
        )

        expect(
          source,
        ).toContain(
          '}/restore-deleted',
        )
      },
    )

    it(
      'supports governance tombstone projection without creating a new navigation domain',
      () => {
        expect(
          source,
        ).toContain(
          'includeDeleted?: boolean',
        )

        expect(
          source,
        ).toContain(
          "'includeDeleted'",
        )
      },
    )
  },
)
