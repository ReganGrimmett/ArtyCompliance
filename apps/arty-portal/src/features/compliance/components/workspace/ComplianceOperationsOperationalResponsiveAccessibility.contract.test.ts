import r3LayoutSource from '../../../../components/layout/AppLayout.tsx?raw'

import {
  describe,
  expect,
  it,
} from 'vitest'

import overview
  from './ComplianceOperationsWorkspacePage.tsx?raw'
import changeQueue
  from './ComplianceOperationsChangeReviewWorkspacePage.tsx?raw'
import changeDetail
  from './ComplianceOperationsChangeReviewDetailWorkspacePage.tsx?raw'
import changePicker
  from './ComplianceOperationsChangeReviewRemediationPicker.tsx?raw'
import scheduledQueue
  from './ComplianceOperationsScheduledReviewWorkspacePage.tsx?raw'
import scheduledDetail
  from './ComplianceOperationsScheduledReviewDetailWorkspacePage.tsx?raw'
import scheduledPicker
  from './ComplianceOperationsScheduledReviewRemediationPicker.tsx?raw'
import settings
  from './ComplianceOperationsSettingsWorkspacePage.tsx?raw'
import settingsEditor
  from './ComplianceOperationsSettingsStructuredEditor.tsx?raw'

describe(
  'Compliance Operations operational responsive accessibility closure',
  () => {
    it(
      'uses semantic main landmarks and publishes loading state on operational workspaces',
      () => {
        for (
          const source of [
            overview,
            changeQueue,
            changeDetail,
            scheduledQueue,
            scheduledDetail,
            settings,
          ]
        ) {
          expect(source === overview ? r3LayoutSource : source).toContain('component="main"')

          expect(source).toContain(source === overview ? 'aria-busy={query.loading}' : 'aria-busy={')
        }

    expect((r3LayoutSource.match(/component="main"/g) ?? []).length).toBe(1)
    expect(overview).toContain('component="section"')
    expect(overview).not.toContain('component="main"')
    expect(overview).toContain('aria-label="Compliance Operations overview"')
    expect(overview).toContain('aria-busy={query.loading}')
    expect(r3LayoutSource).toMatch(/<ComplianceOperationsWorkspaceChrome\b[^>]*>[\s\S]*?<Outlet\b[^>]*\/>[\s\S]*?<\/ComplianceOperationsWorkspaceChrome>/)
  },
    )

    it(
      'keeps Change Review navigation nonpersistent and delegated to shared chrome',
      () => {
        expect(
          overview,
        ).toContain(
          'aria-label="Compliance Operations primary navigation"',
        )

        expect(
          changeQueue,
        ).not.toContain(
          'aria-label="Change Review workspace navigation"',
        )

        expect(
          changeQueue,
        ).not.toContain(
          'Compliance Overview',
        )

        expect(
          changeQueue,
        ).not.toContain(
          'aria-current="page"',
        )
      },
    )
    it(
      'makes the Change Review queue a labelled keyboard scroll region',
      () => {
        expect(
          changeQueue,
        ).toContain(
          'aria-label="Change Reviews table scroll region"',
        )

        expect(
          changeQueue,
        ).toContain(
          'role="region"',
        )

        expect(
          changeQueue,
        ).toContain(
          'tabIndex={0}',
        )

        expect(
          changeQueue,
        ).toContain(
          '1320',
        )
      },
    )

    it(
      'retains keyboard navigation for Change Review rows',
      () => {
        expect(
          changeQueue,
        ).toContain(
          'role="link"',
        )

        expect(
          changeQueue,
        ).toContain(
          "event.key ===",
        )

        expect(
          changeQueue,
        ).toContain(
          "'Enter'",
        )
      },
    )

    it(
      'makes Change Review evidence and recipients labelled table regions',
      () => {
        expect(
          changeDetail,
        ).toContain(
          'Change Review source evidence table scroll region',
        )

        expect(
          changeDetail,
        ).toContain(
          'Change Review recipients table scroll region',
        )

        expect(
          changeDetail,
        ).toContain(
          'minWidth:',
        )
      },
    )

    it(
      'exposes Change Review decision commands as an accessible action group',
      () => {
        expect(
          changeDetail,
        ).toContain(
          'role="group"',
        )

        expect(
          changeDetail,
        ).toContain(
          'aria-label="Change Review governed actions"',
        )
      },
    )

    it(
      'keeps the Change Review remediation picker fluid and encoding safe',
      () => {
        expect(
          changePicker,
        ).toContain(
          'fullWidth',
        )

        expect(
          changePicker,
        ).not.toContain(
          'â€”',
        )

        expect(
          changePicker,
        ).not.toContain(
          'â€¢',
        )
      },
    )

    it(
      'keeps Scheduled Review navigation nonpersistent and delegated to shared chrome',
      () => {
        expect(
          overview,
        ).toContain(
          'aria-label="Compliance Operations primary navigation"',
        )

        expect(
          scheduledQueue,
        ).not.toContain(
          'aria-label="Compliance Operations workspace navigation"',
        )

        expect(
          scheduledQueue,
        ).not.toContain(
          'Compliance Overview',
        )

        expect(
          scheduledQueue,
        ).not.toContain(
          'aria-current="page"',
        )
      },
    )
    it(
      'uses one two four and seven column Scheduled Review metric layouts',
      () => {
        expect(
          scheduledQueue,
        ).toContain(
          "'1fr'",
        )

        expect(
          scheduledQueue,
        ).toContain(
          "'repeat(2,minmax(0,1fr))'",
        )

        expect(
          scheduledQueue,
        ).toContain(
          "'repeat(4,minmax(0,1fr))'",
        )

        expect(
          scheduledQueue,
        ).toContain(
          "'repeat(7,minmax(0,1fr))'",
        )
      },
    )

    it(
      'makes the Scheduled Review queue a labelled keyboard scroll region',
      () => {
        expect(
          scheduledQueue,
        ).toContain(
          'Scheduled Review queue table scroll region',
        )

        expect(
          scheduledQueue,
        ).toContain(
          'tabIndex={0}',
        )
      },
    )

    it(
      'makes Scheduled Review certification items a labelled scroll region',
      () => {
        expect(
          scheduledDetail,
        ).toContain(
          'Scheduled Review certification items table scroll region',
        )

        expect(
          scheduledDetail,
        ).toContain(
          '1180',
        )
      },
    )

    it(
      'makes immutable Scheduled Review snapshots keyboard-scrollable',
      () => {
        expect(
          scheduledDetail,
        ).toContain(
          'Scheduled Review immutable snapshot table scroll region',
        )

        expect(
          scheduledDetail,
        ).toContain(
          'tabIndex={0}',
        )
      },
    )

    it(
      'keeps Scheduled Review execution actions grouped and wrapping',
      () => {
        expect(
          scheduledDetail,
        ).toContain(
          'aria-label="Scheduled Review completion actions"',
        )

        expect(
          scheduledDetail,
        ).toContain(
          'aria-label="Scheduled Review certification item actions"',
        )

        expect(
          scheduledDetail,
        ).toContain(
          "flexWrap:",
        )
      },
    )

    it(
      'keeps the Scheduled Review remediation picker fluid',
      () => {
        expect(
          scheduledPicker,
        ).toContain(
          'fullWidth',
        )
      },
    )

    it(
      'keeps Settings inside a semantic canonical Compliance Operations workspace',
      () => {
        expect(
          settings,
        ).toContain(
          'aria-label="Compliance Operations settings sections"',
        )

        expect(settings).toMatch(
          /aria-current\s*=\s*\{\s*selectedKey\s*===\s*definition\.key\s*\?\s*'page'\s*:\s*undefined\s*\}/,
        )
        const settingsWorkspaceNavigation = settings.match(
          /<Paper[\s\S]*?component="nav"\s+aria-label="Compliance Operations settings sections"[\s\S]*?<\/Paper>/,
        )?.[0]
        expect(settingsWorkspaceNavigation).toBeDefined()
        expect(settingsWorkspaceNavigation).not.toMatch(/>\s*Settings\s*</)

        expect(
          settings,
        ).not.toContain(
          '/compliance/change-reviews',
        )

        expect(
          settings,
        ).not.toContain(
          '/compliance/scheduled-reviews',
        )
      },
    )

    it(
      'uses horizontally scrollable Settings section navigation only on narrow screens',
      () => {
        expect(
          settings,
        ).toContain(
          'aria-label="Compliance Operations settings sections"',
        )

        expect(
          settings,
        ).toContain(
          'tabIndex={0}',
        )

        expect(
          settings,
        ).toContain(
          "'max-content'",
        )

        expect(
          settings,
        ).toMatch(
          /aria-label="Compliance Operations settings sections"[\s\S]*?direction=\{\{[\s\S]*?xs:\s*'row',[\s\S]*?lg:\s*'column'/,
        )
      },
    )

    it(
      'keeps structured Settings loading and sticky save actions accessible',
      () => {
        expect(
          settingsEditor,
        ).toContain(
          'aria-label="Loading structured Compliance Operations settings"',
        )

        expect(
          settingsEditor,
        ).toContain(
          'aria-label="Settings save actions"',
        )

        expect(
          settingsEditor,
        ).toContain(
          'role="status"',
        )

        expect(
          settingsEditor,
        ).toContain(
          'bottom: 12',
        )

        expect(
          settingsEditor,
        ).toContain(
          'xs: 10',
        )
      },
    )

    it(
      'announces governed selector search activity',
      () => {
        expect(
          settingsEditor,
        ).toContain(
          'aria-busy={loading}',
        )

        expect(
          settingsEditor,
        ).toContain(
          'Searching authorized options',
        )
      },
    )

    it(
      'preserves all existing authorization gates while hardening presentation',
      () => {
        expect(
          changeQueue,
        ).toContain(
          '.canBulkApprove',
        )

        expect(
          changeDetail,
        ).toContain(
          'canApprove &&',
        )

        expect(
          changeDetail,
        ).toContain(
          'canDecline &&',
        )

        expect(
          scheduledDetail,
        ).toContain(
          'canExecute &&',
        )

        expect(
          scheduledDetail,
        ).toContain(
          'canAttest &&',
        )

        expect(
          settings,
        ).toContain(
          'selectedSection.canManage',
        )
      },
    )
  },
)
