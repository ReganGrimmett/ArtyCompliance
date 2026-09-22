import { describe, expect, it } from 'vitest'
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
  it('keeps Settings as an action and preserves the existing Scheduled Review route', () => {
    expect(chrome).toContain('<WorkspaceSettingsAction workspaceKey="compliance-operations"')
    expect(chrome).toContain("navigate('/compliance/scheduled-reviews')")
    expect(chrome).toContain("position: 'sticky'")
  })
  it('uses the existing governed settings editor and emits a read refresh after save', () => {
    expect(editor).toContain('props.configuration.pendingChangeBannerScope')
    expect(editor).toContain('disabled={!props.canManage}')
    expect(editor).toContain('saveComplianceSettingsEditorSection(')
    expect(editor).toContain('requestComplianceWorkspaceRefresh(props.targetKind, props.targetId)')
  })
  it('never runs Manual Sync from an interval or a mount effect', () => {
    expect(provider).not.toContain('syncComplianceWorkspaceSource')
    expect(sourcePanel).toContain('retainComplianceSyncIntent(')
    expect(sourcePanel).toContain("useEffect(() => () => { abort.current?.abort() }, [])")
    expect(sourcePanel).toContain('Confirm external synchronization')
  })
})
