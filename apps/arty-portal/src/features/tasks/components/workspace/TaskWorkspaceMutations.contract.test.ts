import {
  describe,
  expect,
  it,
} from 'vitest'

import listSource
  from './TasksWorkspaceExperience.tsx?raw'

import detailSource
  from './TaskWorkspaceExperience.tsx?raw'

import mutationSource
  from './TaskWorkspaceMutationDialogs.tsx?raw'

describe(
  'production governed Task mutation GUI',
  () => {
    it(
      'permission gates Create Manage and Assign independently',
      () => {
        expect(
          listSource,
        ).toMatch(
          /artyPermissions\s*\.workCreate/,
        )

        expect(
          detailSource,
        ).toMatch(
          /artyPermissions\s*\.workManage/,
        )

        expect(
          detailSource,
        ).toMatch(
          /artyPermissions\s*\.workAssign/,
        )
      },
    )

    it(
      'uses canonical Work Management mutation APIs',
      () => {
        for (
          const operation of [
            'createWorkManagementTask(',
            'updateWorkManagementTask(',
            'transitionWorkManagementTask(',
            'archiveWorkManagementTask(',
            'restoreWorkManagementTask(',
            'assignWorkManagementTask(',
            'endWorkManagementTaskAssignment(',
          ]
        ) {
          expect(
            mutationSource,
          ).toContain(
            operation,
          )
        }
      },
    )

    it(
      'uses governed server backed selectors',
      () => {
        expect(
          mutationSource,
        ).toContain(
          'listWorkManagementTaskOptions(',
        )

        for (
          const intent of [
            'intent="Create"',
            'intent="Manage"',
            'intent="Assign"',
          ]
        ) {
          expect(
            mutationSource,
          ).toContain(
            intent,
          )
        }

        expect(
          mutationSource,
        ).toContain(
          'kind="assessment"',
        )

        expect(
          mutationSource,
        ).toContain(
          'kind="user"',
        )

        expect(
          mutationSource,
        ).toContain(
          'kind="resource-role"',
        )
      },
    )

    it(
      'does not expose raw identifier entry for governed principals',
      () => {
        expect(
          mutationSource,
        ).not.toContain(
          'User ID',
        )

        expect(
          mutationSource,
        ).not.toContain(
          'Assessment ID',
        )

        expect(
          mutationSource,
        ).not.toContain(
          'Resource Role ID',
        )
      },
    )

    it(
      'sends canonical optimistic concurrency tokens',
      () => {
        expect(
          mutationSource,
        ).toContain(
          'expectedConcurrencyToken:',
        )

        expect(
          mutationSource,
        ).toContain(
          'expectedWorkItemConcurrencyToken:',
        )

        expect(
          mutationSource,
        ).toContain(
          'expectedAssignmentConcurrencyToken:',
        )
      },
    )

    it(
      'implements canonical Task lifecycle transitions only',
      () => {
        for (
          const status of [
            "'Backlog'",
            "'Ready'",
            "'InProgress'",
            "'Blocked'",
            "'Complete'",
            "'Cancelled'",
          ]
        ) {
          expect(
            mutationSource,
          ).toContain(
            status,
          )
        }

        expect(
          mutationSource,
        ).toContain(
          'taskLifecycleTargets(',
        )
      },
    )

    it(
      'refreshes Task detail from canonical authority after mutations',
      () => {
        expect(
          detailSource,
        ).toContain(
          'reloadVersion',
        )

        expect(
          detailSource,
        ).toContain(
          'mutationCompleted',
        )

        expect(
          detailSource,
        ).toContain(
          'getWorkManagementTask(',
        )
      },
    )

    it(
      'hides mutable commands from archived Tasks except restore',
      () => {
        expect(
          detailSource,
        ).toContain(
          '!item.isArchived',
        )

        expect(
          detailSource,
        ).toContain(
          "'Restore Task'",
        )

        expect(
          detailSource,
        ).toContain(
          "'Archive Task'",
        )
      },
    )
  },
)