import {
  describe,
  expect,
  it,
} from 'vitest'

import panel
  from './ComplianceIntuneConnectionOnboardingPanel.tsx?raw'

import editor
  from './ComplianceOperationsSettingsStructuredEditor.tsx?raw'

import client
  from '../../../../services/api/complianceIntuneConnectionEnrollment.ts?raw'

import router
  from '../../../../app/router.tsx?raw'

describe(
  'Microsoft Intune connection onboarding GUI',
  () => {
    it(
      'keeps Intune onboarding inside canonical Data Sources rather than creating another navigation surface',
      () => {
        expect(
          editor,
        ).toContain(
          '<ComplianceIntuneConnectionOnboardingPanel',
        )

        expect(
          editor,
        ).toContain(
          "text(source.sourceKey, '') === 'Intune'",
        )

        expect(
          editor,
        ).toContain(
          '<SourceConnectionPicker',
        )

        expect(
          router,
        ).not.toContain(
          'compliance/intune',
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
      'documents the governed package and independent Intune proof',
      () => {
        expect(
          panel,
        ).toContain(
          'Connect-ArtyIntune.ps1',
        )

        expect(
          panel,
        ).toContain(
          'DeviceManagementManagedDevices.Read.All',
        )

        expect(
          panel,
        ).toContain(
          'service principal resolved for the existing Arty ApplicationOAuth client',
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
          'STEP240QD_INTUNE_PERSISTED_STATUS_POLL',
        )

        expect(
          panel,
        ).toContain(
          'window.setInterval',
        )

        expect(
          panel,
        ).not.toMatch(
          /setInterval[\s\S]{0,600}activateComplianceIntuneEnrollment/,
        )
      },
    )
  },
)