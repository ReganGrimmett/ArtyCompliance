import {
  describe,
  expect,
  it,
} from 'vitest'

import routerSource
  from './router.tsx?raw'

import workspaceSource
  from '../features/compliance/components/workspace/ComplianceOperationsWorkspacePage.tsx?raw'

describe(
  'Scheduled Review workspace navigation contract',
  () => {
    it(
      'registers queue and detail routes under Compliance Operations',
      () => {
        expect(
          routerSource,
        ).toContain(
          "path: 'compliance/scheduled-reviews'",
        )

        expect(
          routerSource,
        ).toContain(
          "path: 'compliance/scheduled-reviews/:scheduledReviewId'",
        )
      },
    )

    it(
      'protects both routes with the Compliance Operations workspace permission',
      () => {
        expect(
          routerSource,
        ).toContain(
          '<ComplianceOperationsScheduledReviewWorkspacePage />',
        )

        expect(
          routerSource,
        ).toContain(
          '<ComplianceOperationsScheduledReviewDetailWorkspacePage />',
        )

        expect(
          routerSource,
        ).toContain(
          '.complianceWorkspaceView',
        )
      },
    )

    it(
      'adds Scheduled Review Center to persistent Compliance Operations navigation',
      () => {
        expect(
          workspaceSource,
        ).toContain(
          'Scheduled Review Center',
        )

        expect(
          workspaceSource,
        ).toContain(
          "'/compliance/scheduled-reviews'",
        )
      },
    )

    it(
      'does not introduce a separate top-level Scheduled Reviews route',
      () => {
        expect(
          routerSource,
        ).not.toContain(
          "path: 'scheduled-reviews'",
        )
      },
    )
  },
)