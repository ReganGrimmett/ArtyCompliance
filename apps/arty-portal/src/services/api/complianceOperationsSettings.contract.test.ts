import {
  describe,
  expect,
  it,
} from 'vitest'

import source
  from './complianceOperationsSettings.ts?raw'

describe(
  'Compliance Operations settings API contract',
  () => {
    it(
      'uses canonical target-scoped settings endpoints',
      () => {
        expect(
          source,
        ).toContain(
          '/api/compliance-operations/targets/${encodeURIComponent(',
        )

        expect(
          source,
        ).toContain(
          ')}/settings',
        )
      },
    )

    it(
      'loads live Compliance Operations authority before reading',
      () => {
        expect(
          source,
        ).toContain(
          'getComplianceOperationsAccess(',
        )

        expect(
          source,
        ).toContain(
          'assertLiveScope(',
        )
      },
    )

    it(
      'intersects server sections with exact section view authority',
      () => {
        expect(
          source,
        ).toContain(
          'definition.viewPermission',
        )

        expect(
          source,
        ).toContain(
          'canViewDefinition(',
        )
      },
    )

    it(
      'intersects manage capability with exact section manage authority',
      () => {
        expect(
          source,
        ).toContain(
          'definition.managePermission',
        )

        expect(
          source,
        ).toContain(
          'canManageDefinition(',
        )
      },
    )

    it(
      'fails closed for external-grant settings management',
      () => {
        expect(
          source,
        ).toContain(
          "scope.accessPath !==\n      'ExternalGrant'",
        )

        expect(
          source,
        ).toContain(
          "issued.accessPath ===\n      'ExternalGrant'",
        )
      },
    )

    it(
      'supports null concurrency for canonical defaults',
      () => {
        expect(
          source,
        ).toContain(
          'expectedConcurrencyToken:\n      string\n      | null',
        )

        expect(
          source,
        ).toContain(
          'isDefault &&',
        )
      },
    )

    it(
      'requires persisted sections to carry concurrency metadata',
      () => {
        expect(
          source,
        ).toContain(
          "!isDefault &&",
        )

        expect(
          source,
        ).toContain(
          'concurrencyToken ===\n        null',
        )
      },
    )

    it(
      'sends only the canonical concurrency token and configuration mutation contract',
      () => {
        expect(
          source,
        ).toContain(
          'expectedConcurrencyToken:\n          request.expectedConcurrencyToken',
        )

        expect(
          source,
        ).toContain(
          'configuration:\n          request.configuration',
        )
      },
    )

    it(
      'rejects mismatched target responses',
      () => {
        expect(
          source,
        ).toContain(
          'Compliance Operations settings response does not match the active target.',
        )
      },
    )

    it(
      'rejects unknown and duplicate settings sections',
      () => {
        expect(
          source,
        ).toContain(
          'returned an unknown section',
        )

        expect(
          source,
        ).toContain(
          'contains duplicate sections',
        )
      },
    )
  },
)