import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  buildWorkManagementTaskWorkspaceParams,
  workManagementTaskDetailPath,
  workManagementTaskWorkspacePath,
} from './workManagementTasks'

describe(
  'canonical Work Management Task workspace API',
  () => {
    it(
      'uses the canonical target Work Management workspace route',
      () => {
        expect(
          workManagementTaskWorkspacePath(
            '11111111-1111-1111-1111-111111111111',
          ),
        ).toBe(
          '/api/organizations/11111111-1111-1111-1111-111111111111/work/workspace/items',
        )
      },
    )

    it(
      'builds stable deep-link detail routes',
      () => {
        expect(
          workManagementTaskDetailPath(
            '11111111-1111-1111-1111-111111111111',
            '22222222-2222-2222-2222-222222222222',
          ),
        ).toBe(
          '/api/organizations/11111111-1111-1111-1111-111111111111/work/workspace/items/22222222-2222-2222-2222-222222222222',
        )
      },
    )

    it(
      'sends My Tasks as server-side assignedToMeOnly authority',
      () => {
        const params =
          buildWorkManagementTaskWorkspaceParams({
            search:
              'rotate',
            statuses:
              ['Backlog'],
            priorities:
              ['High'],
            assignedToMeOnly:
              true,
            assessmentId:
              null,
            includeArchived:
              false,
            page:
              2,
            pageSize:
              25,
            sort:
              'due',
            direction:
              'asc',
          })

        expect(
          params.get(
            'assignedToMeOnly',
          ),
        ).toBe(
          'true',
        )

        expect(
          params.get(
            'statuses',
          ),
        ).toBe(
          'Backlog',
        )

        expect(
          params.get(
            'priorities',
          ),
        ).toBe(
          'High',
        )

        expect(
          params.get(
            'page',
          ),
        ).toBe(
          '2',
        )
      },
    )

    it(
      'does not invent empty optional filters',
      () => {
        const params =
          buildWorkManagementTaskWorkspaceParams({
            search:
              '',
            statuses:
              [],
            priorities:
              [],
            assignedToMeOnly:
              false,
            assessmentId:
              null,
            includeArchived:
              false,
            page:
              1,
            pageSize:
              25,
            sort:
              'reference',
            direction:
              'asc',
          })

        expect(
          params.has(
            'search',
          ),
        ).toBe(
          false,
        )

        expect(
          params.has(
            'assignedToMeOnly',
          ),
        ).toBe(
          false,
        )
      },
    )
  },
)