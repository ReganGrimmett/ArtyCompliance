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
} from 'vitest/browser'

import {
  act,
} from 'react'

import {
  createRoot,
  type Root,
} from 'react-dom/client'

import {
  createTheme,
  ThemeProvider,
} from '@mui/material'

import {
  MemoryRouter,
} from 'react-router-dom'

globalThis.IS_REACT_ACT_ENVIRONMENT =
  true

import {
  complianceOperationsPermissions as P,
} from '../../src/features/compliance/security/complianceOperationsPermissions'

import ComplianceOperationsInventoryWorkspacePage
  from '../../src/features/compliance/components/workspace/ComplianceOperationsInventoryWorkspacePage'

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
  'b3b012b0-2d69-4093-8862-cce1cd6744c2'

/*
 * STEP240OBR33CR3GR4R1_DIRECT_MEMBER_AUTHORITY
 *
 * A DirectMember workspace is valid only when actor and target are the
 * same organization. Provider/client cross-organization access must use
 * ProviderDelegated with a canonical access grant instead.
 */
const actorOrganizationId =
  targetOrganizationId

const directAssignment = {
  assignmentId:
    'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa1',
  complianceUserId:
    'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb1',
  canonicalUserAvailable:
    true,
  userDisplayName:
    'Direct Privileged User',
  userPrincipalName:
    'direct.privileged@example.test',
  roleStableKey:
    'entra.role.custom-directory-role',
  roleDisplayName:
    'Custom Directory Role',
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
    '2026-09-24T18:00:00Z',
  expirationUtc:
    null,
  lastObservedAtUtc:
    '2026-09-24T22:00:00Z',
  pendingReviewCount:
    0,
}

const groupAssignment = {
  assignmentId:
    'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa2',
  complianceUserId:
    'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb2',
  canonicalUserAvailable:
    true,
  userDisplayName:
    'Group Privileged User',
  userPrincipalName:
    'group.privileged@example.test',
  roleStableKey:
    'entra.role.authentication-administrator',
  roleDisplayName:
    'Authentication Administrator',
  assignmentState:
    'Active',
  assignmentPath:
    'GroupBased',
  groupDetailsVisible:
    true,
  complianceGroupId:
    'cccccccc-cccc-cccc-cccc-ccccccccccc1',
  groupDisplayName:
    'Privileged Operators',
  scopeType:
    'Tenant',
  scopeObjectId:
    '/',
  scopeDisplayName:
    'Tenant',
  isPimAssignment:
    false,
  assignmentDateUtc:
    '2026-09-24T18:05:00Z',
  expirationUtc:
    null,
  lastObservedAtUtc:
    '2026-09-24T22:00:00Z',
  pendingReviewCount:
    0,
}

const refreshedAssignment = {
  assignmentId:
    'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa3',
  complianceUserId:
    'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb3',
  canonicalUserAvailable:
    true,
  userDisplayName:
    'New Privileged User',
  userPrincipalName:
    'new.privileged@example.test',
  roleStableKey:
    'entra.role.directory-readers',
  roleDisplayName:
    'Directory Readers',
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
    '2026-09-24T18:10:00Z',
  expirationUtc:
    null,
  lastObservedAtUtc:
    '2026-09-24T22:05:00Z',
  pendingReviewCount:
    0,
}

function inventoryResult(
  items:
    readonly Record<string, unknown>[],
  totalAssignments:
    number,
) {
  return {
    kind:
      'list' as const,
    data: {
      summary: {
        distinctPrivilegedUsers:
          totalAssignments === 27
            ? 9
            : Math.max(
                1,
                items.length,
              ),
        totalAssignments,
        activeAssignments:
          totalAssignments,
        eligibleAssignments:
          0,
        directAssignments:
          totalAssignments === 27
            ? 16
            : items.filter(
                item =>
                  item.assignmentPath ===
                  'Direct',
              ).length,
        groupBasedAssignments:
          totalAssignments === 27
            ? 11
            : items.filter(
                item =>
                  item.assignmentPath ===
                  'GroupBased',
              ).length,
        pimAssignments:
          0,
        pendingReviewAssignments:
          0,
      },
      items,
      page:
        1,
      pageSize:
        25,
      totalCount:
        totalAssignments,
      sort:
        'role',
      direction:
        'asc',
    },
  }
}

const theme =
  createTheme()

let root:
  Root | null =
  null

let host:
  HTMLDivElement | null =
  null

let workspaceRefreshVersion =
  0

function workspaceElement() {
  return (
    <ThemeProvider
      theme={theme}
    >
      <MemoryRouter
        initialEntries={[
          '/compliance/inventory?area=privileged-access&page=1&pageSize=25&sort=role&direction=asc',
        ]}
      >
        <ComplianceOperationsInventoryWorkspacePage />
      </MemoryRouter>
    </ThemeProvider>
  )
}

async function renderWorkspace() {
  host =
    document.createElement(
      'div',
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

async function publishWorkspaceRefresh() {
  workspaceRefreshVersion +=
    1

  await act(
    async () => {
      root!.render(
        workspaceElement(),
      )

      await Promise.resolve()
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
          'Arty Test Organization',
        targetOrganizationId,
        targetOrganizationName:
          'Arty Test Organization',
        actorOrganizationId,
        actorOrganizationName:
          'Arty Test Organization',
        role:
          'Compliance Administrator',
        accessPath:
          'DirectMember',
        designation:
          null,
        accessGrantId:
          null,
        token:
          'browser-test-token',
        permissions: [
          P.workspaceView,
          P.privilegedAccessView,
          P.groupsView,
        ],
      },
      workspaceSessionKey:
        'step240-r33-r4-session',
    })

    workspaceRefreshVersion =
      0

    services.workspace.mockImplementation(
      () => ({
        refreshVersion:
          workspaceRefreshVersion,
        refresh:
          services.refresh,
      }),
    )
  },
)

afterEach(
  async () => {
    if (root) {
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
  'Compliance Operations Privileged Access live rendering',
  () => {
    it(
      'renders all Entra role types without a Global Administrator allowlist and preserves group provenance',
      async () => {
        services.inventory.mockResolvedValue(
          inventoryResult(
            [
              directAssignment,
              groupAssignment,
            ],
            27,
          ),
        )

        await renderWorkspace()

        await expect.element(
          page.getByText(
            'Custom Directory Role',
          ),
        ).toBeVisible()

        await expect.element(
          page.getByText(
            'Authentication Administrator',
          ),
        ).toBeVisible()

        await expect.element(
          page.getByText(
            'Direct',
            {
              exact:
                true,
            },
          ),
        ).toBeVisible()

        await expect.element(
          // STEP240R9E_PRIVILEGED_PRESENTATION_PARITY
          page.getByText(
            'Group',
            {
              exact:
                true,
            },
          ),
        ).toBeVisible()

        await expect.element(
          page.getByText(
            'Privileged Operators',
            {
              exact:
                true,
            },
          ),
        ).toBeVisible()

        await expect.element(
          // STEP240R9E_PRIVILEGED_SUMMARY_PRESENTATION_PARITY
          page.getByText(
            '27 assignments \u00B7 0 pending review',
            {
              exact:
                true,
            },
          ),
        ).toBeVisible()

        await vi.waitFor(
          () => {
            expect(
              services.inventory,
            ).toHaveBeenCalled()

            const state =
              services.inventory
                .mock
                .calls[
                  services.inventory
                    .mock
                    .calls
                    .length -
                  1
                ][1]

            expect(
              state.area,
            ).toBe(
              'privileged-access',
            )

            expect(
              state.sort,
            ).toBe(
              'role',
            )
          },
        )
      },
    )

    it(
      'Refresh re-reads persisted privileged inventory and publishes newly returned assignments',
      async () => {
        services.inventory
          .mockResolvedValueOnce(
            inventoryResult(
              [
                directAssignment,
                groupAssignment,
              ],
              26,
            ),
          )
          .mockResolvedValue(
            inventoryResult(
              [
                directAssignment,
                groupAssignment,
                refreshedAssignment,
              ],
              27,
            ),
          )

        await renderWorkspace()

        await expect.element(
          page.getByText(
            'Custom Directory Role',
          ),
        ).toBeVisible()

        const callsBeforeRefresh =
          services.inventory
            .mock
            .calls
            .length

        await publishWorkspaceRefresh()

        await vi.waitFor(
          () => {
            expect(
              services.inventory
                .mock
                .calls
                .length,
            ).toBeGreaterThan(
              callsBeforeRefresh,
            )
          },
        )

        await expect.element(
          page.getByText(
            'Directory Readers',
            {
              exact:
                true,
            },
          ),
        ).toBeVisible()

        await expect.element(
          page.getByText(
            'New Privileged User',
            {
              exact:
                true,
            },
          ),
        ).toBeVisible()

        expect(
          workspaceRefreshVersion,
        ).toBe(
          1,
        )
      },
    )
  },
)