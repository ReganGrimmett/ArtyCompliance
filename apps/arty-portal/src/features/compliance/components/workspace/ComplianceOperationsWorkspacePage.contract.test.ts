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
  it('keeps shared chrome focused on status while Overview owns compact primary navigation', () => {
    const bannerIndex =
      chrome.indexOf(
        '<ComplianceOperationsPendingChangeBanner />',
      )

    const breadcrumbIndex =
      chrome.indexOf(
        'aria-label="Breadcrumb"',
      )

    const toolsIndex =
      chrome.indexOf(
        'Compliance Operations workspace tools',
      )

    const titleIndex =
      source.indexOf(
        'Compliance Operations</Typography>',
      )

    const navigationIndex =
      source.indexOf(
        'aria-label="Compliance Operations primary navigation"',
      )

    expect(
      bannerIndex,
    ).toBeGreaterThanOrEqual(
      0,
    )

    expect(
      breadcrumbIndex,
    ).toBeGreaterThan(
      bannerIndex,
    )

    expect(
      toolsIndex,
    ).toBeGreaterThan(
      breadcrumbIndex,
    )

    expect(
      chrome,
    ).not.toContain(
      'aria-label="Compliance Operations workspace navigation"',
    )

    expect(
      source,
    ).toContain(
      'aria-label="Compliance Operations primary navigation"',
    )

    expect(
      navigationIndex,
    ).toBeGreaterThan(
      titleIndex,
    )

    expect(
      source,
    ).toContain(
      'navigationEntries.map',
    )

    expect(
      source,
    ).toContain(
      "entry.key === 'overview'",
    )

    expect(
      source,
    ).toContain(
      "? 'contained'",
    )

    expect(
      source,
    ).toContain(
      ": 'text'",
    )

    expect(
      chrome,
    ).not.toContain(
      "position: 'sticky'",
    )

    expect(
      chrome.match(
        /<ComplianceOperationsPendingChangeBanner \/>/g,
      )?.length,
    ).toBe(
      1,
    )
  })
  it('uses read-authorized pending categories without restricting the alert to approvers', () => {
    expect(banner).toContain('P.changeReviewsView')
    expect(banner).toContain('result.attention.categories.map')
    expect(banner).toMatch(/pendingChangeReviewPath\(\s*category\.categoryKey\s*,?\s*\)/)
    expect(source).not.toContain('canActOnChanges')
  })
  it('retains the canonical deferred vulnerability message without fabricated metrics', () => {
    expect(source).toContain('overview.vulnerability')
    expect(source).toContain('.message')
    expect(source).not.toContain('CVSS')
    expect(source).not.toContain('CVE')
  })
  it('hides the root Overview breadcrumb and relies on the canonical workspace refresh control', () => {
    expect(chrome).toContain(
      "const rootOverviewRoute = location.pathname === '/compliance'",
    )

    expect(chrome).toMatch(
      /\{!rootOverviewRoute && \(\s*<Breadcrumbs/,
    )

    expect(chrome).toContain(
      'Refresh status',
    )

    expect(source).not.toContain(
      'tooltip="Reload the latest persisted Arty overview. No external source is contacted."',
    )

    expect(source).not.toContain(
      'onClick={runtime.refresh}',
    )
  })
})
