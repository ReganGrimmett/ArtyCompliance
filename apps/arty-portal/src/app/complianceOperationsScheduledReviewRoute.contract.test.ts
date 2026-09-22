import r3ChromeSource from '../features/compliance/components/workspace/ComplianceOperationsWorkspaceChrome.tsx?raw'
import r3LayoutSource from '../components/layout/AppLayout.tsx?raw'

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
    expect(workspaceSource).toContain('useComplianceWorkspace')
            const start = r3ChromeSource.indexOf('{can(P.scheduledReviewsView) &&')
            expect(start).toBeGreaterThanOrEqual(0)
            const end = r3ChromeSource.indexOf('</ArtyActionButton>', start)
            expect(end).toBeGreaterThan(start)
            const action = r3ChromeSource.slice(start, end)
            expect(action).toContain("navigate('/compliance/scheduled-reviews')")
            expect(action).toMatch(/>\s*Scheduled reviews\s*$/)
            expect(r3LayoutSource).toMatch(/<ComplianceOperationsWorkspaceChrome\b[^>]*>[\s\S]*?<Outlet\b[^>]*\/>[\s\S]*?<\/ComplianceOperationsWorkspaceChrome>/)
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
