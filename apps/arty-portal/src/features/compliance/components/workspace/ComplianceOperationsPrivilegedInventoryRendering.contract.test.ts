import {
  describe,
  expect,
  it,
} from 'vitest'

import pageSource
  from './ComplianceOperationsInventoryWorkspacePage.tsx?raw'

import apiSource
  from '../../../../services/api/complianceOperationsInventory.ts?raw'

describe(
  'Compliance Operations privileged inventory rendering contract',
  () => {
    it(
      'renders canonical privileged assignment identity including group provenance',
      () => {
        const privilegedStart =
          pageSource.indexOf(
            "'privileged-access': [",
          )

        const serviceAccountsStart =
          pageSource.indexOf(
            "'service-accounts': [",
            privilegedStart,
          )

        expect(
          privilegedStart,
        ).toBeGreaterThan(
          -1,
        )

        expect(
          serviceAccountsStart,
        ).toBeGreaterThan(
          privilegedStart,
        )

        const block =
          pageSource.slice(
            privilegedStart,
            serviceAccountsStart,
          )

        for (
          const field
          of [
            "'userDisplayName'",
            "'roleDisplayName'",
            "'assignmentState'",
            "'assignmentPath'",
            "'groupDisplayName'",
            "'isPimAssignment'",
            "'scopeDisplayName'",
            "'expirationUtc'",
            "'lastObservedAtUtc'",
          ]
        ) {
          expect(
            block,
          ).toContain(
            field,
          )
        }

        expect(
          block,
        ).toContain(
          "'Group'",
        )
      },
    )

    it(
      'keeps Privileged Access wired to the canonical target-aware inventory client',
      () => {
        expect(
          pageSource,
        ).toContain(
          'getComplianceOperationsInventory(',
        )

        expect(
          pageSource,
        ).toContain(
          'workspaceRefreshVersion',
        )

        expect(
          apiSource,
        ).toContain(
          'complianceInventoryAreaDefinition(',
        )

        expect(
          apiSource,
        ).toContain(
          '/inventory/${definition.endpoint}',
        )
      },
    )
  },
)