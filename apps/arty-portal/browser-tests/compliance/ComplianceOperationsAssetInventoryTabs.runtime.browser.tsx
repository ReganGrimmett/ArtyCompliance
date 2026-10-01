import {
  afterEach,
  beforeEach,
  describe,
  expect,
  it,
  vi,
} from 'vitest'

import {
  page,
  userEvent,
} from 'vitest/browser'

import {
  act,
} from 'react'

import {
  createRoot,
  type Root,
} from 'react-dom/client'

import {
  CssBaseline,
  ThemeProvider,
  createTheme,
} from '@mui/material'

import {
  MemoryRouter,
} from 'react-router-dom'

globalThis.IS_REACT_ACT_ENVIRONMENT =
  true

import {
  complianceOperationsPermissions as P,
} from '../../src/features/compliance/security/complianceOperationsPermissions'

import type {
  ComplianceInventoryQueryState,
} from '../../src/features/compliance/models/complianceOperationsInventoryWorkspaceModel'

import ComplianceOperationsInventoryWorkspacePage
  from '../../src/features/compliance/components/workspace/ComplianceOperationsInventoryWorkspacePage'


import ComplianceOperationsWorkspaceChrome
  from '../../src/features/compliance/components/workspace/ComplianceOperationsWorkspaceChrome'
import {
  WorkspaceSettingsContext,
  type WorkspaceSettingsCatalog,
} from '../../src/features/settings/WorkspaceSettingsContext'
import {
  complianceScopeKey,
} from '../../src/features/compliance/security/complianceOperationsAccess'
import {
  complianceOperationsRequestScope,
} from '../../src/features/compliance/security/complianceOperationsSessionScope'
const services =
  vi.hoisted(
    () => ({
      session:
        vi.fn(),
      workspace:
        vi.fn(),
      inventory:
        vi.fn(),
      refresh:
        vi.fn(),
    }),
  )

vi.mock(
  '../../src/auth/ArtySessionContext',
  () => ({
    useArtySession:
      services.session,
  }),
)

vi.mock(
  '../../src/features/compliance/context/ComplianceOperationsWorkspaceContext',
  () => ({
    useComplianceWorkspace:
      services.workspace,
  }),
)

vi.mock(
  '../../src/services/api/complianceOperationsInventory',
  async importOriginal => {
    const actual =
      await importOriginal<
        typeof import(
          '../../src/services/api/complianceOperationsInventory'
        )
      >()

    return {
      ...actual,
      getComplianceOperationsInventory:
        services.inventory,
    }
  },
)

const targetOrganizationId =
  '8bd00000-0000-4000-8000-000000000001'

const userId =
  '8bd00000-0000-4000-8000-000000000101'

const deviceId =
  '8bd00000-0000-4000-8000-000000000201'

const groupId =
  '8bd00000-0000-4000-8000-000000000301'

const privilegedAssignmentId =
  '8bd00000-0000-4000-8000-000000000401'

const serviceAccountProfileId =
  '8bd00000-0000-4000-8000-000000000501'

const softwareProductId =
  '8bd00000-0000-4000-8000-000000000601'

const summary = {
  totalUsers:
    1,
  activeUsers:
    1,
  guestUsers:
    0,
  privilegedUsers:
    1,
  inactiveUsers:
    0,
  disabledUsers:
    0,
  pendingReviewUsers:
    0,

  totalDevices:
    1,
  managedDevices:
    1,
  cuiDevices:
    1,
  missingDefenderDevices:
    0,
  missingIntuneDevices:
    0,
  pendingReviewDevices:
    0,

  totalGroups:
    1,
  securityEnabledGroups:
    1,
  dynamicGroups:
    0,
  roleAssignableGroups:
    1,
  privilegedGroups:
    1,
  pendingReviewGroups:
    0,

  distinctPrivilegedUsers:
    1,
  directPrivilegedUsers:
    1,
  groupBasedPrivilegedUsers:
    0,
  totalAssignments:
    1,
  activeAssignments:
    1,
  eligibleAssignments:
    0,
  directAssignments:
    1,
  groupBasedAssignments:
    0,
  pimAssignments:
    0,
  pendingReviewAssignments:
    0,

  totalProfiles:
    1,
  confirmedServiceAccounts:
    1,
  candidateServiceAccounts:
    0,
  notServiceAccountUsers:
    0,
  inactiveProfiles:
    0,
  privilegedServiceAccounts:
    1,
  pendingReviewProfiles:
    0,

  totalProducts:
    1,
  reviewRequiredProducts:
    0,
  authorizedProducts:
    1,
  unauthorizedProducts:
    0,
  exceptionProducts:
    0,
  totalVersions:
    1,
  totalInstallations:
    3,
  publisherCount:
    1,
  pendingReviewProducts:
    0,
}

const rows = {
  users: {
    id:
      userId,
    displayName:
      'Runtime Inventory User',
    userPrincipalName:
      'runtime.user@example.test',
    email:
      'runtime.user@example.test',
    userType:
      'Member',
    status:
      'enabled',
    classificationKey:
      'CUI',
    department:
      'Security',
    licenseCount:
      1,
    groupCount:
      1,
    privilegedRoleCount:
      1,
    lastSignInAtUtc:
      '2026-09-30T20:00:00Z',
    inactiveDays:
      0,
    lastReviewedAtUtc:
      '2026-09-30T19:00:00Z',
    reviewStatus:
      'Reviewed',
  },

  devices: {
    id:
      deviceId,
    displayName:
      'RUNTIME-DEVICE-01',
    classificationKey:
      'CUI',
    operatingSystem:
      'Windows',
    operatingSystemVersion:
      '11',
    complianceState:
      'Compliant',
    intuneCoverage:
      'Present',
    defenderCoverage:
      'Present',
    isManaged:
      true,
    inactiveDays:
      0,
    lastObservedAtUtc:
      '2026-09-30T20:01:00Z',
    pendingReviewCount:
      0,
  },

  groups: {
    id:
      groupId,
    displayName:
      'Runtime Security Group',
    groupType:
      'Security',
    membershipType:
      'Assigned',
    isRoleAssignable:
      true,
    isSecurityEnabled:
      true,
    userMemberCount:
      1,
    privilegedAssignmentCount:
      1,
    lastObservedAtUtc:
      '2026-09-30T20:02:00Z',
    pendingReviewCount:
      0,
  },

  'privileged-access': {
    assignmentId:
      privilegedAssignmentId,
    complianceUserId:
      userId,
    canonicalUserAvailable:
      true,
    userDisplayName:
      'Runtime Privileged User',
    userPrincipalName:
      'runtime.privileged@example.test',
    roleStableKey:
      'entra.role.runtime-test',
    roleDisplayName:
      'Runtime Directory Role',
    assignmentState:
      'Active',
    assignmentPath:
      'Direct',
    groupDetailsVisible:
      true,
    complianceGroupId:
      null,
    groupDisplayName:
      null,
    scopeType:
      'Tenant',
    scopeObjectId:
      '/',
    scopeDisplayName:
      'Tenant',
    isPimAssignment:
      false,
    assignmentDateUtc:
      '2026-09-30T18:00:00Z',
    expirationUtc:
      null,
    lastObservedAtUtc:
      '2026-09-30T20:03:00Z',
    pendingReviewCount:
      0,
  },

  'service-accounts': {
    profileId:
      serviceAccountProfileId,
    complianceUserId:
      userId,
    displayName:
      'Runtime Service Account',
    userPrincipalName:
      'svc.runtime@example.test',
    email:
      'svc.runtime@example.test',
    userStatus:
      'enabled',
    userDeleted:
      false,
    detectionStatus:
      'Confirmed',
    isActive:
      true,
    subtype:
      'Automation',
    candidateSignalCount:
      2,
    isPrivileged:
      true,
    privilegedRoleCount:
      1,
    pendingReviewCount:
      0,
    lastReviewedAtUtc:
      '2026-09-30T18:30:00Z',
    nextReviewAtUtc:
      '2026-10-30T18:30:00Z',
    updatedAtUtc:
      '2026-09-30T20:04:00Z',
  },

  software: {
    productId:
      softwareProductId,
    displayName:
      'Runtime Security Agent',
    publisher:
      'Arty Runtime Publisher',
    governanceStatus:
      'Authorized',
    versionCount:
      1,
    installationCount:
      3,
    deviceCount:
      1,
    pendingReviewCount:
      0,
    lastObservedAtUtc:
      '2026-09-30T20:05:00Z',
  },
} as const

const tabFixtures = [
  {
    area:
      'users',
    label:
      'Users',
    rowText:
      'Runtime Inventory User',
  },
  {
    area:
      'devices',
    label:
      'Devices',
    rowText:
      'RUNTIME-DEVICE-01',
  },
  {
    area:
      'groups',
    label:
      'Groups',
    rowText:
      'Runtime Security Group',
  },
  {
    area:
      'privileged-access',
    label:
      'Privileged Access',
    rowText:
      'Runtime Directory Role',
  },
  {
    area:
      'service-accounts',
    label:
      'Service Accounts',
    rowText:
      'Runtime Service Account',
  },
  {
    area:
      'software',
    label:
      'Software',
    rowText:
      'Runtime Security Agent',
  },
] as const

const visualFixtures = [
  {
    area:
      'overview',
    label:
      'Overview',
  },
  {
    area:
      'users',
    label:
      'Users',
  },
  {
    area:
      'devices',
    label:
      'Devices',
  },
  {
    area:
      'groups',
    label:
      'Groups',
  },
  {
    area:
      'privileged-access',
    label:
      'Privileged Access',
  },
  {
    area:
      'service-accounts',
    label:
      'Service Accounts',
  },
  {
    area:
      'software',
    label:
      'Software',
  },
] as const
type ListArea =
  typeof tabFixtures[number]['area']

function inventoryResult(
  state:
    ComplianceInventoryQueryState,
) {
  if (
    state.area ===
    'overview'
  ) {
    return {
      kind:
        'overview' as const,

      data: {
        evaluatedAtUtc:
          '2026-09-30T20:10:00Z',

        currentAsOfUtc:
          '2026-09-30T20:05:00Z',

        users: {
          totalUsers:
            1,
          activeUsers:
            1,
          guestUsers:
            0,
          inactiveUsers:
            0,
          pendingChangeReviews:
            0,
        },

        privilegedUsers: {
          distinctPrivilegedUsers:
            1,
          activeAssignments:
            1,
        },

        devices: {
          totalDevices:
            1,
          operatingSystems: [
            'Windows',
          ],
        },

        groups: {
          totalGroups:
            1,
          privilegedGroups:
            1,
          dynamicGroups:
            0,
          securityEnabledGroups:
            1,
        },

        software: {
          totalProducts:
            1,
          reviewRequiredProducts:
            0,
          unauthorizedProducts:
            0,
        },

        serviceAccounts: {
          confirmedServiceAccounts:
            1,
          candidateServiceAccounts:
            0,
        },

        dashboard: {
          trends: {
            users:
              null,
            devices:
              null,
            groups:
              null,
            privilegedAccess:
              null,
            serviceAccounts:
              null,
            software:
              null,
          },

          distribution: [
            {
              categoryKey:
                'Users',
              displayName:
                'Users',
              count:
                1,
            },
            {
              categoryKey:
                'Devices',
              displayName:
                'Devices',
              count:
                1,
            },
          ],

          changesLast30Days: [],

          topSoftware: [
            {
              productId:
                softwareProductId,
              displayName:
                'Runtime Security Agent',
              publisher:
                'Arty Runtime Publisher',
              installationCount:
                3,
              deviceCount:
                1,
              governanceStatus:
                'Authorized',
            },
          ],

          recentActivity: [],
        },

        changeReviews:
          null,

        scheduledReviews:
          null,

        sourceHealth:
          null,
      },
    }
  }

  const area =
    state.area as
      ListArea

  return {
    kind:
      'list' as const,

    data: {
      summary,

      items: [
        rows[
          area
        ],
      ],

      page:
        state.page,

      pageSize:
        state.pageSize,

      totalCount:
        1,

      sort:
        state.sort,

      direction:
        state.direction,
    },
  }
}

// STEP240R9D_FULL_ROUTE_CHILD_SEAMS
vi.mock(
  '../../src/features/compliance/components/workspace/ComplianceOperationsPendingChangeBanner',
  () => ({
    default:
      () =>
        null,
  }),
)

vi.mock(
  '../../src/features/compliance/components/workspace/ComplianceOperationsSourceHealthPanel',
  () => ({
    default:
      () =>
        null,
  }),
)
function fullRouteRuntimeScope() {
  const current =
    services.session()

  const scope =
    complianceOperationsRequestScope(
      current.context,
      current.workspaceSessionKey,
    )

  if (!scope) {
    throw new Error(
      'Full-route browser fixture could not resolve its Compliance Operations scope.',
    )
  }

  return scope
}

function fullRouteRuntimeAccess() {
  const scope =
    fullRouteRuntimeScope()

  const requirements =
    Object.fromEntries(
      scope.permissions.map(
        permission => [
          permission,
          permission ===
            P.workspaceView
            ? [
                P.workspaceView,
              ]
            : [
                P.workspaceView,
                permission,
              ],
        ],
      ),
    )

  return {
    scopeKey:
      complianceScopeKey(
        scope,
      )!,
    target:
      scope.target,
    targetName:
      'Arty Runtime Organization',
    actorOrganizationName:
      'Arty Runtime Organization',
    userId:
      '30000000-0000-0000-0000-000000000001',
    evaluatedAtUtc:
      '2026-09-30T20:10:00Z',
    grantedPermissions:
      scope.permissions,
    permissionRequirements:
      requirements,
  }
}

const fullRouteSettingsCatalog:
  WorkspaceSettingsCatalog = {
    loading:
      false,
    error:
      null,
    reload:
      () =>
        undefined,
    entries: [
      {
        key:
          'compliance-operations',
        targetKind:
          'Organization',
        targetId:
          targetOrganizationId,
        targetName:
          'Arty Runtime Organization',
        sections: [
          {
            key:
              'data-sources',
            label:
              'Data Sources',
            group:
              'Integration',
            description:
              'Configure authorized Compliance Operations sources.',
            viewPermission:
              P.workspaceView,
            managePermission:
              P.workspaceView,
            canManage:
              false,
          },
        ],
      },
    ],
  }
const theme =
  createTheme({
    components: {
      MuiButtonBase: {
        defaultProps: {
          disableRipple:
            true,
        },
      },
    },
  })

let root:
  Root |
  null =
    null

let host:
  HTMLDivElement |
  null =
    null

function workspaceElement() {
  return (
    <ThemeProvider
      theme={
        theme
      }
    >
      <CssBaseline />

      <MemoryRouter
        initialEntries={[
          '/compliance/inventory?area=users&page=1&pageSize=25&sort=name&direction=asc',
        ]}
      >
        <ComplianceOperationsInventoryWorkspacePage />
      </MemoryRouter>
    </ThemeProvider>
  )
}

function fullRouteWorkspaceElement() {
  return (
    <ThemeProvider
      theme={theme}
    >
      <CssBaseline />

      <MemoryRouter
        initialEntries={[
          '/compliance/inventory?area=users&page=1&pageSize=25&sort=name&direction=asc',
        ]}
      >
        <WorkspaceSettingsContext.Provider
          value={
            fullRouteSettingsCatalog
          }
        >
          <ComplianceOperationsWorkspaceChrome>
            <ComplianceOperationsInventoryWorkspacePage />
          </ComplianceOperationsWorkspaceChrome>
        </WorkspaceSettingsContext.Provider>
      </MemoryRouter>
    </ThemeProvider>
  )
}

async function renderFullRouteWorkspace() {
  host =
    document.createElement(
      'div',
    )

  host.setAttribute(
    'data-testid',
    'asset-inventory-full-route-host',
  )

  document.body.appendChild(
    host,
  )

  root =
    createRoot(
      host,
    )

  await act(
    async () => {
      root!.render(
        fullRouteWorkspaceElement(),
      )

      await Promise.resolve()
    },
  )
}
async function renderWorkspace() {
  host =
    document.createElement(
      'div',
    )

  host.setAttribute(
    'data-testid',
    'asset-inventory-runtime-host',
  )

  document.body.appendChild(
    host,
  )

  root =
    createRoot(
      host,
    )

  await act(
    async () => {
      root!.render(
        workspaceElement(),
      )

      await Promise.resolve()
    },
  )
}

async function settleMuiTransitions() {
  await new Promise<void>(
    resolve => {
      window.setTimeout(
        resolve,
        500,
      )
    },
  )
}
async function clickTab(
  label:
    string,
) {
  await act(
    async () => {
      await userEvent.click(
        page.getByRole(
          'tab',
          {
            name:
              label,
            exact:
              true,
          },
        ),
      )
    },
  )
}

beforeEach(
  () => {
    services.session.mockReset()
    services.workspace.mockReset()
    services.inventory.mockReset()
    services.refresh.mockReset()

    services.session.mockReturnValue({
      context: {
        organizationId:
          targetOrganizationId,
        organizationName:
          'Arty Runtime Organization',
        targetOrganizationId,
        targetOrganizationName:
          'Arty Runtime Organization',
        actorOrganizationId:
          targetOrganizationId,
        actorOrganizationName:
          'Arty Runtime Organization',
        role:
          'Compliance Administrator',
        accessPath:
          'DirectMember',
        designation:
          null,
        accessGrantId:
          null,
        token:
          'asset-inventory-runtime-token',

        permissions: [
          P.workspaceView,
          P.inventoryViewOverview,
          P.usersView,
          P.devicesView,
          P.groupsView,
          P.privilegedAccessView,
          P.serviceAccountsView,
          P.softwareView,
          P.changeReviewsView,
          P.sourcesViewHealth,
        ],
      },

      workspaceSessionKey:
        'step240-r9c-runtime-session',
    })

    services.workspace.mockReturnValue({
      scope:
        fullRouteRuntimeScope(),
      access:
        fullRouteRuntimeAccess(),
      stamp:
        'step240-r9d-full-route',
      readScope:
        fullRouteRuntimeScope,
      loading:
        false,
      error:
        null,      refreshVersion:
        0,
      refresh:
        services.refresh,
    })

    services.inventory.mockImplementation(
      async (
        _readScope:
          unknown,
        state:
          ComplianceInventoryQueryState,
      ) =>
        inventoryResult(
          state,
        ),
    )
  },
)

afterEach(
  async () => {
    if (
      root
    ) {
      await act(
        async () => {
          root!.unmount()
        },
      )
    }

    host?.remove()

    root =
      null

    host =
      null
  },
)

describe(
  'Asset Inventory real Chromium list-tab acceptance',
  () => {
    it(
      'renders every list tab without a runtime crash',
      async () => {
        await renderWorkspace()

        for (
          const fixture
          of tabFixtures
        ) {
          if (
            fixture.area !==
            'users'
          ) {
            await clickTab(
              fixture.label,
            )
          }

          await expect.element(
            page.getByRole(
              'heading',
              {
                name:
                  `Asset Inventory — ${fixture.label}`,
                exact:
                  true,
              },
            ),
          ).toBeVisible()

          await vi.waitFor(
            () => {
              expect(
                host
                  ?.textContent,
              ).toContain(
                fixture.rowText,
              )
            },
          )

          await expect.element(
            page.getByRole(
              'button',
              {
                name:
                  'Filters (0)',
                exact:
                  true,
              },
            ),
          ).toBeVisible()

          await vi.waitFor(
            () => {
              const calls =
                services
                  .inventory
                  .mock
                  .calls

              const state =
                calls[
                  calls.length -
                  1
                ][1] as
                  ComplianceInventoryQueryState

              expect(
                state.area,
              ).toBe(
                fixture.area,
              )
            },
          )
        }
      },
    )

    it(
      'opens the filter dropdown and applies a canonical selectable filter',
      async () => {
        await renderWorkspace()

        await expect.element(
          page.getByText(
            'Runtime Inventory User',
            {
              exact:
                true,
            },
          ),
        ).toBeVisible()

        await act(
          async () => {
            await userEvent.click(
              page.getByRole(
                'button',
                {
                  name:
                    'Filters (0)',
                  exact:
                    true,
                },
              ),
            )

            await settleMuiTransitions()
          },
        )

        await expect.element(
          page.getByText(
            'Filter inventory',
            {
              exact:
                true,
            },
          ),
        ).toBeVisible()

        await expect.element(
          page.getByRole(
            'checkbox',
            {
              name:
                'User type: Guest',
              exact:
                true,
            },
          ),
        ).toBeVisible()

        await act(
          async () => {
            await userEvent.click(
              page.getByRole(
                'checkbox',
                {
                  name:
                    'User type: Guest',
                  exact:
                    true,
                },
              ),
            )

            await settleMuiTransitions()
          },
        )

        await vi.waitFor(
          () => {
            const calls =
              services
                .inventory
                .mock
                .calls

            const state =
              calls[
                calls.length -
                1
              ][1] as
                ComplianceInventoryQueryState

            expect(
              state.area,
            ).toBe(
              'users',
            )

            expect(
              state
                .filters
                .userTypes,
            ).toBe(
              'Guest',
            )
          },
        )

        await act(
          async () => {
            await userEvent.keyboard(
              '{Escape}',
            )

            await settleMuiTransitions()
          },
        )

        await vi.waitFor(
          () => {
            expect(
              document.querySelector(
                '[role="presentation"].MuiPopover-root',
              ),
            ).toBeNull()
          },
        )

        await expect.element(
          page.getByRole(
            'button',
            {
              name:
                'Filters (1)',
              exact:
                true,
            },
          ),
        ).toBeVisible()
      },
    )
    it(
      'preserves the approved Asset Inventory chrome and filter geometry across all seven tabs',
      async () => {
        await renderWorkspace()

        expect(
          window.innerWidth,
        ).toBeGreaterThanOrEqual(
          1400,
        )

        for (
          const fixture
          of visualFixtures
        ) {
          await clickTab(
            fixture.label,
          )

          await expect.element(
            page.getByRole(
              'heading',
              {
                name:
                  `Asset Inventory — ${fixture.label}`,
                exact:
                  true,
              },
            ),
          ).toBeVisible()

          await vi.waitFor(
            () => {
              expect(
                services
                  .inventory
                  .mock
                  .calls
                  .length,
              ).toBeGreaterThan(
                0,
              )

              const calls =
                services
                  .inventory
                  .mock
                  .calls

              const state =
                calls[
                  calls.length -
                  1
                ][1] as
                  ComplianceInventoryQueryState

              expect(
                state.area,
              ).toBe(
                fixture.area,
              )
            },
          )

          const tabs =
            Array.from(
              host!.querySelectorAll<HTMLElement>(
                '[role="tab"]',
              ),
            )

          expect(
            tabs,
          ).toHaveLength(
            7,
          )

          const selectedTabs =
            tabs.filter(
              tab =>
                tab.getAttribute(
                  'aria-selected',
                ) ===
                'true',
            )

          expect(
            selectedTabs,
          ).toHaveLength(
            1,
          )

          expect(
            selectedTabs[0]
              ?.textContent
              ?.replace(
                /\s+/g,
                ' ',
              )
              .trim(),
          ).toContain(
            fixture.label,
          )

          const heading =
            page.getByRole(
              'heading',
              {
                name:
                  `Asset Inventory — ${fixture.label}`,
                exact:
                  true,
              },
            ).element()

          const headingRect =
            heading.getBoundingClientRect()

          const firstTabRect =
            tabs[0]!
              .getBoundingClientRect()

          expect(
            firstTabRect.top,
          ).toBeGreaterThan(
            headingRect.bottom,
          )

          const tabContainer =
            tabs[0]!
              .closest<HTMLElement>(
                '.MuiTabs-root',
              )

          expect(
            tabContainer,
          ).not.toBeNull()

          const tabRect =
            tabContainer!
              .getBoundingClientRect()

          expect(
            tabRect.left,
          ).toBeGreaterThanOrEqual(
            0,
          )

          expect(
            tabRect.right,
          ).toBeLessThanOrEqual(
            window.innerWidth +
              1,
          )

          expect(
            host!.textContent,
          ).toContain(
            'Target:',
          )

          expect(
            host!.textContent,
          ).toContain(
            'Scope:',
          )

          expect(
            host!.textContent,
          ).toContain(
            'Source:',
          )

          expect(
            host!.textContent,
          ).toContain(
            'Latest observation:',
          )
          if (
            import.meta.env
              .VITE_ARTY_CAPTURE_ASSET_INVENTORY ===
            '1'
          ) {
            await document.fonts.ready
            await settleMuiTransitions()

            await expect(
              page.getByTestId(
                'asset-inventory-runtime-host',
              ),
            ).toMatchScreenshot(
              `asset-inventory-${fixture.area}`,
            )
          }
          if (
            fixture.area ===
            'overview'
          ) {
            expect(
              host!.querySelector(
                'button[aria-label^="Filters ("]',
              ),
            ).toBeNull()

            await expect.element(
              page.getByLabelText(
                'Asset Inventory key metrics',
              ),
            ).toBeVisible()

            continue
          }

          const filterButton =
            page.getByRole(
              'button',
              {
                name:
                  'Filters (0)',
                exact:
                  true,
              },
            ).element()

          const search =
            host!.querySelector<HTMLInputElement>(
              'input[type="search"], input[placeholder*="Search"]',
            )

          expect(
            search,
          ).not.toBeNull()

          const searchPaper =
            search!
              .closest<HTMLElement>(
                '.MuiPaper-root',
              )

          const filterPaper =
            filterButton
              .closest<HTMLElement>(
                '.MuiPaper-root',
              )

          expect(
            searchPaper,
          ).not.toBeNull()

          expect(
            filterPaper,
          ).toBe(
            searchPaper,
          )

          const searchRect =
            search!
              .getBoundingClientRect()

          const filterRect =
            filterButton
              .getBoundingClientRect()

          const filterBarRect =
            searchPaper!
              .getBoundingClientRect()

          const searchCenter =
            searchRect.top +
            (
              searchRect.height /
              2
            )

          const filterCenter =
            filterRect.top +
            (
              filterRect.height /
              2
            )

          expect(
            Math.abs(
              searchCenter -
              filterCenter,
            ),
          ).toBeLessThanOrEqual(
            16,
          )

          expect(
            filterBarRect.top,
          ).toBeGreaterThan(
            tabRect.bottom,
          )

          expect(
            filterBarRect.width,
          ).toBeGreaterThan(
            window.innerWidth *
              0.8,
          )

          expect(
            filterBarRect.right,
          ).toBeLessThanOrEqual(
            window.innerWidth +
              1,
          )
        }
      },
    )
    it(
      'renders Asset Inventory inside the complete Compliance Operations workspace chrome',
      async () => {
        services.inventory.mockImplementation(
          async (
            _scope,
            state:
              ComplianceInventoryQueryState,
          ) =>
            inventoryResult(
              state,
            ),
        )

        await renderFullRouteWorkspace()

        await expect.element(
          page.getByRole(
            'heading',
            {
              name:
                'Asset Inventory — Users',
              exact:
                true,
            },
          ),
        ).toBeVisible()

        await expect.element(
          page.getByRole(
            'button',
            {
              name:
                'Sources',
              exact:
                true,
            },
          ),
        ).toBeVisible()

        await expect.element(
          page.getByRole(
            'button',
            {
              name:
                'Refresh status',
              exact:
                true,
            },
          ),
        ).toBeVisible()

        await expect.element(
          page.getByRole(
            'button',
            {
              name:
                'Compliance Operations settings',
              exact:
                true,
            },
          ),
        ).toBeVisible()

        const breadcrumb =
          host!.querySelector<HTMLElement>(
            '[aria-label="Breadcrumb"]',
          )

        const tools =
          host!.querySelector<HTMLElement>(
            '[aria-label="Compliance Operations workspace tools"]',
          )

        // STEP240R9D_SHARED_CHROME_WITHOUT_DUPLICATE_WORKSPACE_NAVIGATION
        const workspaceNavigation =
          host!.querySelector<HTMLElement>(
            '[aria-label="Compliance Operations workspace navigation"]',
          )

        expect(
          breadcrumb,
        ).not.toBeNull()

        expect(
          tools,
        ).not.toBeNull()

        expect(
          workspaceNavigation,
        ).toBeNull()

        expect(
          breadcrumb!.textContent,
        ).toContain(
          'Compliance Operations',
        )

        expect(
          breadcrumb!.textContent,
        ).toContain(
          'Asset Inventory',
        )

        expect(
          breadcrumb!.textContent,
        ).toContain(
          'Users',
        )


        await act(
          async () => {
            await userEvent.click(
              page.getByRole(
                'button',
                {
                  name:
                    'Refresh status',
                  exact:
                    true,
                },
              ),
            )
          },
        )

        expect(
          services.refresh,
        ).toHaveBeenCalledTimes(
          1,
        )

        await act(
          async () => {
            await userEvent.click(
              page.getByRole(
                'button',
                {
                  name:
                    'Sources',
                  exact:
                    true,
                },
              ),
            )

            await settleMuiTransitions()
          },
        )

        await expect.element(
          page.getByRole(
            'dialog',
            {
              name:
                'Source operations',
            },
          ),
        ).toBeVisible()

        await act(
          async () => {
            await userEvent.keyboard(
              '{Escape}',
            )

            await settleMuiTransitions()
          },
        )

        if (
          import.meta.env
            .VITE_ARTY_CAPTURE_ASSET_INVENTORY_FULL_ROUTE ===
          '1'
        ) {
          await document.fonts.ready

          await expect(
            page.getByTestId(
              'asset-inventory-full-route-host',
            ),
          ).toMatchScreenshot(
            'asset-inventory-full-route-users',
          )
        }
      },
    )
  },
)

// STEP240R9D_FULL_ROUTE_CHROME_ACCEPTANCE
// STEP240R9C_LOCAL_VISUAL_CAPTURE
// Capture is opt-in and generated only for local visual inspection.
// STEP240R9C_VISUAL_LAYOUT_ACCEPTANCE
// STEP240R9C_ASSET_INVENTORY_REAL_CHROMIUM_ACCEPTANCE