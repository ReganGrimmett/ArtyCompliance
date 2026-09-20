import {
  describe,
  expect,
  it,
} from 'vitest'

import source
  from './ComplianceOperationsWorkspacePage.tsx?raw'

describe(
  'Compliance Operations Change Review navigation',
  () => {
    it(
      'opens Change Review Center as a subordinate Compliance Operations workspace',
      () => {
        expect(
          source,
        ).toContain(
          "'/compliance/change-reviews'",
        )
        expect(
          source,
        ).toContain(
          'Change Review Center',
        )
      },
    )

    it(
      'retains Asset Inventory beside Change Review Center',
      () => {
        expect(
          source,
        ).toContain(
          "'/compliance/inventory'",
        )
        expect(
          source,
        ).toContain(
          'Asset Inventory',
        )
      },
    )
  },
)