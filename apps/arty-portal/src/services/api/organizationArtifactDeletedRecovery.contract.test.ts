import {
  describe,
  expect,
  it,
} from 'vitest'

import source from './organizationArtifacts.ts?raw'

describe(
  'Organization Artifact deleted recovery query',
  () => {
    it(
      'serializes an explicit tombstone-only projection',
      () => {
        expect(
          source,
        ).toContain(
          'deletedOnly?: boolean',
        )

        expect(
          source,
        ).toContain(
          'query.deletedOnly',
        )

        expect(
          source,
        ).toContain(
          "'deletedOnly'",
        )
      },
    )

    it(
      'uses the canonical Organization Artifact library route',
      () => {
        expect(
          source,
        ).toContain(
          "'/artifacts/library'",
        )

        expect(
          source,
        ).not.toContain(
          "'/artifacts/deleted'",
        )
      },
    )
  },
)
