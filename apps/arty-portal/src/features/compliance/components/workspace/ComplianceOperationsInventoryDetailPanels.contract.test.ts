import {
  describe,
  expect,
  it,
} from 'vitest'

import source
  from './ComplianceOperationsInventoryDetailPanels.tsx?raw'

describe(
  'Compliance Operations inventory detail panels contract',
  () => {
    it(
      'renders all six domain-specific record experiences',
      () => {
        for (
          const marker
          of [
            'UserPanel',
            'DevicePanel',
            'GroupPanel',
            'PrivilegedPanel',
            'ServiceAccountPanel',
            'SoftwarePanel',
          ]
        ) {
          expect(
            source,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'preserves canonical user and device detail vocabulary',
      () => {
        for (
          const marker
          of [
            'SharePoint Access',
            'Sign-In Activity',
            'Identity & Hardware',
            'Source Coverage',
            'Device Found In',
            'Canonical User to Device association is not currently available',
          ]
        ) {
          expect(
            source,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'visually separates Microsoft observed Service Account data from Arty governance data',
      () => {
        expect(
          source,
        ).toContain(
          'Microsoft Observed Data',
        )

        expect(
          source,
        ).toContain(
          'Arty Governance Data',
        )

        expect(
          source,
        ).toContain(
          'Secrets and credential values are never displayed.',
        )
      },
    )

    it(
      'uses canonical identifiers for inventory cross-links',
      () => {
        expect(
          source,
        ).toContain(
          'validComplianceInventoryRecordId',
        )

        for (
          const area
          of [
            'users',
            'devices',
            'groups',
            'privileged-access',
            'software',
          ]
        ) {
          const literalArea =
            `area="${area}"`

          const configuredArea =
            new RegExp(
              `linkArea:\\s*['"]${area}['"]`,
            )

          expect(
            source.includes(
              literalArea,
            ) ||
            configuredArea.test(
              source,
            ),
          ).toBe(
            true,
          )
        }
      },
    )

    it(
      'renders explicit restricted and unavailable projection states',
      () => {
        expect(
          source,
        ).toContain(
          'permission restricted',
        )

        expect(
          source,
        ).toContain(
          'does not infer or fabricate missing relationships',
        )
      },
    )

    it(
      'never renders raw source payload or governance snapshot JSON',
      () => {
        for (
          const forbidden
          of [
            'normalizedPayloadJson',
            'technicalMetadataJson',
            'beforeSnapshotJson',
            'afterSnapshotJson',
            'JSON.stringify(',
          ]
        ) {
          expect(
            source,
          ).not.toContain(
            forbidden,
          )
        }
      },
    )

    it(
      'uses responsive scrollable tabs and horizontally safe tables',
      () => {
        expect(
          source,
        ).toContain(
          'variant="scrollable"',
        )

        expect(
          source,
        ).toContain(
          'allowScrollButtonsMobile',
        )

        expect(
          source,
        ).toContain(
          "overflowX:",
        )

        expect(
          source,
        ).toContain(
          "'repeat(3,minmax(0,1fr))'",
        )
      },
    )
  },
)
