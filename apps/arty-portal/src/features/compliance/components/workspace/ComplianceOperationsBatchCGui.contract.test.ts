import { describe, expect, it } from 'vitest'
import overview from './ComplianceOperationsWorkspacePage.tsx?raw'
import navigationModel from '../../models/complianceOperationsWorkspaceGuiModel.ts?raw'
import shell from '../../../../components/layout/AppLayout.tsx?raw'
import chrome from './ComplianceOperationsWorkspaceChrome.tsx?raw'
import editor from './ComplianceOperationsSettingsStructuredEditor.tsx?raw'
import provider from '../../context/ComplianceOperationsWorkspaceProvider.tsx?raw'
import sourcePanel from './ComplianceOperationsSourceHealthPanel.tsx?raw'

describe('Batch C shared GUI integration wiring', () => {
  it('mounts a session-bound provider and one shared chrome around the existing Outlet', () => {
    expect(shell).toContain('<ComplianceOperationsWorkspaceProvider>')
    expect(shell).toContain('<ComplianceOperationsWorkspaceChrome')
    expect(shell).toContain('<Outlet')
    expect(shell).toContain("item.path !== '/tasks' && item.path !== '/findings'")
  })
  it('keeps Settings in shared tools and Scheduled Reviews in Overview navigation', () => {
    expect(chrome).toMatch(/<WorkspaceSettingsAction\s+workspaceKey="compliance-operations"/)
    expect(overview).toContain('navigationEntries.map')
    expect(navigationModel).toContain("key: 'scheduled-reviews'")
    expect(navigationModel).toContain("path: '/compliance/scheduled-reviews'")
    expect(chrome).not.toContain('aria-label="Compliance Operations workspace navigation"')
    expect(chrome).not.toContain("position: 'sticky'")
  })
  it('uses the existing governed settings editor and emits a read refresh after save', () => {
    expect(editor).toContain('props.configuration.pendingChangeBannerScope')
    expect(editor).toContain('disabled={!props.canManage}')
    expect(editor).toContain('saveComplianceSettingsEditorSection(')
    expect(editor).toMatch(
      /requestComplianceWorkspaceRefresh\(\s*props\.targetKind,\s*props\.targetId,\s*\)/,
    )
  })
  it('never runs Manual Sync from an interval or a mount effect', () => {
    expect(provider).not.toContain('syncComplianceWorkspaceSource')
    expect(sourcePanel).toContain('retainComplianceSyncIntent(')
    expect(sourcePanel).toContain("useEffect(() => () => { abort.current?.abort() }, [])")
    expect(sourcePanel).toContain('Confirm external synchronization')
  })
})
