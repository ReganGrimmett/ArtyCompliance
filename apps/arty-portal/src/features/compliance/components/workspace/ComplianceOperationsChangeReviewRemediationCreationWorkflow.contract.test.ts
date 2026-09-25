import {
  describe,
  expect,
  it,
} from 'vitest'

import detail
  from './ComplianceOperationsChangeReviewDetailWorkspacePage.tsx?raw'

import inlineDialog
  from './ComplianceOperationsChangeReviewInlineActionDialog.tsx?raw'

import remediation
  from './ComplianceOperationsChangeReviewRemediationPicker.tsx?raw'

import remediationSelection
  from './ComplianceOperationsChangeReviewRemediationSelection.ts?raw'

describe(
  'Change Review Link Existing and Create New remediation workflow',
  () => {
    it(
      'exposes explicit Link Existing and Create New modes',
      () => {
        expect(
          remediation,
        ).toContain(
          'Link existing',
        )

        expect(
          remediation,
        ).toContain(
          'Create new',
        )

        expect(
          remediation,
        ).toContain(
          'Remediation workflow mode',
        )
      },
    )

    it(
      'uses server-owned creatableKinds rather than inferring create authority',
      () => {
        expect(
          remediation,
        ).toMatch(
          /response\s*\?\.\s*creatableKinds/,
        )

        expect(
          remediation,
        ).toContain(
          'creatableKinds.length',
        )

        expect(
          remediation,
        ).toContain(
          'listComplianceChangeReviewRemediationCreationOptions',
        )
      },
    )

    it(
      'provides canonical Task creation fields and governed assignment pickers',
      () => {
        for (
          const marker of [
            'Task title',
            'Description',
            'Priority',
            'Owner user',
            'Owner resource role',
            'Start',
            'Due',
            'optionKind="User"',
            'optionKind="ResourceRole"',
          ]
        ) {
          expect(
            remediation,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'provides Assessment scoped Finding creation without imposing a severity taxonomy',
      () => {
        for (
          const marker of [
            'Create Finding remediation',
            'optionKind="Assessment"',
            'Finding title',
            'Finding statement',
            'Finding type',
            'value="Gap"',
            'Severity key',
            'Impact',
            'Recommendation',
            'does not impose a universal severity taxonomy',
          ]
        ) {
          expect(
            remediation,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'provides canonical POAM creation and governed responsible-user selection',
      () => {
        for (
          const marker of [
            'Create POA&M remediation',
            'POA&M title',
            'Deficiency',
            'Remediation plan',
            'Responsible user',
            'Responsible party',
            'Target completion',
          ]
        ) {
          expect(
            remediation,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'never asks users for raw remediation assessment user or role ids',
      () => {
        expect(
          remediation,
        ).not.toContain(
          'Remediation ID',
        )

        expect(
          remediation,
        ).not.toContain(
          'Assessment ID',
        )

        expect(
          remediation,
        ).not.toContain(
          'Owner User ID',
        )

        expect(
          remediation,
        ).not.toContain(
          'Resource Role ID',
        )
      },
    )

    it(
      'requires a complete Create New payload before decline can submit',
      () => {
        expect(
          remediationSelection,
        ).toContain(
          'isComplianceOperationsRemediationSelectionComplete',
        )

        expect(
          inlineDialog,
        ).toContain(
          'isComplianceOperationsRemediationSelectionComplete',
        )

        expect(
          detail,
        ).toContain(
          'isComplianceOperationsRemediationSelectionComplete',
        )
      },
    )

    it(
      'uses atomic create-and-decline from the queue dialog',
      () => {
        expect(
          inlineDialog,
        ).toContain(
          'createComplianceChangeReviewRemediationAndDecline',
        )

        expect(
          inlineDialog,
        ).toMatch(
          /selectedRemediation\s*\?\.mode\s*===\s*'create'/,
        )

        expect(
          inlineDialog,
        ).toContain(
          "'create'",
        )

        expect(
          inlineDialog,
        ).toContain(
          'remediationKind:',
        )
      },
    )

    it(
      'uses atomic create-and-decline from the detail workspace',
      () => {
        expect(
          detail,
        ).toContain(
          'createComplianceChangeReviewRemediationAndDecline',
        )

        expect(
          detail,
        ).toContain(
          "selectedRemediation",
        )

        expect(
          detail,
        ).toContain(
          "'create'",
        )

        expect(
          detail,
        ).toContain(
          'remediationKind:',
        )
      },
    )

    it(
      'preserves Link Existing decline behavior in both surfaces',
      () => {
        expect(
          inlineDialog,
        ).toContain(
          'declineComplianceChangeReview',
        )

        expect(
          detail,
        ).toContain(
          'declineComplianceChangeReview',
        )

        expect(
          inlineDialog,
        ).toContain(
          "mode ===",
        )

        expect(
          inlineDialog,
        ).toContain(
          "'existing'",
        )

        expect(
          detail,
        ).toContain(
          "'existing'",
        )
      },
    )

    it(
      'keeps the decline decision reason required and concurrency protected',
      () => {
        expect(
          inlineDialog,
        ).toContain(
          'Decision reason',
        )

        expect(
          inlineDialog,
        ).toContain(
          'expectedConcurrencyToken:',
        )

        expect(
          detail,
        ).toContain(
          'expectedConcurrencyToken:',
        )
      },
    )

    it(
      'expands decline dialogs while preserving responsive field stacking',
      () => {
        expect(
          inlineDialog,
        ).toContain(
          "? 'md'",
        )

        expect(
          detail,
        ).toContain(
          "? 'md'",
        )

        expect(
          remediation,
        ).toContain(
          "xs:",
        )

        expect(
          remediation,
        ).toContain(
          "'column'",
        )

        expect(
          remediation,
        ).toContain(
          "md:",
        )

        expect(
          remediation,
        ).toContain(
          "'row'",
        )
      },
    )
  },
)