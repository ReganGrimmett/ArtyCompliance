import {
  beforeEach,
  describe,
  expect,
  it,
  vi,
} from 'vitest'

import {
  complianceScopeKey,
  type ComplianceAccess,
  type ComplianceRequestScope,
} from '../../features/compliance/security/complianceOperationsAccess'

import {
  complianceOperationsPermissions as P,
} from '../../features/compliance/security/complianceOperationsPermissions'

import {
  defaultComplianceInventoryQueryState,
} from '../../features/compliance/models/complianceOperationsInventoryWorkspaceModel'

const api =
  vi.hoisted(
    () => ({
      get:
        vi.fn(),
    }),
  )

const accessApi =
  vi.hoisted(
    () => ({
      get:
        vi.fn(),
    }),
  )

vi.mock(
  './client',
  () => ({
    apiClient:
      api,
  }),
)

vi.mock(
  './complianceOperationsAccess',
  () => ({
    getComplianceOperationsAccess:
      accessApi.get,
  }),
)

import {
  getComplianceOperationsInventory,
} from './complianceOperationsInventory'

function scope(
  sessionKey =
    'session-1',
): ComplianceRequestScope {
  const targetId =
    '10000000-0000-0000-0000-000000000001'

  return {
    sessionKey,
    target: {
      kind:
        'Organization',
      id:
        targetId,
    },
    targetOrganizationId:
      targetId,
    actorOrganizationId:
      targetId,
    accessPath:
      'DirectMember',
    designation:
      null,
    accessGrantId:
      null,
    permissions: [
      P.workspaceView,
      P.inventoryViewOverview,
      P.usersView,
    ],
  }
}

function access(
  current:
    ComplianceRequestScope,
  permissions:
    readonly string[] = [
      P.workspaceView,
      P.inventoryViewOverview,
      P.usersView,
    ],
): ComplianceAccess {
  return {
    scopeKey:
      complianceScopeKey(
        current,
      )!,
    target:
      current.target,
    targetName:
      'Target',
    actorOrganizationName:
      'Target',
    userId:
      '20000000-0000-0000-0000-000000000001',
    evaluatedAtUtc:
      '2026-09-19T12:00:00Z',
    grantedPermissions:
      permissions as
        ComplianceAccess['grantedPermissions'],
    permissionRequirements: {
      [P.workspaceView]: [
        P.workspaceView,
      ],
      [P.inventoryViewOverview]: [
        P.inventoryViewOverview,
        P.workspaceView,
      ],
      [P.usersView]: [
        P.usersView,
        P.workspaceView,
      ],
    } as unknown as
      ComplianceAccess['permissionRequirements'],
  }
}

function overviewResponse() {
  const trend = {
    currentCount:
      10,
    previousPeriodCount:
      8,
    absoluteDelta:
      2,
    percentageDelta:
      25,
    windowDays:
      30,
    baselineAtUtc:
      '2026-08-20T12:00:00Z',
  }

  return {
    evaluatedAtUtc:
      '2026-09-19T12:00:00Z',
    currentAsOfUtc:
      '2026-09-19T11:59:00Z',
    users: {
      totalUsers:
        10,
      guestUsers:
        2,
      pendingChangeReviews:
        1,
    },
    privilegedUsers: {
      distinctPrivilegedUsers:
        3,
      activeAssignments:
        3,
      eligibleAssignments:
        1,
      groupBasedAssignments:
        1,
      pendingChangeReviews:
        1,
    },
    devices: {
      totalDevices:
        8,
      operatingSystems: [
        {
          operatingSystem:
            'Windows',
          deviceCount:
            8,
        },
      ],
      pendingChangeReviews:
        2,
    },
    groups: {
      totalGroups:
        5,
      securityEnabledGroups:
        4,
      dynamicGroups:
        2,
      roleAssignableGroups:
        1,
      privilegedGroups:
        1,
      pendingReviewGroups:
        1,
    },
    software: {
      totalProducts:
        20,
      reviewRequiredProducts:
        2,
      unauthorizedProducts:
        1,
      pendingChangeReviews:
        1,
    },
    serviceAccounts: {
      confirmedServiceAccounts:
        4,
      candidateServiceAccounts:
        2,
      excludedUsers:
        1,
      pendingChangeReviews:
        1,
    },
    dashboard: {
      trends: {
        users:
          trend,
        devices:
          {
            ...trend,
            currentCount:
              8,
          },
        groups:
          {
            ...trend,
            currentCount:
              5,
          },
        privilegedAccess:
          {
            ...trend,
            currentCount:
              3,
          },
        serviceAccounts:
          {
            ...trend,
            currentCount:
              4,
          },
        software:
          {
            ...trend,
            currentCount:
              20,
          },
      },
      distribution: [
        {
          categoryKey:
            'Users',
          displayName:
            'Users',
          count:
            10,
        },
        {
          categoryKey:
            'Devices',
          displayName:
            'Devices',
          count:
            8,
        },
        {
          categoryKey:
            'Groups',
          displayName:
            'Groups',
          count:
            5,
        },
      ],
      changesLast30Days: [
        {
          dateUtc:
            '2026-09-18T00:00:00Z',
          changeCount:
            2,
        },
        {
          dateUtc:
            '2026-09-19T00:00:00Z',
          changeCount:
            3,
        },
      ],
      topSoftware: [
        {
          productId:
            '30000000-0000-0000-0000-000000000020',
          displayName:
            'Microsoft 365 Apps',
          publisher:
            'Microsoft',
          installationCount:
            8,
          deviceCount:
            8,
          governanceStatus:
            'Authorized',
        },
      ],
      recentActivity: [
        {
          changeReviewId:
            '30000000-0000-0000-0000-000000000021',
          friendlyNumber:
            'CR-000021',
          categoryKey:
            'Users',
          changeType:
            'Modified',
          title:
            'User attributes changed',
          status:
            'Pending',
          detectedAtUtc:
            '2026-09-19T11:30:00Z',
        },
      ],
    },
    changeReviews:
      {},
    scheduledReviews:
      {},
    sourceHealth:
      [],
  }
}
function listResponse() {
  return {
    summary: {
      totalUsers:
        1,
    },
    items: [
      {
        id:
          '30000000-0000-0000-0000-000000000001',
        displayName:
          'Alex Example',
      },
    ],
    page:
      1,
    pageSize:
      25,
    totalCount:
      1,
    sort:
      'name',
    direction:
      'asc',
  }
}

beforeEach(
  () => {
    vi.resetAllMocks()
  },
)

describe(
  'Compliance Operations Asset Inventory API publication boundary',
  () => {
    it(
      'authorizes first and sends canonical users query state to the exact target route',
      async () => {
        const live =
          scope()

        accessApi
          .get
          .mockResolvedValue(
            access(
              live,
            ),
          )

        api.get.mockResolvedValue({
          data:
            listResponse(),
        })

        const state = {
          ...defaultComplianceInventoryQueryState(
            'users',
          ),
          search:
            'alex',
          pendingReviewOnly:
            true,
        }

        const result =
          await getComplianceOperationsInventory(
            () =>
              live,
            state,
          )

        expect(
          result.kind,
        ).toBe(
          'list',
        )

        expect(
          accessApi.get,
        ).toHaveBeenCalledTimes(
          1,
        )

        const requestedUrl =
          api.get.mock.calls[0]?.[0] as
            string

        expect(
          requestedUrl,
        ).toContain(
          `/api/compliance-operations/targets/Organization/${live.target.id}/inventory/users?`,
        )

        expect(
          requestedUrl,
        ).toContain(
          'search=alex',
        )

        expect(
          requestedUrl,
        ).toContain(
          'pendingReviewOnly=true',
        )
      },
    )

    it(
      'loads inventory overview from the canonical overview route without list query parameters',
      async () => {
        const live =
          scope()

        accessApi
          .get
          .mockResolvedValue(
            access(
              live,
            ),
          )

        api.get.mockResolvedValue({
          data:
            overviewResponse(),
        })

        const result =
          await getComplianceOperationsInventory(
            () =>
              live,
            defaultComplianceInventoryQueryState(
              'overview',
            ),
          )

        expect(
          result.kind,
        ).toBe(
          'overview',
        )

        expect(
          api.get,
        ).toHaveBeenCalledWith(
          `/api/compliance-operations/targets/Organization/${live.target.id}/inventory/overview`,
          {
            signal:
              undefined,
          },
        )
      },
    )

    it(
      'does not issue tenant inventory reads when the requested area permission is absent',
      async () => {
        const live =
          scope()

        accessApi
          .get
          .mockResolvedValue(
            access(
              live,
              [
                P.workspaceView,
                P.inventoryViewOverview,
              ],
            ),
          )

        await expect(
          getComplianceOperationsInventory(
            () =>
              live,
            defaultComplianceInventoryQueryState(
              'users',
            ),
          ),
        ).rejects.toThrow(
          'Users inventory permission',
        )

        expect(
          api.get,
        ).not.toHaveBeenCalled()
      },
    )

    it(
      'rejects a response that returns after the Arty workspace session changes',
      async () => {
        let live =
          scope()

        const issued =
          live

        accessApi
          .get
          .mockResolvedValue(
            access(
              issued,
            ),
          )

        api.get.mockImplementation(
          async () => {
            live =
              scope(
                'session-2',
              )

            return {
              data:
                listResponse(),
            }
          },
        )

        await expect(
          getComplianceOperationsInventory(
            () =>
              live,
            defaultComplianceInventoryQueryState(
              'users',
            ),
          ),
        ).rejects.toThrow(
          'workspace changed',
        )
      },
    )

    it(
      'rejects malformed list responses instead of publishing partial inventory data',
      async () => {
        const live =
          scope()

        accessApi
          .get
          .mockResolvedValue(
            access(
              live,
            ),
          )

        api.get.mockResolvedValue({
          data: {
            ...listResponse(),
            totalCount:
              -1,
          },
        })

        await expect(
          getComplianceOperationsInventory(
            () =>
              live,
            defaultComplianceInventoryQueryState(
              'users',
            ),
          ),
        ).rejects.toThrow(
          'list response is invalid',
        )
      },
    )
  },
)
