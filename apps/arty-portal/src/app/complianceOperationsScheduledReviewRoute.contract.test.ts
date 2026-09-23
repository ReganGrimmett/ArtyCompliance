import workspaceNavigationModelSource from '../features/compliance/models/complianceOperationsWorkspaceGuiModel.ts?raw'
import overviewNavigationSource from '../features/compliance/components/workspace/ComplianceOperationsWorkspacePage.tsx?raw'
import r3ChromeSource from '../features/compliance/components/workspace/ComplianceOperationsWorkspaceChrome.tsx?raw'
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

  it('adds Scheduled Reviews to the permission-aware Overview primary navigation', () => {
    expect(workspaceSource).toContain(
      'useComplianceWorkspace',
    )

    expect(
      workspaceNavigationModelSource,
    ).toContain(
      'if (can(P.scheduledReviewsView))',
    )

    expect(
      workspaceNavigationModelSource,
    ).toContain(
      "key: 'scheduled-reviews'",
    )

    expect(
      workspaceNavigationModelSource,
    ).toContain(
      "path: '/compliance/scheduled-reviews'",
    )

    expect(
      overviewNavigationSource,
    ).toContain(
      'aria-label="Compliance Operations primary navigation"',
    )

    expect(
      overviewNavigationSource,
    ).toContain(
      'navigationEntries.map',
    )

    expect(
      r3ChromeSource,
    ).not.toContain(
      'aria-label="Compliance Operations workspace navigation"',
    )
  })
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
