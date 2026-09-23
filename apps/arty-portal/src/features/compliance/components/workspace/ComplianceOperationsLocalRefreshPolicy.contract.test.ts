import {
  describe,
  expect,
  it,
} from 'vitest'

import chrome
  from './ComplianceOperationsWorkspaceChrome.tsx?raw'

import inventory
  from './ComplianceOperationsInventoryWorkspacePage.tsx?raw'

import scheduled
  from './ComplianceOperationsScheduledReviewWorkspacePage.tsx?raw'

import scheduledDetail
  from './ComplianceOperationsScheduledReviewDetailWorkspacePage.tsx?raw'

describe(
  'Compliance Operations shared refresh and navigation policy',
  () => {
    it(
      'uses shared Refresh status as the manual refresh authority for Asset Inventory',
      () => {
        expect(
          chrome,
        ).toContain(
          'Refresh status',
        )

        expect(
          inventory,
        ).toContain(
          'refreshVersion: workspaceRefreshVersion',
        )

        expect(
          inventory,
        ).toContain(
          'workspaceRefreshVersion',
        )

        expect(
          inventory,
        ).not.toContain(
          'tooltip="Reload persisted Arty inventory without contacting external sources."',
        )

        expect(
          inventory,
        ).not.toContain(
          'refreshWorkspaceStatus',
        )

        expect(
          inventory,
        ).not.toContain(
          'setRefreshVersion(',
        )

        expect(
          inventory,
        ).not.toContain(
          'intent="refresh"',
        )
      },
    )

    it(
      'keeps Scheduled Reviews free of legacy Overview navigation and local manual refresh',
      () => {
        expect(
          scheduled,
        ).toContain(
          'refreshVersion: workspaceRefreshVersion',
        )

        expect(
          scheduled.match(
            /workspaceRefreshVersion/g,
          )?.length,
        ).toBeGreaterThanOrEqual(
          2,
        )

        expect(
          scheduled,
        ).not.toContain(
          'Compliance Overview',
        )

        expect(
          scheduled,
        ).not.toContain(
          'aria-label="Compliance Operations workspace navigation"',
        )

        expect(
          scheduled,
        ).not.toContain(
          'setRefreshVersion(',
        )

        expect(
          scheduled,
        ).not.toMatch(
          />\s*Refresh\s*</,
        )
      },
    )

    it(
      'uses shared Refresh status on Scheduled Review detail while preserving mutation refresh',
      () => {
        expect(
          scheduledDetail,
        ).toContain(
          'refreshVersion: workspaceRefreshVersion',
        )

        expect(
          scheduledDetail,
        ).toContain(
          'workspaceRefreshVersion,',
        )

        expect(
          scheduledDetail,
        ).toContain(
          'Back to Scheduled Reviews',
        )

        expect(
          scheduledDetail,
        ).toContain(
          'setRefreshVersion(',
        )

        expect(
          scheduledDetail,
        ).not.toMatch(
          />\s*Refresh\s*</,
        )
      },
    )
  },
)