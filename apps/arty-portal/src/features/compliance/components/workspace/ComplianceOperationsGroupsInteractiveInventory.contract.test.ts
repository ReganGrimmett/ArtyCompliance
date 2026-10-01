import surface
  from './ComplianceOperationsGroupsInventorySurface.tsx?raw'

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
  'Groups interactive Asset Inventory contract',
  () => {
    it(
      'renders the six approved Groups KPI cards',
      () => {
        for (
          const label
          of [
            'Total Groups',
            'Security Enabled',
            'Dynamic',
            'Role Assignable',
            'Privileged Groups',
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
      'uses Overview-equivalent hover and selection behavior',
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
          'Baseline pending',
        )
      },
    )

    it(
      'uses distinct domain-appropriate card icons',
      () => {
        for (
          const marker
          of [
            'GroupsRoundedIcon',
            'CheckCircleRoundedIcon',
            'AppsRoundedIcon',
            'KeyRoundedIcon',
            'AdminPanelSettingsRoundedIcon',
            'ScheduleRoundedIcon',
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
      'maps every Groups card to existing server-backed query authority',
      () => {
        expect(workspace).toContain(
          'changeGroupsMetricFilter',
        )

        expect(workspace).toContain(
          'filters.securityEnabledOnly =',
        )

        expect(workspace).toContain(
          'filters.membershipTypes =',
        )

        expect(workspace).toContain(
          "'Dynamic'",
        )

        expect(workspace).toContain(
          'filters.roleAssignableOnly =',
        )

        expect(workspace).toContain(
          'patch.focusOnly =',
        )

        expect(workspace).toContain(
          'patch.pendingReviewOnly =',
        )

        for (
          const key
          of [
            'membershipTypes',
            'roleAssignableOnly',
            'securityEnabledOnly',
            'privilegedOnly',
          ]
        ) {
          expect(
            model,
          ).toContain(
            `'${key}'`,
          )
        }
      },
    )

    it(
      'matches the approved Groups table design',
      () => {
        for (
          const label
          of [
            'Group',
            'Type',
            'Membership',
            'Access Profile',
            'Security',
            'Users',
            'Privileged Assignments',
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
          'Select all groups on this page',
        )

        expect(surface).toContain(
          'Role assignable',
        )

        expect(surface).toContain(
          'Not enabled',
        )

        expect(surface).toContain(
          'Needs review',
        )

        expect(surface).toContain(
          'Compliant',
        )

        expect(surface).toContain(
          'Elevated',
        )

        expect(surface).toContain(
          'Privileged',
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