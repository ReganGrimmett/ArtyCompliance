import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  parseComplianceOperationsInventoryOverview,
} from './complianceOperationsInventory'

function response() {
  return {
    evaluatedAtUtc:
      '2026-09-23T14:00:00Z',
    currentAsOfUtc:
      '2026-09-23T13:58:00Z',
    users: {
      totalUsers: 12,
      guestUsers: 2,
      pendingChangeReviews: 1,
    },
    privilegedUsers: {
      distinctPrivilegedUsers: 3,
      activeAssignments: 4,
      eligibleAssignments: 1,
      groupBasedAssignments: 1,
      pendingChangeReviews: 1,
    },
    devices: {
      totalDevices: 9,
      operatingSystems: [
        {
          operatingSystem: 'Windows',
          deviceCount: 9,
        },
      ],
      pendingChangeReviews: 2,
    },
    groups: {
      totalGroups: 6,
      securityEnabledGroups: 5,
      dynamicGroups: 2,
      roleAssignableGroups: 1,
      privilegedGroups: 1,
      pendingReviewGroups: 1,
    },
    software: {
      totalProducts: 18,
      reviewRequiredProducts: 2,
      unauthorizedProducts: 1,
      pendingChangeReviews: 1,
    },
    serviceAccounts: {
      confirmedServiceAccounts: 4,
      candidateServiceAccounts: 2,
      excludedUsers: 1,
      pendingChangeReviews: 1,
    },
    dashboard: {
      trends: {
        users: {
          currentCount: 12,
          previousPeriodCount: 10,
          absoluteDelta: 2,
          percentageDelta: 20,
          windowDays: 30,
          baselineAtUtc: '2026-08-24T14:00:00Z',
        },
        devices: null,
        groups: null,
        privilegedAccess: null,
        serviceAccounts: null,
        software: null,
      },
      distribution: [
        {
          categoryKey: 'Users',
          displayName: 'Users',
          count: 12,
        },
      ],
      changesLast30Days: [
        {
          dateUtc: '2026-09-23T00:00:00Z',
          changeCount: 2,
        },
      ],
      topSoftware: [
        {
          productId:
            '10000000-0000-0000-0000-000000000001',
          displayName:
            'Microsoft 365 Apps',
          publisher:
            'Microsoft',
          installationCount:
            9,
          deviceCount:
            9,
          governanceStatus:
            'Authorized',
        },
      ],
      recentActivity: [
        {
          changeReviewId:
            '20000000-0000-0000-0000-000000000001',
          friendlyNumber:
            'CR-000001',
          categoryKey:
            'Users',
          changeType:
            'Modified',
          title:
            'User changed',
          status:
            'Pending',
          detectedAtUtc:
            '2026-09-23T13:30:00Z',
        },
      ],
    },
    changeReviews: {},
    scheduledReviews: {},
    sourceHealth: [],
  }
}

describe(
  'Compliance Operations inventory dashboard parser',
  () => {
    it(
      'accepts canonical groups, trends, distribution, software, and activity',
      () => {
        const parsed =
          parseComplianceOperationsInventoryOverview(
            response(),
          )

        expect(
          parsed.groups?.totalGroups,
        ).toBe(
          6,
        )

        expect(
          parsed.dashboard.trends.users
            ?.absoluteDelta,
        ).toBe(
          2,
        )

        expect(
          parsed.dashboard.topSoftware,
        ).toHaveLength(
          1,
        )

        expect(
          parsed.dashboard.recentActivity,
        ).toHaveLength(
          1,
        )
      },
    )

    it(
      'rejects fabricated or malformed negative inventory counts',
      () => {
        const malformed =
          response()

        malformed.dashboard.distribution[0]!.count =
          -1

        expect(
          () =>
            parseComplianceOperationsInventoryOverview(
              malformed,
            ),
        ).toThrow(
          'Compliance Operations inventory overview response is invalid.',
        )
      },
    )
  },
)