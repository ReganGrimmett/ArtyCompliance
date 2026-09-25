import {
  describe,
  expect,
  it,
} from 'vitest'

import listSource from './TasksWorkspaceExperience.tsx?raw'
import detailSource from './TaskWorkspaceExperience.tsx?raw'
import modelSource from '../../models/taskWorkspaceModel.ts?raw'

describe(
  'production Tasks / My Tasks workspace',
  () => {
    it(
      'does not use preview Task data',
      () => {
        expect(
          listSource,
        ).not.toContain(
          'taskWorkspacePreview',
        )

        expect(
          detailSource,
        ).not.toContain(
          'taskWorkspacePreview',
        )

        expect(
          modelSource,
        ).not.toContain(
          'task-001',
        )
      },
    )

    it(
      'loads canonical Work Management Tasks for the active target',
      () => {
        expect(
          listSource,
        ).toMatch(
          /runtime\.scope\s*\.targetOrganizationId/,
        )

        expect(
          listSource,
        ).toContain(
          'listWorkManagementTasks(',
        )

        expect(
          listSource,
        ).toMatch(
          /artyPermissions\s*\.workView/,
        )
      },
    )

    it(
      'exposes Tasks and My Tasks as views over one canonical model',
      () => {
        expect(
          listSource,
        ).toContain(
          'value="all"',
        )

        expect(
          listSource,
        ).toContain(
          'value="mine"',
        )

        expect(
          modelSource,
        ).toContain(
          "assignedToMeOnly:",
        )
      },
    )

    it(
      'supports search filters grouping sorting and pagination',
      () => {
        for (
          const marker of [
            'Search Tasks',
            'Status',
            'Priority',
            'Group by',
            'Sort',
            '<Pagination',
          ]
        ) {
          expect(
            listSource,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'surfaces canonical relationships and audit history in Task detail',
      () => {
        expect(
          detailSource,
        ).toContain(
          'Linked objects',
        )

        expect(
          detailSource,
        ).toContain(
          'Change Review',
        )

        expect(
          detailSource,
        ).toContain(
          'Assignments',
        )

        expect(
          detailSource,
        ).toContain(
          'Audit history',
        )
      },
    )
  },
)