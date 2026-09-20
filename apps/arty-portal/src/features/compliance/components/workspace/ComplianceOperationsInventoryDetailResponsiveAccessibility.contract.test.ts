import {
  describe,
  expect,
  it,
} from 'vitest'

import detailPageSource
  from './ComplianceOperationsInventoryDetailWorkspacePage.tsx?raw'
import panelsSource
  from './ComplianceOperationsInventoryDetailPanels.tsx?raw'
import governanceSource
  from './ComplianceOperationsInventoryGovernanceActions.tsx?raw'
import governanceClientSource
  from '../../../../services/api/complianceOperationsInventoryGovernance.ts?raw'

describe(
  'Compliance Operations inventory detail responsive accessibility hardening',
  () => {
    it('uses a semantic main landmark and publishes detail loading state', () => {
      expect(detailPageSource).toContain('component="main"')
      expect(detailPageSource).toContain('aria-label="Asset Inventory record detail"')
      expect(detailPageSource).toContain('aria-busy={')
    })

    it('keeps the detail shell fluid from mobile through ultrawide layouts', () => {
      expect(detailPageSource).toContain('1900')
      expect(detailPageSource).toContain("xs:\n            1.5")
      expect(detailPageSource).toContain("xl:\n            4")
    })

    it('stacks the record heading on narrow screens and restores horizontal layout at desktop widths', () => {
      expect(detailPageSource).toContain("xs:\n              'column'")
      expect(detailPageSource).toContain("md:\n              'row'")
    })

    it('allows record actions to wrap without forcing horizontal page overflow', () => {
      expect(detailPageSource).toContain("flexWrap:\n                'wrap'")
      expect(detailPageSource).toContain("width: {\n                xs:\n                  '100%'")
      expect(detailPageSource).toContain("md:\n                  'auto'")
    })

    it('uses responsive one two and four-column record summary cards', () => {
      expect(detailPageSource).toContain("'1fr'")
      expect(detailPageSource).toContain("'repeat(2,minmax(0,1fr))'")
      expect(detailPageSource).toContain("'repeat(4,minmax(0,1fr))'")
    })

    it('keeps record tabs inside a semantic sticky navigation region', () => {
      expect(panelsSource).toContain('component="nav"')
      expect(panelsSource).toContain('aria-label="Inventory record detail sections"')
      expect(panelsSource).toContain("position:\n            'sticky'")
      expect(panelsSource).toContain("maxWidth:\n            '100%'")
    })

    it('supports scrollable keyboard-accessible tabs on narrow screens', () => {
      expect(panelsSource).toContain('variant="scrollable"')
      expect(panelsSource).toContain('scrollButtons="auto"')
      expect(panelsSource).toContain('allowScrollButtonsMobile')
      expect(panelsSource).toContain('aria-label="Inventory record tabs"')
    })

    it('announces restricted and unavailable tab state without inventing data', () => {
      expect(panelsSource).toContain('`${section.label}: ${section.availability}`')
      expect(panelsSource).toContain('This section is permission restricted')
      expect(panelsSource).toContain('Arty does not infer or fabricate missing relationships.')
    })

    it('keeps detail field grids responsive at mobile laptop and ultrawide widths', () => {
      expect(panelsSource).toContain("'repeat(2,minmax(0,1fr))'")
      expect(panelsSource).toContain("'repeat(3,minmax(0,1fr))'")
      expect(panelsSource).toContain("overflowWrap:\n                  'anywhere'")
    })

    it('makes wide tables labelled focusable horizontal scroll regions', () => {
      expect(panelsSource).toContain('role="region"')
      expect(panelsSource).toContain('tabIndex={0}')
      expect(panelsSource).toContain('`${props.ariaLabel} scroll region`')
      expect(panelsSource).toContain("overflowX:\n          'auto'")
    })

    it('maintains bounded minimum table widths instead of compressing enterprise data columns', () => {
      expect(panelsSource).toContain('Math.max(')
      expect(panelsSource).toContain('props.columns.length *')
      expect(panelsSource).toContain('150')
    })

    it('keeps canonical cross-record links native keyboard-focusable buttons', () => {
      expect(panelsSource).toContain('function InventoryLink(')
      expect(panelsSource).toContain('validComplianceInventoryRecordId(')
      expect(panelsSource).toContain('<Button')
      expect(panelsSource).toContain("textTransform:\n          'none'")
    })

    it('exposes governance commands as a labelled action group', () => {
      expect(governanceSource).toContain('role="group"')
      expect(governanceSource).toContain('aria-label="Inventory governance actions"')
    })

    it('gives generic governance confirmation dialogs an accessible name', () => {
      expect(governanceSource).toContain('aria-label={')
      expect(governanceSource).toContain('props.title')
      expect(governanceSource).toContain('<DialogTitle>')
    })

    it('keeps view-only and unsupported contexts fail-closed without exposing decision controls', () => {
      expect(governanceSource).toContain('!hasServiceActions &&')
      expect(governanceSource).toContain('!hasSoftwareActions &&')
      expect(governanceClientSource).toContain('canServiceAccountsGovern:\n        false')
      expect(governanceClientSource).toContain('canSoftwareMarkUnauthorized:\n        false')
      for (const forbidden of [
        'Create Finding',
        'Create Task',
        'Classify User',
        'Classify Device',
        'Reconcile Device',
      ]) {
        expect(governanceSource).not.toContain(forbidden)
      }
    })
  },
)
