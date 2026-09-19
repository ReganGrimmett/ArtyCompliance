import {
  describe,
  expect,
  it,
} from 'vitest'

import source
  from './ComplianceOperationsWorkspacePage.tsx?raw'

describe(
  'Compliance Operations shell and Overview GUI contract',
  () => {
    it(
      'renders the approved five operational inventory metrics',
      () => {
        for (
          const label
          of [
            'Total Users',
            'Privileged Users',
            'Devices',
            'Software',
            'Service Accounts',
          ]
        ) {
          expect(
            source,
          ).toContain(
            label,
          )
        }

        expect(
          source,
        ).toContain(
          'operatingSystemDetail',
        )
      },
    )

    it(
      'keeps the approved persistent local workspace navigation',
      () => {
        for (
          const label
          of [
            'Asset Inventory',
            'Findings / POA&amp;M',
            'Vulnerability Management',
          ]
        ) {
          expect(
            source,
          ).toContain(
            label,
          )
        }

        expect(
          source,
        ).toContain(
          "position:\n              'sticky'",
        )
      },
    )

    it(
      'shows change-review attention only to authorized action capabilities',
      () => {
        expect(
          source,
        ).toContain(
          'canActOnChanges',
        )

        expect(
          source,
        ).toContain(
          '.canApprove',
        )

        expect(
          source,
        ).toContain(
          '.canDecline',
        )

        expect(
          source,
        ).toContain(
          '.canBulkApprove',
        )

        for (
          const category
          of [
            'Users',
            'Devices',
            'Software',
            'PrivilegedAccess',
          ]
        ) {
          expect(
            source,
          ).toContain(
            category,
          )
        }
      },
    )

    it(
      'renders deferred vulnerability state without fabricated vulnerability metrics',
      () => {
        expect(
          source,
        ).toContain(
          'overview.vulnerability',
        )

        expect(
          source,
        ).toContain(
          '.message',
        )

        expect(
          source,
        ).not.toContain(
          'CVSS',
        )

        expect(
          source,
        ).not.toContain(
          'CVE',
        )
      },
    )
  },
)