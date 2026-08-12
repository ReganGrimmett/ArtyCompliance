import {
  afterEach,
  describe,
  expect,
  test,
} from 'vitest'

import {
  apiClient,
  setApiSecurityToken,
} from './client'

describe(
  'API workspace security token',
  () => {
    afterEach(() => {
      setApiSecurityToken(
        null,
      )
    })

    test(
      'sets the active Arty context token',
      () => {
        setApiSecurityToken(
          'workspace-token',
        )

        expect(
          apiClient
            .defaults
            .headers
            .common
            .Authorization,
        ).toBe(
          'Bearer workspace-token',
        )
      },
    )

    test(
      'clears the previous workspace token',
      () => {
        setApiSecurityToken(
          'workspace-token',
        )

        setApiSecurityToken(
          null,
        )

        expect(
          apiClient
            .defaults
            .headers
            .common
            .Authorization,
        ).toBeUndefined()
      },
    )
  },
)
