import {
  describe,
  expect,
  test,
} from 'vitest'

import {
  artyPermissions,
  hasAllPermissions,
  hasAnyPermission,
  hasPermission,
} from './permissions'

describe(
  'portal permission evaluation',
  () => {
    test(
      'matches canonical permission exactly',
      () => {
        expect(
          hasPermission(
            [
              artyPermissions
                .assessmentView,
            ],
            artyPermissions
              .assessmentView,
          ),
        ).toBe(true)

        expect(
          hasPermission(
            [
              artyPermissions
                .assessmentView,
            ],
            artyPermissions
              .assessmentManage,
          ),
        ).toBe(false)
      },
    )

    test(
      'fails closed when permission collection is absent',
      () => {
        expect(
          hasPermission(
            null,
            artyPermissions
              .artifactView,
          ),
        ).toBe(false)

        expect(
          hasPermission(
            undefined,
            artyPermissions
              .artifactView,
          ),
        ).toBe(false)
      },
    )

    test(
      'fails closed for blank required permission',
      () => {
        expect(
          hasPermission(
            [
              artyPermissions
                .organizationManage,
            ],
            '',
          ),
        ).toBe(false)
      },
    )

    test(
      'supports explicit any and all evaluation',
      () => {
        const permissions = [
          artyPermissions
            .assessmentView,
          artyPermissions
            .artifactView,
        ]

        expect(
          hasAnyPermission(
            permissions,
            [
              artyPermissions
                .reportView,
              artyPermissions
                .artifactView,
            ],
          ),
        ).toBe(true)

        expect(
          hasAllPermissions(
            permissions,
            [
              artyPermissions
                .assessmentView,
              artyPermissions
                .artifactView,
            ],
          ),
        ).toBe(true)

        expect(
          hasAllPermissions(
            permissions,
            [
              artyPermissions
                .assessmentView,
              artyPermissions
                .reportView,
            ],
          ),
        ).toBe(false)
      },
    )
  },
)