import chrome
  from './ComplianceOperationsInventoryAreaChrome.tsx?raw'

import filterBar
  from './ComplianceOperationsInventoryFilterBar.tsx?raw'

import workspace
  from './ComplianceOperationsInventoryWorkspacePage.tsx?raw'

import sharedChrome
  from './ComplianceOperationsWorkspaceChrome.tsx?raw'

import model
  from '../../models/complianceOperationsInventoryWorkspaceModel.ts?raw'

import {
  describe,
  expect,
  it,
} from 'vitest'

describe(
  'Asset Inventory mockup-aligned area chrome and canonical filter contract',
  () => {
    it(
      'keeps breadcrumb and workspace actions in the shared Compliance Operations chrome',
      () => {
        for (
          const token
          of [
            'Breadcrumbs',
            'Sources',
            'Refresh status',
            'runtime.refresh',
            'WorkspaceSettingsAction',
            'ComplianceOperationsSourceHealthPanel',
          ]
        ) {
          expect(
            sharedChrome,
          ).toContain(
            token,
          )
        }

        for (
          const forbidden
          of [
            'Breadcrumbs',
            'Refresh status',
            'WorkspaceSettingsAction',
            'ComplianceOperationsSourceHealthPanel',
          ]
        ) {
          expect(
            chrome,
          ).not.toContain(
            forbidden,
          )
        }
      },
    )

    it(
      'renders the mockup title context metadata and permission-visible icon tabs',
      () => {
        for (
          const token
          of [
            'STEP240R9A_ASSET_INVENTORY_AREA_CHROME',
            'Asset Inventory —',
            'Target:',
            'Scope:',
            'Source:',
            'Latest observation:',
            'visibleAreaKeys',
            'DashboardRoundedIcon',
            'PeopleAltRoundedIcon',
            'DevicesOtherRoundedIcon',
            'GroupsRoundedIcon',
            'AdminPanelSettingsRoundedIcon',
            'ManageAccountsRoundedIcon',
            'Inventory2RoundedIcon',
            'primary.main',
            'primary.contrastText',
          ]
        ) {
          expect(
            chrome,
          ).toContain(
            token,
          )
        }
      },
    )

    it(
      'uses only canonical server-backed filter query keys',
      () => {
        for (
          const token
          of [
            "'statuses'",
            "'userTypes'",
            "'classificationKeys'",
            "'departments'",
            "'privilegedOnly'",
            "'operatingSystems'",
            "'missingSourceKeys'",
            "'managedOnly'",
            "'groupTypes'",
            "'membershipTypes'",
            "'roleAssignableOnly'",
            "'securityEnabledOnly'",
            "'assignmentStates'",
            "'assignmentPaths'",
            "'detectionStatuses'",
            "'subtypes'",
            "'inactiveOnly'",
            "'governanceStatuses'",
            "'publishers'",
            'pendingReviewOnly',
            'focusOnly',
            'groupBy',
          ]
        ) {
          expect(
            filterBar,
          ).toContain(
            token,
          )
        }

        for (
          const unsupported
          of [
            "'platforms'",
            "'ownerships'",
            "'riskStates'",
            "'groupStates'",
            "'scopes'",
            "'paths'",
            "'states'",
          ]
        ) {
          expect(
            filterBar,
          ).not.toContain(
            unsupported,
          )
        }
      },
    )

    it(
      'provides canonical bounded values observed-value expansion and exact open-value filtering',
      () => {
        for (
          const token
          of [
            "'CUI'",
            "'SPA'",
            "'CRMA'",
            "'OOS'",
            "'Unclassified'",
            "'SA'",
            "'OT'",
            "'GFE'",
            "'Active'",
            "'Eligible'",
            "'Direct'",
            "'GroupBased'",
            "'Possible'",
            "'Likely'",
            "'Confirmed'",
            "'NotServiceAccount'",
            "'BreakGlass'",
            "'Automation'",
            "'Application'",
            "'Integration'",
            "'SharedTechnical'",
            "'ReviewRequired'",
            "'Authorized'",
            "'Unauthorized'",
            "'Exception'",
            'optionsFor(',
            'Add exact value',
          ]
        ) {
          expect(
            filterBar,
          ).toContain(
            token,
          )
        }
      },
    )

    it(
      'renders the mockup search field and dropdown filter interaction',
      () => {
        for (
          const token
          of [
            'STEP240R9A_ASSET_INVENTORY_FILTER_BAR',
            'SearchRoundedIcon',
            'FilterAltRoundedIcon',
            'ExpandMoreRoundedIcon',
            'Filters (',
            '<Popover',
            'Filter inventory',
            'Clear all',
            'submitSearch',
            'commitSearchOnBlur',
          ]
        ) {
          expect(
            filterBar,
          ).toContain(
            token,
          )
        }
      },
    )

    it(
      'defines typed copy and source labels for every inventory area',
      () => {
        for (
          const token
          of [
            'STEP240R9A_INVENTORY_COPY_HELPERS',
            'complianceInventoryAreaDescriptions',
            'complianceInventorySearchPlaceholders',
            'complianceInventorySourceLabels',
            'Record<',
            'ComplianceInventoryArea',
            "'overview'",
            "'users'",
            "'devices'",
            "'groups'",
            "'privileged-access'",
            "'service-accounts'",
            "'software'",
          ]
        ) {
          expect(
            model,
          ).toContain(
            token,
          )
        }
      },
    )

    it(
      'wires shared inventory chrome and canonical filter bar into the live workspace',
      () => {
        for (
          const token
          of [
            '<ComplianceOperationsInventoryAreaChrome',
            '<ComplianceOperationsInventoryFilterBar',
            'inventoryAreaDescription',
            'inventorySearchPlaceholder',
            'inventorySourceLabel',
            'inventoryLatestObservationLabel',
            'visibleAreas.map(',
            'onAreaChange={',
            'changeArea',
            'STEP240R9A_AREA_CHROME_STATE',
            'STEP240R9A_LATEST_OBSERVATION_HELPER',
          ]
        ) {
          expect(
            workspace,
          ).toContain(
            token,
          )
        }

        expect(
          workspace,
        ).not.toContain(
          'const submitSearch =',
        )
      },
    )
  },
)