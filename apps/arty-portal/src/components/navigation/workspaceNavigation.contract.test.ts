import {
  describe,
  expect,
  it,
} from 'vitest'

import navigation
  from './workspaceNavigation.ts?raw'

describe(
  'canonical Compliance Operations global navigation',
  () => {
    it(
      'routes Tasks and Findings through their canonical Compliance Operations workspaces',
      () => {
        expect(
          navigation,
        ).toMatch(
          /label:\s*"Tasks \/ My Tasks",\s*path:\s*"\/compliance\/tasks"/,
        )

        expect(
          navigation,
        ).toMatch(
          /label:\s*"Findings \/ POA&M",\s*path:\s*"\/compliance\/findings"/,
        )
      },
    )

    it(
      'never emits a duplicated Compliance Operations route prefix',
      () => {
        expect(
          navigation,
        ).not.toContain(
          '/compliance/compliance/',
        )
      },
    )
  },
)
