import {
  describe,
  expect,
  it,
} from 'vitest'

import editor
  from './ComplianceOperationsSettingsStructuredEditor.tsx?raw'

import page
  from './ComplianceOperationsSettingsWorkspacePage.tsx?raw'

describe(
  'Compliance Operations structured Settings editor contract',
  () => {
    const sections = [
      'responsibilities',
      'review-schedules',
      'review-templates',
      'alert-rules',
      'device-coverage-rules',
      'inactivity-rules',
      'privilege-catalog',
      'service-account-rules',
      'software-rules',
      'escalations',
      'assessment-integration',
      'data-sources',
    ]

    it(
      'supports every canonical Settings section',
      () => {
        for (
          const section of
          sections
        ) {
          expect(
            editor,
          ).toContain(
            `case '${section}'`,
          )
        }
      },
    )

    it(
      'uses governed user and role principal selectors',
      () => {
        expect(
          editor,
        ).toContain(
          'PrincipalSinglePicker',
        )

        expect(
          editor,
        ).toContain(
          'PrincipalMultiPicker',
        )

        expect(
          editor,
        ).toContain(
          'MixedPrincipalPicker',
        )
      },
    )

    it(
      'uses governed canonical user and device exclusion selectors',
      () => {
        expect(
          editor,
        ).toContain(
          'InventoryMultiPicker',
        )

        expect(
          editor,
        ).toContain(
          'kind="User"',
        )

        expect(
          editor,
        ).toContain(
          'kind="Device"',
        )
      },
    )

    it(
      'uses the governed source connection picker',
      () => {
        expect(
          editor,
        ).toContain(
          'SourceConnectionPicker',
        )

        expect(
          editor,
        ).toContain(
          'listComplianceSettingsSourceConnectionOptions',
        )
      },
    )

    it(
      'preserves unresolved references without displaying identifiers',
      () => {
        expect(
          editor,
        ).toContain(
          "'Configured user'",
        )

        expect(
          editor,
        ).toContain(
          "'Configured role'",
        )

        expect(
          editor,
        ).toContain(
          "'Configured device'",
        )

        expect(
          editor,
        ).toContain(
          "'Configured source connection'",
        )
      },
    )

    it(
      'preserves opaque scope filters instead of exposing a raw JSON editor',
      () => {
        expect(
          editor,
        ).toContain(
          'is not exposed as raw JSON',
        )

        expect(
          editor,
        ).not.toContain(
          'label="Configuration JSON"',
        )
      },
    )

    it(
      'reloads authoritative section state before continued editing',
      () => {
        expect(
          editor,
        ).toContain(
          'getComplianceSettingsEditorSection',
        )

        expect(
          editor,
        ).toContain(
          'Reload',
        )
      },
    )

    it(
      'persists through the optimistic concurrency mutation boundary',
      () => {
        expect(
          editor,
        ).toContain(
          'saveComplianceSettingsEditorSection',
        )

        expect(
          editor,
        ).toContain(
          'current.concurrencyToken',
        )
      },
    )

    it(
      'wires the structured editor into the persistent Settings workspace',
      () => {
        expect(
          page,
        ).toContain(
          'ComplianceOperationsSettingsStructuredEditor',
        )

        expect(
          page,
        ).toContain(
          'selectedSection.canManage',
        )

        expect(
          page,
        ).toContain(
          'selectedSection.concurrencyToken',
        )
      },
    )
  },
)