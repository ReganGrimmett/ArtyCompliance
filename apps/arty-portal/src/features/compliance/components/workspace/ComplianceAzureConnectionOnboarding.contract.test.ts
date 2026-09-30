import {
  describe,
  expect,
  it,
} from 'vitest'

import panel
  from './ComplianceAzureConnectionOnboardingPanel.tsx?raw'

import editor
  from './ComplianceOperationsSettingsStructuredEditor.tsx?raw'

import client
  from '../../../../services/api/complianceAzureConnectionEnrollment.ts?raw'

import router
  from '../../../../app/router.tsx?raw'

describe(
  'Microsoft Azure governed onboarding GUI',
  () => {
    it(
      'keeps Azure onboarding inside canonical Data Sources',
      () => {
        expect(editor).toContain(
          '<ComplianceAzureConnectionOnboardingPanel',
        )

        expect(editor).toContain(
          "text(source.sourceKey, '') === 'Azure'",
        )

        expect(
          router.toLowerCase(),
        ).not.toContain(
          'compliance/azure',
        )
      },
    )

    it(
      'preserves configure and organization security boundaries',
      () => {
        expect(panel).toContain(
          'P.complianceSourcesConfigure',
        )

        expect(panel).toContain(
          "'Organization'",
        )

        expect(panel).toContain(
          "'ExternalGrant'",
        )

        expect(panel).toContain(
          'props.onServerMutation()',
        )
      },
    )

    it(
      'shows Resource Manager and direct Reader governance',
      () => {
        expect(panel).toContain(
          'Azure Resource Manager',
        )

        expect(panel).toContain(
          'built-in Reader role',
        )

        expect(panel).toContain(
          'role-assignment reads',
        )

        expect(panel).toContain(
          'STEP240RD_AZURE_READER_SCOPE_NOTICE',
        )

        expect(panel).toContain(
          'Validate & activate',
        )
      },
    )

    it(
      'uses the governed Azure enrollment lifecycle',
      () => {
        for (
          const route of [
            '/compliance-operations/connections/azure/enrollments',
            '/microsoft-sources',
            '/current',
            '/package',
            '/activate',
            '/revoke',
          ]
        ) {
          expect(client).toContain(
            route,
          )
        }

        expect(client).toContain(
          'selectedSubscriptionIds',
        )

        expect(client).toContain(
          'observedReaderRoleDefinitionId',
        )

        expect(client).toContain(
          'azureConnectionId',
        )

        expect(client).toContain(
          'azureConnectionVersionId',
        )
      },
    )

    it(
      'retains polling and safe ZIP download behavior',
      () => {
        expect(panel).toContain(
          'STEP240RD_AZURE_PERSISTED_STATUS_POLL',
        )

        expect(panel).toContain(
          'window.setInterval',
        )

        expect(panel).toContain(
          'URL.createObjectURL',
        )

        expect(panel).toContain(
          'URL.revokeObjectURL',
        )

        expect(panel).toContain(
          'Connect-ArtyAzure.ps1',
        )
      },
    )

    /*
     * STEP240RE2R2_CONTRACT_MERGED
     *
     * Source eligibility and enrollment state are independent read
     * authorities. Failed catalog retrieval must never be presented as
     * a successful empty eligible-source catalog.
     */
    it(
      'loads Azure enrollment and source authorities independently',
      () => {
        expect(
          panel,
        ).toContain(
          'Promise.allSettled',
        )

        expect(
          panel,
        ).toContain(
          'currentResult.status',
        )

        expect(
          panel,
        ).toContain(
          'optionsResult.status',
        )
      },
    )

    it(
      'fails package generation closed until both Azure reads succeed',
      () => {
        expect(
          panel,
        ).toContain(
          'enrollmentStateLoaded',
        )

        expect(
          panel,
        ).toContain(
          'sourceCatalogLoaded',
        )

        expect(
          panel,
        ).toContain(
          '!enrollmentStateLoaded ||',
        )

        expect(
          panel,
        ).toContain(
          '!sourceCatalogLoaded ||',
        )
      },
    )

    it(
      'does not translate source-catalog failure into an empty catalog',
      () => {
        expect(
          panel,
        ).toContain(
          'sourceCatalogLoaded &&',
        )

        expect(
          panel,
        ).toContain(
          'No eligible approved Microsoft Enterprise Application source',
        )
      },
    )

    it(
      'uses subscription-scoped Reader RBAC terminology',
      () => {
        expect(
          panel,
        ).toContain(
          'built-in Reader role directly at each subscription you select',
        )

        expect(
          panel,
        ).toContain(
          'subscription-scoped Azure Reader role assignments',
        )

        expect(
          panel,
        ).toContain(
          'guarded Azure Resource Manager read requests',
        )

        expect(
          panel,
        ).not.toContain(
          'required Azure application permission is assigned',
        )

        expect(
          panel,
        ).not.toContain(
          'application role to the service principal',
        )

        expect(
          panel,
        ).not.toContain(
          'Azure Resource Manager Azure request',
        )
      },
    )
    it(
      'keeps selected subscription identifiers separate from Azure required-action parsing',
      () => {
        expect(
          client,
        ).toContain(
          'STEP240RE2R3R3R3R3_AZURE_SUBSCRIPTION_ID_ARRAY_AUTHORITY',
        )

        expect(
          client,
        ).toMatch(
          /selectedSubscriptionIds:\s*subscriptionIds\(\s*item\.selectedSubscriptionIds,/,
        )

        expect(
          client,
        ).not.toMatch(
          /selectedSubscriptionIds:\s*permissions\(\s*item\.selectedSubscriptionIds,/,
        )

        expect(
          client,
        ).toContain(
          'Microsoft Azure onboarding returned duplicate selected subscriptions.',
        )
      },
    )
  },
)