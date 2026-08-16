import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  navigationForPermissions,
  primaryNavigation,
} from './navigation'

import {
  artyPermissions,
} from '../auth/permissions'

describe(
  'applicability navigation permissions',
  () => {
    it(
      'hides Applicability without applicability.view',
      () => {
        const visible =
          navigationForPermissions(
            primaryNavigation,
            [
              artyPermissions
                .artifactView,
            ],
          )

        expect(
          visible.some(
            item =>
              item.path ===
              '/applicability',
          ),
        ).toBe(false)
      },
    )

    it(
      'shows Applicability with applicability.view',
      () => {
        const visible =
          navigationForPermissions(
            primaryNavigation,
            [
              artyPermissions
                .applicabilityView,
            ],
          )

        expect(
          visible.some(
            item =>
              item.path ===
              '/applicability',
          ),
        ).toBe(true)
      },
    )
  },
)