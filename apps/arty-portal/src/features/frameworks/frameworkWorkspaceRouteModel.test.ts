import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  frameworkWorkspaceTabLabel,
  frameworkWorkspaceTabs,
  frameworkWorkspaceUrl,
  resolveFrameworkWorkspaceTab,
} from './frameworkWorkspaceRouteModel'

describe(
  'Framework workspace route model',
  () => {
    it(
      'defines the canonical Framework workspace tabs',
      () => {
        expect(
          frameworkWorkspaceTabs,
        ).toEqual([
          'overview',
          'hierarchy',
          'relationships',
          'usage',
          'versions',
          'settings',
        ])
      },
    )

    it(
      'fails closed to Overview for an invalid tab',
      () => {
        expect(
          resolveFrameworkWorkspaceTab(
            'domains',
          ),
        ).toBe(
          'overview',
        )
      },
    )

    it(
      'preserves the exact Framework Version and node in a deep link',
      () => {
        expect(
          frameworkWorkspaceUrl(
            'hierarchy',
            'framework-1',
            'version-1',
            'node-1',
          ),
        ).toBe(
          '/frameworks?tab=hierarchy&frameworkId=framework-1&versionId=version-1&nodeId=node-1',
        )
      },
    )

    it(
      'does not create separate navigation objects for Domain Control or Objective',
      () => {
        const url =
          frameworkWorkspaceUrl(
            'hierarchy',
            'framework-1',
          )

        expect(url)
          .toContain(
            '/frameworks?',
          )

        expect(url)
          .not.toContain(
            '/domains',
          )

        expect(url)
          .not.toContain(
            '/controls',
          )

        expect(url)
          .not.toContain(
            '/objectives',
          )
      },
    )

    it(
      'provides enterprise tab labels',
      () => {
        expect(
          frameworkWorkspaceTabs.map(
            frameworkWorkspaceTabLabel,
          ),
        ).toEqual([
          'Overview',
          'Hierarchy',
          'Relationships',
          'Usage',
          'Versions',
          'Settings',
        ])
      },
    )
  },
)