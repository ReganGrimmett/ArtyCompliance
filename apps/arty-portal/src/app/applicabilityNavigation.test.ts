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
      'does not expose Applicability as navigation when it is not a workspace domain',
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
        ).toBe(false)
      },
    )
  },
)

