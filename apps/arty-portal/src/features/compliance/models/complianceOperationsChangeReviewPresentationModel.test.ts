import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  complianceChangeReviewAccessContextLabel,
  complianceChangeReviewCategoryLabel,
  complianceChangeReviewChangeTypeLabel,
  complianceChangeReviewEventLabel,
  complianceChangeReviewFieldLabel,
  complianceChangeReviewRecipientResolutionLabel,
  complianceChangeReviewSourceAuthorityLabel,
  complianceChangeReviewSourceLabel,
  complianceChangeReviewSubjectLabel,
} from './complianceOperationsChangeReviewPresentationModel'

describe(
  'Compliance Operations Change Review presentation model',
  () => {
    it(
      'uses explicit business labels for canonical source-driven change types',
      () => {
        expect(
          complianceChangeReviewChangeTypeLabel(
            'users.license-changed',
          ),
        ).toBe(
          'User licenses changed',
        )

        expect(
          complianceChangeReviewChangeTypeLabel(
            'privileged.directory-role-changed',
          ),
        ).toBe(
          'Directory role assignment changed',
        )

        expect(
          complianceChangeReviewChangeTypeLabel(
            'devices.missing-required-coverage',
          ),
        ).toBe(
          'Device missing required source coverage',
        )
      },
    )

    it(
      'keeps unknown future change types visible through deterministic humanization',
      () => {
        expect(
          complianceChangeReviewChangeTypeLabel(
            'future.new-control-state',
          ),
        ).toBe(
          'Future New Control State',
        )
      },
    )

    it(
      'humanizes categories and canonical subject kinds',
      () => {
        expect(
          complianceChangeReviewCategoryLabel(
            'PrivilegedAccess',
          ),
        ).toBe(
          'Privileged Access',
        )

        expect(
          complianceChangeReviewCategoryLabel(
            'ServiceAccounts',
          ),
        ).toBe(
          'Service Accounts',
        )

        expect(
          complianceChangeReviewSubjectLabel(
            'PrivilegedAssignment',
          ),
        ).toBe(
          'Privileged Assignment',
        )
      },
    )

    it(
      'presents connector and internal governance sources without exposing authority identifiers',
      () => {
        expect(
          complianceChangeReviewSourceLabel(
            'Entra',
          ),
        ).toBe(
          'Microsoft Entra ID',
        )

        expect(
          complianceChangeReviewSourceLabel(
            'ComplianceOperationsGovernance',
          ),
        ).toBe(
          'Arty Governance',
        )

        expect(
          complianceChangeReviewSourceAuthorityLabel(
            'Entra',
            'tenant-authority-raw-value',
          ),
        ).toBe(
          'Connected Entra tenant',
        )

        expect(
          complianceChangeReviewSourceAuthorityLabel(
            'ComplianceOperationsGovernance',
            'System',
          ),
        ).toBe(
          'Arty system authority',
        )
      },
    )

    it(
      'presents immutable event and routing provenance in business language',
      () => {
        expect(
          complianceChangeReviewEventLabel(
            'LinkedWorkAssociated',
          ),
        ).toBe(
          'Remediation linked',
        )

        expect(
          complianceChangeReviewRecipientResolutionLabel(
            'AlertRule',
          ),
        ).toBe(
          'Alert rule',
        )

        expect(
          complianceChangeReviewAccessContextLabel(
            'ProviderDelegated',
            'Assessor',
          ),
        ).toBe(
          'Provider delegated · Assessor',
        )
      },
    )

    it(
      'humanizes snapshot keys while preserving technical acronyms',
      () => {
        expect(
          complianceChangeReviewFieldLabel(
            'userPrincipalName',
          ),
        ).toBe(
          'User Principal Name',
        )

        expect(
          complianceChangeReviewFieldLabel(
            'isPimAssignment',
          ),
        ).toBe(
          'PIM Assignment',
        )

        expect(
          complianceChangeReviewFieldLabel(
            'futureApiUrl',
          ),
        ).toBe(
          'Future API URL',
        )
      },
    )
  },
)