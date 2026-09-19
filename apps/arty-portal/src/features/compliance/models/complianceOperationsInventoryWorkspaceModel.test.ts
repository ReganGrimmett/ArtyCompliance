import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  complianceOperationsPermissions as P,
} from '../security/complianceOperationsPermissions'

import {
  buildComplianceInventoryApiQuery,
  complianceInventoryAreaDefinitions,
  complianceInventoryAreaVisible,
  defaultComplianceInventoryQueryState,
  parseComplianceInventoryQueryState,
  serializeComplianceInventoryQueryState,
} from './complianceOperationsInventoryWorkspaceModel'

describe(
  'Compliance Operations Asset Inventory workspace model',
  () => {
    it(
      'defines one permission-aware view for every canonical inventory area',
      () => {
        expect(
          complianceInventoryAreaDefinitions.map(
            value =>
              value.key,
          ),
        ).toEqual([
          'overview',
          'users',
          'devices',
          'groups',
          'privileged-access',
          'service-accounts',
          'software',
        ])

        expect(
          complianceInventoryAreaDefinitions.map(
            value =>
              value.permission,
          ),
        ).toEqual([
          P.inventoryViewOverview,
          P.usersView,
          P.devicesView,
          P.groupsView,
          P.privilegedAccessView,
          P.serviceAccountsView,
          P.softwareView,
        ])
      },
    )

    it(
      'normalizes invalid URL state without trusting arbitrary sorts or pagination',
      () => {
        const state =
          parseComplianceInventoryQueryState(
            new URLSearchParams(
              'area=devices&page=-9&pageSize=999&sort=drop-table&direction=sideways',
            ),
          )

        expect(
          state,
        ).toMatchObject({
          area:
            'devices',
          page:
            1,
          pageSize:
            25,
          sort:
            'name',
          direction:
            'asc',
        })
      },
    )

    it(
      'round-trips canonical server query state and preserves supported area filters',
      () => {
        const state = {
          ...defaultComplianceInventoryQueryState(
            'users',
          ),
          search:
            'alex',
          page:
            3,
          pageSize:
            50,
          sort:
            'lastsignin',
          direction:
            'desc' as const,
          pendingReviewOnly:
            true,
          focusOnly:
            true,
          filters: {
            statuses:
              'Active,Disabled',
            userTypes:
              'Member,Guest',
            ignored:
              'never-send',
          },
        }

        const url =
          serializeComplianceInventoryQueryState(
            state,
          )

        expect(
          url.get(
            'area',
          ),
        ).toBe(
          'users',
        )

        const query =
          buildComplianceInventoryApiQuery(
            state,
          )

        expect(
          query.get(
            'statuses',
          ),
        ).toBe(
          'Active,Disabled',
        )

        expect(
          query.get(
            'userTypes',
          ),
        ).toBe(
          'Member,Guest',
        )

        expect(
          query.get(
            'inactiveOnly',
          ),
        ).toBe(
          'true',
        )

        expect(
          query.has(
            'ignored',
          ),
        ).toBe(
          false,
        )
      },
    )

    it(
      'fails closed for inventory areas that are not in the current permission set',
      () => {
        expect(
          complianceInventoryAreaVisible(
            [
              P.usersView,
            ],
            'users',
          ),
        ).toBe(
          true,
        )

        expect(
          complianceInventoryAreaVisible(
            [
              P.usersView,
            ],
            'software',
          ),
        ).toBe(
          false,
        )
      },
    )
  },
)
