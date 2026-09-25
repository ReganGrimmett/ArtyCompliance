import {
  describe,
  expect,
  it,
} from 'vitest'

import routerSource from './router.tsx?raw'
import navigationSource from './navigation.ts?raw'
import complianceNavigationSource from '../features/compliance/models/complianceOperationsWorkspaceGuiModel.ts?raw'
import componentRegistrySource from '../features/shared/enterprise/routing/registry/workspaceComponentRegistry.tsx?raw'
import experienceRegistrySource from '../features/shared/enterprise/routing/registry/workspaceExperienceRegistry.ts?raw'
import routeModelSource from '../features/shared/enterprise/models/routing/workspaceRouteModel.ts?raw'
import appLayoutSource from '../components/layout/AppLayout.tsx?raw'

describe(
  'Compliance Operations canonical Task routing',
  () => {
    it(
      'owns Tasks under /compliance/tasks',
      () => {
        expect(
          routerSource,
        ).toContain(
          "path: 'compliance/tasks'",
        )

        expect(
          routerSource,
        ).toContain(
          "path: 'compliance/tasks/:workItemId'",
        )

        expect(
          complianceNavigationSource,
        ).toContain(
          "path: '/compliance/tasks'",
        )

        expect(
          complianceNavigationSource,
        ).toContain(
          'enabled: true',
        )
      },
    )

    it(
      'preserves legacy /tasks links as redirects only',
      () => {
        expect(
          routerSource,
        ).toContain(
          "path: 'tasks'",
        )

        expect(
          routerSource,
        ).toContain(
          'to="/compliance/tasks"',
        )

        expect(
          routerSource,
        ).toContain(
          "path: 'tasks/:workItemId'",
        )

        expect(
          routerSource,
        ).toContain(
          '<LegacyTaskWorkspaceRedirect />',
        )
      },
    )

    it(
      'uses work.view rather than assessment.view for Task authority',
      () => {
        const taskBlock =
          navigationSource.match(
            /label: 'Tasks \/ My Tasks'[\s\S]*?icon: 'task'/,
          )?.[0]

        expect(
          taskBlock,
        ).toBeDefined()

        expect(
          taskBlock,
        ).toContain(
          'artyPermissions.workView',
        )

        expect(
          taskBlock,
        ).not.toContain(
          'artyPermissions.assessmentView',
        )
      },
    )

    it(
      'keeps Tasks out of rendered top-level navigation',
      () => {
        expect(
          appLayoutSource,
        ).toContain(
          "item.path !== '/tasks'",
        )
      },
    )

    it(
      'moves shared enterprise Task registries to the canonical route',
      () => {
        for (
          const source of [
            componentRegistrySource,
            experienceRegistrySource,
            routeModelSource,
          ]
        ) {
          expect(
            source,
          ).toContain(
            '/compliance/tasks',
          )

          expect(
            source,
          ).not.toMatch(
            /route:"\/tasks"|route: '\/tasks'|path:"\/tasks"|path: '\/tasks'/,
          )
        }
      },
    )
  },
)