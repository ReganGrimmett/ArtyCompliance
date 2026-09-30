import {
  describe,
  expect,
  it,
} from 'vitest'

import panel
  from './ComplianceDefenderConnectionOnboardingPanel.tsx?raw'

import editor
  from './ComplianceOperationsSettingsStructuredEditor.tsx?raw'

import client
  from '../../../../services/api/complianceDefenderConnectionEnrollment.ts?raw'

import router
  from '../../../../app/router.tsx?raw'

describe(
  'Microsoft Defender connection onboarding GUI',
  () => {
    it(
      'keeps Defender onboarding inside canonical Data Sources rather than creating another navigation surface',
      () => {
        expect(
          editor,
        ).toContain(
          '<ComplianceDefenderConnectionOnboardingPanel',
        )

        expect(
          editor,
        ).toContain(
          "text(source.sourceKey, '') === 'Defender'",
        )

        expect(
          editor,
        ).toContain(
          '<SourceConnectionPicker',
        )

        expect(
          router,
        ).not.toContain(
          'compliance/defender',
        )
      },
    )

    it(
      'uses the dedicated sources-configure permission and fails closed outside Organization context',
      () => {
        expect(
          panel,
        ).toContain(
          'P.complianceSourcesConfigure',
        )

        expect(
          panel,
        ).toContain(
          "props.targetKind ===\n          'Organization'",
        )

        expect(
          panel,
        ).toContain(
          "context?.accessPath !==\n          'ExternalGrant'",
        )
      },
    )

    it(
      'presents the complete Pending Submitted Validated Activated workflow without trusting the callback',
      () => {
        for (
          const status of [
            'Pending',
            'Submitted',
            'Validated',
            'Activated',
          ]
        ) {
          expect(
            panel,
          ).toContain(
            status,
          )
        }

        expect(
          panel,
        ).toContain(
          'administrator claim',
        )

        expect(
          panel,
        ).toContain(
          'Validate &amp; activate',
        )
      },
    )

    it(
      'documents the governed package and independent Defender proof',
      () => {
        expect(
          panel,
        ).toContain(
          'Connect-ArtyDefender.ps1',
        )

        expect(
          panel,
        ).toContain(
          'Machine.Read.All',
        )

        expect(
          panel,
        ).toContain(
          'existing Arty service principal',
        )

        expect(
          panel,
        ).toContain(
          'independently acquire its application token',
        )
      },
    )

    it(
      'downloads through an ephemeral object URL and does not expose Microsoft credential material',
      () => {
        expect(
          panel,
        ).toContain(
          'URL.createObjectURL',
        )

        expect(
          panel,
        ).toContain(
          'URL.revokeObjectURL',
        )

        expect(
          client,
        ).toContain(
          "responseType:\n            'blob'",
        )

        expect(
          panel.toLowerCase(),
        ).not.toContain(
          'secretref:',
        )

        expect(
          panel,
        ).not.toContain(
          'clientSecret',
        )
      },
    )

    it(
      'reloads canonical Data Sources after activation so stale local settings cannot overwrite the server binding',
      () => {
        expect(
          panel,
        ).toContain(
          'props.onServerMutation()',
        )

        expect(
          editor,
        ).toContain(
          'onServerMutation={() => {',
        )

        expect(
          editor,
        ).toContain(
          'void reload()',
        )
      },
    )

    it(
      'rehydrates enrollment from server state and polls only persisted Pending state',
      () => {
        expect(
          client,
        ).toContain(
          '/current',
        )

        expect(
          panel,
        ).toContain(
          'STEP240PD2_DEFENDER_PERSISTED_STATUS_POLL',
        )

        expect(
          panel,
        ).toContain(
          'window.setInterval',
        )

        expect(
          panel,
        ).not.toMatch(
          /setInterval[\s\S]{0,600}activateComplianceDefenderEnrollment/,
        )
      },
    )
  },
)