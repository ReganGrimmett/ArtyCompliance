import {
  describe,
  expect,
  test,
} from 'vitest'

import {
  navigationForPermissions,
  primaryNavigation,
  settingsNavigation,
} from './navigation'

import {
  artyPermissions,
} from '../auth/permissions'

describe(
  'workspace navigation policy',
  () => {
    test(
      'dashboard remains available to every valid workspace context',
      () => {
        expect(
          navigationForPermissions(
            primaryNavigation,
            [],
          ).map(
            item => item.path,
          ),
        ).toEqual([
          '/dashboard',
        ])
      },
    )

    test(
      'module navigation follows effective permissions',
      () => {
        expect(
          navigationForPermissions(
            primaryNavigation,
            [
              artyPermissions
                .assessmentView,
              artyPermissions
                .reportView,
            ],
          ).map(
            item => item.path,
          ),
        ).toEqual([
          '/dashboard',
          '/assessments',
          '/findings',
          '/poam',
          '/ssp',
          '/reports',
        ])
      },
    )

    test(
      'organization settings require organization management permission',
      () => {
        expect(
          navigationForPermissions(
            settingsNavigation,
            [
              artyPermissions
                .organizationView,
            ],
          ),
        ).toHaveLength(0)

        expect(
          navigationForPermissions(
            settingsNavigation,
            [
              artyPermissions
                .organizationManage,
            ],
          ).map(
            item => item.path,
          ),
        ).toEqual([
          '/settings',
        ])
      },
    )
  },
)