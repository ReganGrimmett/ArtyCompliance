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
  'framework navigation permissions',
  () => {
    it(
      'hides Frameworks without framework.view',
      () => {
        const items =
          navigationForPermissions(
            primaryNavigation,
            [
              artyPermissions
                .assessmentView,
            ],
          )

        expect(
          items.some(
            item =>
              item.path ===
              '/frameworks',
          ),
        ).toBe(false)
      },
    )

    it(
      'shows Frameworks with framework.view',
      () => {
        const items =
          navigationForPermissions(
            primaryNavigation,
            [
              artyPermissions
                .assessmentView,
              artyPermissions
                .frameworkView,
            ],
          )

        expect(
          items.some(
            item =>
              item.path ===
              '/frameworks',
          ),
        ).toBe(true)
      },
    )
  },
)