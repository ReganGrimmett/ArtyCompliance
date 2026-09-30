import {
  describe,
  expect,
  it,
} from 'vitest'

import source
  from './complianceAzureConnectionEnrollment.ts?raw'

describe(
  'Microsoft Azure connection enrollment API client',
  () => {
    it(
      'uses canonical lifecycle routes',
      () => {
        for (
          const marker of [
            '/compliance-operations/connections/azure/enrollments',
            '/microsoft-sources',
            '/current',
            '/package',
            '/activate',
            '/revoke',
          ]
        ) {
          expect(source).toContain(
            marker,
          )
        }
      },
    )

    it(
      'projects subscription and Reader evidence',
      () => {
        expect(source).toContain(
          'selectedSubscriptionIds',
        )

        expect(source).toContain(
          'observedReaderRoleDefinitionId',
        )

        expect(source).toContain(
          'azureConnectionId',
        )

        expect(source).toContain(
          'azureConnectionVersionId',
        )
      },
    )

    it(
      'keeps package download governed as ZIP content',
      () => {
        expect(source).toContain(
          'responseType:',
        )

        expect(source).toContain(
          "'blob'",
        )

        expect(source).toContain(
          'application/zip',
        )

        expect(source).toContain(
          'x-arty-enrollment-id',
        )

        expect(source).toContain(
          'x-arty-enrollment-expires-at',
        )

        expect(source).toContain(
          'x-arty-package-sha256',
        )
      },
    )
  },
)