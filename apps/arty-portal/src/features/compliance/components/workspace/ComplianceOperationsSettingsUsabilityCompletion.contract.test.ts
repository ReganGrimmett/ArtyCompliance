import {
  describe,
  expect,
  it,
} from 'vitest'

import page
  from './ComplianceOperationsSettingsWorkspacePage.tsx?raw'

import editor
  from './ComplianceOperationsSettingsStructuredEditor.tsx?raw'

import mainSettings
  from '../../../settings/workspaceSettingsRegistry.ts?raw'

import bannerPolicy
  from './CompliancePendingChangeBannerPolicyControl.tsx?raw'

describe(
  'Compliance Operations Settings usability completion',
  () => {
    it(
      'does not duplicate primary Compliance Operations navigation inside Settings',
      () => {
        expect(
          page,
        ).not.toContain(
          'aria-label="Compliance Operations workspace navigation"',
        )

        expect(
          page,
        ).toContain(
          'Back to Compliance Operations',
        )
      },
    )

    it(
      'updates the local canonical bundle from the authoritative save result',
      () => {
        expect(
          page,
        ).toContain(
          'const onSectionSaved =',
        )

        expect(
          page,
        ).toContain(
          'section.sectionKey ===',
        )

        expect(
          page,
        ).toContain(
          'saved.sectionKey',
        )

        expect(
          page,
        ).toContain(
          'onSaved={onSectionSaved}',
        )
      },
    )

    it(
      'publishes the authoritative saved section before workspace invalidation',
      () => {
        expect(
          editor,
        ).toContain(
          'props.onSaved?.(',
        )

        expect(
          editor,
        ).toContain(
          'requestComplianceWorkspaceRefresh(',
        )
      },
    )

    it(
      'allows a single principal selector to replace its current value directly',
      () => {
        expect(
          editor,
        ).toContain(
          'replaceSelection?: boolean',
        )

        expect(
          editor,
        ).toContain(
          'props.replaceSelection',
        )

        expect(
          editor,
        ).toContain(
          'replaceSelection={true}',
        )
      },
    )

    it(
      'keeps main Settings on the same canonical Compliance Operations settings page',
      () => {
        expect(
          mainSettings,
        ).toContain(
          "canonicalPath: '/compliance/settings'",
        )

        expect(
          mainSettings,
        ).toContain(
          "import('../compliance/components/workspace/ComplianceOperationsSettingsWorkspacePage')",
        )
      },
    )

    it(
      'retains administrator-controlled persistent banner scope',
      () => {
        expect(
          bannerPolicy,
        ).toContain(
          'All Compliance Operations pages',
        )

        expect(
          bannerPolicy,
        ).toContain(
          'Overview only',
        )

        expect(
          bannerPolicy,
        ).toContain(
          "'Workspace'",
        )

        expect(
          bannerPolicy,
        ).toContain(
          "'OverviewOnly'",
        )
      },
    )
  },
)
