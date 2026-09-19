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

const api =
  vi.hoisted(
    () => ({
      get:
        vi.fn<
          (
            url: string,
            config?: {
              signal?: AbortSignal
            },
          ) =>
            Promise<{
              data: unknown
            }>
        >(),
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
  getComplianceOperationsOverview,
} from './complianceOperationsOverview'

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
    ],
  }
}

function access(
  value:
    ComplianceRequestScope,
  includeOverview =
    true,
): ComplianceAccess {
  const grantedPermissions =
    includeOverview
      ? [
          P.workspaceView,
          P.inventoryViewOverview,
        ]
      : [
          P.workspaceView,
        ]

  return {
    scopeKey:
      complianceScopeKey(
        value,
      )!,
    target:
      value.target,
    targetName:
      'Target',
    actorOrganizationName:
      'Target',
    userId:
      '20000000-0000-0000-0000-000000000001',
    evaluatedAtUtc:
      '2026-09-19T12:00:00Z',
    grantedPermissions:
      grantedPermissions as
        ComplianceAccess['grantedPermissions'],
    permissionRequirements: {
      [P.workspaceView]: [
        P.workspaceView,
      ],
      [P.inventoryViewOverview]: [
        P.inventoryViewOverview,
        P.workspaceView,
      ],
    } as unknown as
      ComplianceAccess['permissionRequirements'],
  }
}

function response() {
  return {
    evaluatedAtUtc:
      '2026-09-19T12:00:00Z',
    currentAsOfUtc:
      '2026-09-19T11:55:00Z',
    assets: {
      totalUsers:
        20,
      distinctPrivilegedUsers:
        4,
      totalDevices:
        12,
      operatingSystems: [
        {
          operatingSystem:
            'Windows',
          deviceCount:
            12,
        },
      ],
      totalSoftwareProducts:
        30,
      confirmedServiceAccounts:
        3,
      candidateServiceAccounts:
        2,
    },
    inventory: {},
    changeReviewAlert: {
      pendingCount:
        3,
      oldestPendingAtUtc:
        '2026-09-18T12:00:00Z',
      categories: [
        {
          categoryKey:
            'Users',
          pendingCount:
            3,
        },
      ],
      canApprove:
        true,
      canDecline:
        true,
      canBulkApprove:
        false,
    },
    findings: {
      activeCount:
        5,
      closedCount:
        2,
      automatedActiveCount:
        3,
      assignedActiveCount:
        4,
    },
    poam: {
      activePlanCount:
        2,
      activeItemCount:
        4,
      overdueItemCount:
        1,
      closedItemCount:
        3,
      nextTargetCompletionAtUtc:
        '2026-10-01T00:00:00Z',
    },
    vulnerability: {
      isAvailable:
        false,
      state:
        'Deferred',
      message:
        'Canonical vulnerability ingestion is not available.',
    },
    capabilities: {
      canViewFindings:
        true,
      canViewPoam:
        true,
      canViewVulnerability:
        true,
      canApproveChanges:
        true,
      canDeclineChanges:
        true,
      canBulkApproveChanges:
        false,
    },
  }
}

beforeEach(
  () => {
    vi.resetAllMocks()
  },
)

describe(
  'Compliance Operations overview API publication boundary',
  () => {
    it(
      'authorizes first and requests the exact logical target overview',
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
            response(),
        })

        const result =
          await getComplianceOperationsOverview(
            () =>
              live,
          )

        expect(
          result.assets.totalUsers,
        ).toBe(
          20,
        )

        expect(
          accessApi.get,
        ).toHaveBeenCalledTimes(
          1,
        )

        expect(
          api.get,
        ).toHaveBeenCalledWith(
          `/api/compliance-operations/targets/Organization/${live.target.id}/overview`,
          {
            signal:
              undefined,
          },
        )
      },
    )

    it(
      'does not request overview data without inventory overview authority',
      async () => {
        const live =
          scope()

        accessApi
          .get
          .mockResolvedValue(
            access(
              live,
              false,
            ),
          )

        await expect(
          getComplianceOperationsOverview(
            () =>
              live,
          ),
        ).rejects.toThrow(
          'overview permission',
        )

        expect(
          api.get,
        ).not.toHaveBeenCalled()
      },
    )

    it(
      'discards an overview response after the workspace session changes',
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
                response(),
            }
          },
        )

        await expect(
          getComplianceOperationsOverview(
            () =>
              live,
          ),
        ).rejects.toThrow(
          'workspace changed',
        )
      },
    )

    it(
      'rejects malformed overview responses instead of publishing partial data',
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
            ...response(),
            assets: {
              totalUsers:
                -1,
            },
          },
        })

        await expect(
          getComplianceOperationsOverview(
            () =>
              live,
          ),
        ).rejects.toThrow(
          'response is invalid',
        )
      },
    )
  },
)