import {
  describe,
  expect,
  it,
} from 'vitest'

import source
  from './ComplianceOperationsSettingsWorkspacePage.tsx?raw'

describe(
  'Compliance Operations settings workspace contract',
  () => {
    it(
      'loads the server-backed settings bundle',
      () => {
        expect(
          source,
        ).toContain(
          'getComplianceOperationsSettingsBundle(',
        )
      },
    )

    it(
      'cancels stale reads when workspace context changes',
      () => {
        expect(
          source,
        ).toContain(
          'new AbortController()',
        )

        expect(
          source,
        ).toContain(
          'controller.abort()',
        )
      },
    )

    it(
      'shows only sections returned by the authorized bundle',
      () => {
        expect(
          source,
        ).toContain(
          'visibleKeys',
        )

        expect(
          source,
        ).toContain(
          'visibleDefinitions',
        )
      },
    )

    it(
      'distinguishes manage and view-only settings',
      () => {
        expect(
          source,
        ).toContain(
          "'Manage'",
        )

        expect(
          source,
        ).toContain(
          "'View only'",
        )
      },
    )

    it(
      'shows schema and persisted version metadata',
      () => {
        expect(
          source,
        ).toContain(
          '`Schema ${props.section.schemaVersion}`',
        )

        expect(
          source,
        ).toContain(
          '`Version ${props.section.version}`',
        )
      },
    )

    it(
      'recognizes canonical default configuration',
      () => {
        expect(
          source,
        ).toContain(
          'Default configuration',
        )

        expect(
          source,
        ).toContain(
          'canonical Arty default configuration',
        )
      },
    )

    it(
      'uses safe configuration summaries instead of raw JSON',
      () => {
        expect(
          source,
        ).toContain(
          'complianceSettingsConfigurationSummary(',
        )

        expect(
          source,
        ).not.toContain(
          '<pre',
        )

        expect(
          source,
        ).not.toContain(
          'JSON.stringify(',
        )
      },
    )

    it(
      'persists selected section in URL state',
      () => {
        expect(
          source,
        ).toContain(
          'useSearchParams()',
        )

        expect(
          source,
        ).toMatch(
          /setSearchParams\(\s*\{\s*section:\s*key,\s*\},\s*\{\s*replace:\s*true,/,
        )
      },
    )

    it(
      'uses the canonical Compliance Operations shell without duplicating workspace navigation',
      () => {
        expect(
          source,
        ).toContain(
          "navigate('/compliance')",
        )

        expect(
          source,
        ).toContain(
          'aria-label="Compliance Operations settings sections"',
        )

        expect(
          source,
        ).not.toContain(
          'aria-label="Compliance Operations workspace navigation"',
        )

        expect(
          source,
        ).not.toContain(
          "'/compliance/inventory'",
        )

        expect(
          source,
        ).not.toContain(
          "'/compliance/change-reviews'",
        )

        expect(
          source,
        ).not.toContain(
          "'/compliance/scheduled-reviews'",
        )
      },
    )

    it(
      'contains no primary raw settings identifier display',
      () => {
        expect(
          source,
        ).not.toContain(
          'updatedByUserId',
        )

        expect(
          source,
        ).not.toContain(
          'connectionVersionId',
        )

        expect(
          source,
        ).not.toContain(
          'concurrencyToken}',
        )
      },
    )
  },
)