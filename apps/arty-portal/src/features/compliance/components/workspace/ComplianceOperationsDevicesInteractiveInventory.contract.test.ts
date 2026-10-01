import surface
  from './ComplianceOperationsDevicesInventorySurface.tsx?raw'

import workspace
  from './ComplianceOperationsInventoryWorkspacePage.tsx?raw'

import model
  from '../../models/complianceOperationsInventoryWorkspaceModel.ts?raw'

import {
  describe,
  expect,
  it,
} from 'vitest'

describe(
  'Devices interactive Asset Inventory contract',
  () => {
    it(
      'renders all six approved Devices cards',
      () => {
        for (
          const label
          of [
            'Total Devices',
            'Managed Devices',
            'CUI Devices',
            'Missing Defender',
            'Missing Intune',
            'Pending Review',
          ]
        ) {
          expect(
            surface,
          ).toContain(
            `'${label}'`,
          )
        }
      },
    )

    it(
      'uses Overview-equivalent card interaction',
      () => {
        expect(surface).toContain(
          'component="button"',
        )

        expect(surface).toContain(
          "'translateY(-2px)'",
        )

        expect(surface).toContain(
          'boxShadow:',
        )

        expect(surface).toContain(
          'aria-pressed={',
        )

        expect(surface).toContain(
          'Attention required',
        )
      },
    )

    it(
      'uses relevant iconography and dynamic alert copy',
      () => {
        for (
          const marker
          of [
            'DevicesRoundedIcon',
            'CheckCircleRoundedIcon',
            'AdminPanelSettingsRoundedIcon',
            'WarningAmberRoundedIcon',
            'AppsRoundedIcon',
            'ScheduleRoundedIcon',
            'enrolled in Intune',
            'No classified endpoints',
            'without protection',
            'not enrolled',
            'need validation',
          ]
        ) {
          expect(
            surface,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'maps all six cards to canonical server-backed filters',
      () => {
        expect(workspace).toContain(
          'changeDevicesMetricFilter',
        )

        expect(workspace).toContain(
          'filters.managedOnly =',
        )

        expect(workspace).toContain(
          'filters.classificationKeys =',
        )

        expect(workspace).toContain(
          'filters.missingSourceKeys =',
        )

        expect(workspace).toContain(
          'patch.pendingReviewOnly =',
        )

        expect(model).toContain(
          "'managedOnly'",
        )
      },
    )

    it(
      'matches the approved Devices table design',
      () => {
        for (
          const label
          of [
            'Device',
            'Owner / Primary User',
            'Classification',
            'Operating System',
            'Management',
            'Security',
            'Compliance',
            'Last Observed',
            'Risk / Review',
            'Actions',
          ]
        ) {
          expect(
            surface,
          ).toContain(
            label,
          )
        }

        expect(surface).toContain(
          'Select all devices on this page',
        )

        expect(surface).toContain(
          '<CoverageBadge',
        )

        expect(surface).toContain(
          '<ReviewChip',
        )

        expect(surface).toMatch(
          />\s*View\s*</,
        )

        expect(surface).toContain(
          '<TablePagination',
        )
      },
    )
  },
)