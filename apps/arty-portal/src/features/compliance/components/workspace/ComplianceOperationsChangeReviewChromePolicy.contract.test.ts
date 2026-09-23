import {
  describe,
  expect,
  it,
} from 'vitest'

import chrome
  from './ComplianceOperationsWorkspaceChrome.tsx?raw'

import queue
  from './ComplianceOperationsChangeReviewWorkspacePage.tsx?raw'

import detail
  from './ComplianceOperationsChangeReviewDetailWorkspacePage.tsx?raw'

describe(
  'Compliance Operations Change Review chrome policy',
  () => {
    it(
      'uses shared Refresh status instead of a persistent local queue navigation bar',
      () => {
        expect(
          chrome,
        ).toContain(
          'Refresh status',
        )

        expect(
          queue,
        ).toContain(
          'refreshVersion: workspaceRefreshVersion',
        )

        expect(
          queue,
        ).toContain(
          'workspaceRefreshVersion,',
        )

        expect(
          queue,
        ).not.toContain(
          'aria-label="Change Review workspace navigation"',
        )

        expect(
          queue,
        ).not.toContain(
          'Compliance Overview',
        )

        expect(
          queue,
        ).not.toMatch(
          />\s*Refresh\s*</,
        )
      },
    )

    it(
      'preserves mutation-driven queue refresh while using shared manual refresh authority',
      () => {
        expect(
          queue,
        ).toContain(
          'setRefreshVersion(',
        )

        expect(
          queue,
        ).toContain(
          'Use Refresh status and review the failed records before retrying.',
        )

        expect(
          queue,
        ).not.toContain(
          'failed. Refresh and review the failed records before retrying.',
        )
      },
    )

    it(
      'keeps Change Review detail back navigation without another manual Refresh button',
      () => {
        expect(
          detail,
        ).toContain(
          'refreshVersion: workspaceRefreshVersion',
        )

        expect(
          detail,
        ).toContain(
          'workspaceRefreshVersion,',
        )

        expect(
          detail,
        ).toContain(
          'Back to Change Reviews',
        )

        expect(
          detail,
        ).toContain(
          'setRefreshVersion(',
        )

        expect(
          detail,
        ).not.toMatch(
          />\s*Refresh\s*</,
        )
      },
    )
  },
)