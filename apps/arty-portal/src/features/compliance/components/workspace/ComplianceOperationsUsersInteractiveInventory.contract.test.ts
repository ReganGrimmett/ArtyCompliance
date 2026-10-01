import surface
  from './ComplianceOperationsUsersInventorySurface.tsx?raw'

import workspace
  from './ComplianceOperationsInventoryWorkspacePage.tsx?raw'

import model
  from '../../models/complianceOperationsInventoryWorkspaceModel.ts?raw'

import {
  describe,
  expect,
  it,
} from 'vitest'

describe(
  'Users interactive Asset Inventory contract',
  () => {
    it(
      'copies the Overview interactive KPI behavior',
      () => {
        expect(surface).toContain(
          'component="button"',
        )

        expect(surface).toContain(
          "'translateY(-2px)'",
        )

        expect(surface).toContain(
          'boxShadow:',
        )

        expect(surface).toContain(
          'aria-pressed={',
        )

        expect(surface).toContain(
          'props.onMetricFilter(',
        )
      },
    )

    it(
      'maps all Users KPI filters to canonical query state',
      () => {
        expect(workspace).toContain(
          "'enabled,active,true,1'",
        )

        expect(workspace).toContain(
          'filters.userTypes =',
        )

        expect(workspace).toContain(
          'filters.privilegedOnly =',
        )

        expect(workspace).toContain(
          'patch.pendingReviewOnly =',
        )

        expect(workspace).toContain(
          'patch.focusOnly =',
        )

        expect(model).toContain(
          "'privilegedOnly'",
        )
      },
    )

    it(
      'makes identity privileged access and groups actionable',
      () => {
        expect(surface).toMatch(
          /onOpenRecord\(\s*row,\s*'privileged-access'/,
        )

        expect(surface).toMatch(
          /onOpenRecord\(\s*row,\s*'groups'/,
        )

        expect(surface).toContain(
          "Open this user's privileged access",
        )

        expect(surface).toContain(
          "Open this user's group memberships",
        )
      },
    )

    it(
      'preserves checkbox selection',
      () => {
        expect(surface).toContain(
          'toggleOne(',
        )

        expect(surface).toContain(
          'toggleAll',
        )

        expect(surface).toContain(
          'Select all users on this page',
        )
      },
    )
  },
)