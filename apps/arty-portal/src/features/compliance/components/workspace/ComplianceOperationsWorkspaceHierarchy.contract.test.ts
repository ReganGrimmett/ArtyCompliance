import {
  describe,
  expect,
  it,
} from 'vitest'

import chrome
  from './ComplianceOperationsWorkspaceChrome.tsx?raw'

import overview
  from './ComplianceOperationsWorkspacePage.tsx?raw'
import banner
  from './ComplianceOperationsPendingChangeBanner.tsx?raw'

import inventory
  from './ComplianceOperationsInventoryWorkspacePage.tsx?raw'

describe(
  'Compliance Operations approved workspace hierarchy',
  () => {
    it(
      'keeps shared chrome focused on pending review breadcrumbs and management tools',
      () => {
        const alert =
          chrome.indexOf(
            '<ComplianceOperationsPendingChangeBanner />',
          )

        const breadcrumb =
          chrome.indexOf(
            'aria-label="Breadcrumb"',
          )

        const tools =
          chrome.indexOf(
            'aria-label="Compliance Operations workspace tools"',
          )

        const title =
          overview.indexOf(
            'Compliance Operations</Typography>',
          )

        const navigation =
          overview.indexOf(
            'aria-label="Compliance Operations primary navigation"',
          )

        expect(
          alert,
        ).toBeGreaterThanOrEqual(
          0,
        )

        expect(
          breadcrumb,
        ).toBeGreaterThan(
          alert,
        )

        expect(
          tools,
        ).toBeGreaterThan(
          breadcrumb,
        )

        expect(
          chrome,
        ).not.toContain(
          'aria-label="Compliance Operations workspace navigation"',
        )

        expect(
          title,
        ).toBeGreaterThanOrEqual(
          0,
        )

        expect(
          navigation,
        ).toBeGreaterThan(
          title,
        )
      },
    )

    it(
      'keeps management utilities out of Overview primary workflow navigation',
      () => {
        const navigation =
          overview.match(
            /<Paper[\s\S]*?aria-label="Compliance Operations primary navigation"[\s\S]*?<\/Paper>/,
          )?.[0]

        expect(
          navigation,
        ).toBeDefined()

        expect(
          navigation,
        ).toContain(
          'navigationEntries.map',
        )

        expect(
          navigation,
        ).toContain(
          '<Button',
        )

        expect(
          navigation,
        ).not.toContain(
          'ArtyActionButton',
        )

        expect(
          navigation,
        ).not.toContain(
          'Sources',
        )

        expect(
          navigation,
        ).not.toContain(
          'Refresh status',
        )

        expect(
          navigation,
        ).not.toContain(
          'WorkspaceSettingsAction',
        )
      },
    )
    it(
      'owns breadcrumbs in shared chrome without restoring sticky overlap or duplicate inventory breadcrumbs',
      () => {
        expect(
          chrome,
        ).toContain(
          'aria-label="Breadcrumb"',
        )

        expect(
          chrome,
        ).toContain(
          'complianceInventoryAreaDefinition',
        )

        expect(
          chrome,
        ).not.toContain(
          "position: 'sticky'",
        )

        expect(
          inventory,
        ).not.toContain(
          'aria-label="Breadcrumb"',
        )
      },
    )

    it(
      'keeps one compact icon-only pending-change disclosure',
      () => {
        expect(
          chrome.match(
            /<ComplianceOperationsPendingChangeBanner \/>/g,
          )?.length,
        ).toBe(
          1,
        )

        expect(
          banner,
        ).toContain(
          'aria-expanded={!collapsed}',
        )

        expect(
          banner,
        ).not.toContain(
          '>Expand details<',
        )

        expect(
          banner,
        ).not.toContain(
          '>Collapse details<',
        )
      },
    )
    it(
      'suppresses the shared breadcrumb only on the root Overview route',
      () => {
        expect(
          chrome,
        ).toContain(
          "const rootOverviewRoute = location.pathname === '/compliance'",
        )

        expect(
          chrome,
        ).toMatch(
          /\{!rootOverviewRoute && \(\s*<Breadcrumbs/,
        )

        expect(
          chrome,
        ).toContain(
          'aria-label="Breadcrumb"',
        )

        expect(
          chrome,
        ).toContain(
          'Refresh status',
        )

        expect(
          inventory,
        ).not.toContain(
          'aria-label="Breadcrumb"',
        )
      },
    )
  },
)