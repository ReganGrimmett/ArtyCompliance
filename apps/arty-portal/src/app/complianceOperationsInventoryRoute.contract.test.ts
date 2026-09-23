import overviewNavigationSource from '../features/compliance/components/workspace/ComplianceOperationsWorkspacePage.tsx?raw'
import r3ChromeSource from '../features/compliance/components/workspace/ComplianceOperationsWorkspaceChrome.tsx?raw'
import r3LayoutSource from '../components/layout/AppLayout.tsx?raw'
import { complianceInventoryMetricPath as r3InventoryPath } from '../features/compliance/models/complianceOperationsWorkspaceGuiModel'

import {
  describe,
  expect,
  it,
} from 'vitest'

import routerSource
  from './router.tsx?raw'

import overviewSource
  from '../features/compliance/components/workspace/ComplianceOperationsWorkspacePage.tsx?raw'

describe(
  'Compliance Operations Asset Inventory route contract',
  () => {
    it(
      'registers exactly one persistent Asset Inventory route',
      () => {
        expect(
          routerSource.split(
            "path: 'compliance/inventory'",
          ).length -
            1,
        ).toBe(
          1,
        )

        expect(
          routerSource,
        ).toContain(
          '<ComplianceOperationsInventoryWorkspacePage />',
        )
      },
    )

    it(
      'retains the canonical Compliance Operations workspace permission at the route boundary',
      () => {
        const index =
          routerSource.indexOf(
            "path: 'compliance/inventory'",
          )

        expect(
          index,
        ).toBeGreaterThan(
          -1,
        )

        const block =
          routerSource.slice(
            index,
            index +
              420,
          )

        expect(
          block,
        ).toContain(
          '.complianceWorkspaceView',
        )

        expect(
          block,
        ).not.toContain(
          '.assessmentView',
        )
      },
    )

    it(
      'navigates from Compliance Operations to the routed inventory workspace instead of creating another primary module',
      () => {
    expect(overviewSource).toContain('navigate(complianceInventoryMetricPath(')
            expect(routerSource).toContain('import ComplianceOperationsInventoryWorkspacePage')
            const destination = r3InventoryPath('users')
            expect(destination.split('?')[0]).toBe('/compliance/inventory')
            expect(new URLSearchParams(destination.split('?')[1]).get('area')).toBe('users')
            expect(r3ChromeSource).toMatch(/complianceWorkspaceNavigation\(\s*runtime\.access,\s*runtime\.scope,?\s*\)/)
            expect(overviewNavigationSource).toMatch(/onClick=\{\(\)\s*=>\s*navigate\(\s*entry\.path\s*,?\s*\)\s*\}/)
            expect(r3LayoutSource).toMatch(/<ComplianceOperationsWorkspaceChrome\b[^>]*>[\s\S]*?<Outlet\b[^>]*\/>[\s\S]*?<\/ComplianceOperationsWorkspaceChrome>/)
  },
    )
  },
)
