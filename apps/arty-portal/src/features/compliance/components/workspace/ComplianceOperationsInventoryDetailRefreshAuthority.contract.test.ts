import {
  describe,
  expect,
  it,
} from 'vitest'

import detail
  from './ComplianceOperationsInventoryDetailWorkspacePage.tsx?raw'

import chrome
  from './ComplianceOperationsWorkspaceChrome.tsx?raw'

describe(
  'Compliance Operations Inventory detail refresh authority',
  () => {
    it(
      'uses the canonical shared workspace refresh version',
      () => {
        expect(
          detail,
        ).toContain(
          'useComplianceWorkspace',
        )

        expect(
          detail,
        ).toContain(
          'workspaceRefreshVersion',
        )

        expect(
          detail,
        ).toMatch(
          /recordId\.toLowerCase\(\),[\s\S]*refreshVersion,[\s\S]*workspaceRefreshVersion,/,
        )
      },
    )

    it(
      'keeps Refresh status in shared Compliance Operations chrome',
      () => {
        expect(
          chrome,
        ).toContain(
          'Refresh status',
        )

        expect(
          chrome,
        ).toContain(
          'runtime.refresh',
        )
      },
    )

    it(
      'does not render a second generic Refresh action in Inventory detail',
      () => {
        expect(
          detail,
        ).not.toMatch(
          />\s*Refresh\s*<\/Button>/,
        )

        expect(
          detail,
        ).toContain(
          'Back to Asset Inventory',
        )
      },
    )

    it(
      'preserves local reload after a successful governed mutation',
      () => {
        expect(
          detail,
        ).toContain(
          'onMutated={() =>',
        )

        expect(
          detail.match(
            /setRefreshVersion\(/g,
          )?.length,
        ).toBe(
          1,
        )
      },
    )
  },
)