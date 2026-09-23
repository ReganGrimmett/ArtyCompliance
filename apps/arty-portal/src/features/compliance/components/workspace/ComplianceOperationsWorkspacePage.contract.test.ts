import { describe, expect, it } from 'vitest'
import source from './ComplianceOperationsWorkspacePage.tsx?raw'
import metric from './ComplianceOperationsMetricCard.tsx?raw'
import chrome from './ComplianceOperationsWorkspaceChrome.tsx?raw'
import banner from './ComplianceOperationsPendingChangeBanner.tsx?raw'

describe('Compliance Operations shell and Overview GUI contract', () => {
  it('renders the five operational inventory metrics with canonical filtered drill-downs', () => {
    for (const label of ['Users', 'Privileged Users', 'Devices', 'Software', 'Service Accounts'])
      expect(source).toContain(`label: '${label}'`)
    expect(source).toContain('operatingSystems: os.operatingSystem')
    expect(source).toContain("detectionStatuses: 'Candidate'")
    expect(source).toContain("governanceStatuses: 'ReviewRequired'")
    expect(metric).toContain('<SettingHelp')
    expect(metric).toContain('<CardActionArea')
  })
  it('keeps only the pending-change alert persistent while workspace navigation scrolls normally', () => {
    const stickyIndex = chrome.indexOf('data-testid="compliance-pending-change-sticky"')
    const stickyCloseIndex = chrome.indexOf('</Box>', stickyIndex)
    const navigationIndex = chrome.indexOf('Compliance Operations workspace navigation')

    expect(stickyIndex).toBeGreaterThanOrEqual(0)
    expect(chrome.slice(stickyIndex, stickyCloseIndex)).toContain("position: 'sticky'")
    expect(stickyCloseIndex).toBeGreaterThan(stickyIndex)
    expect(navigationIndex).toBeGreaterThan(stickyCloseIndex)
    expect(source).not.toContain('component="nav"')
  })
  it('uses read-authorized pending categories without restricting the alert to approvers', () => {
    expect(banner).toContain('P.changeReviewsView')
    expect(banner).toContain('result.attention.categories.map')
    expect(banner).toContain('pendingChangeReviewPath(category.categoryKey)')
    expect(source).not.toContain('canActOnChanges')
  })
  it('retains the canonical deferred vulnerability message without fabricated metrics', () => {
    expect(source).toContain('overview.vulnerability')
    expect(source).toContain('.message')
    expect(source).not.toContain('CVSS')
    expect(source).not.toContain('CVE')
  })
})
