import {
  describe,
  expect,
  it,
} from 'vitest'

import source
  from './workManagementTasks.ts?raw'

describe(
  'canonical Task workspace mutation API',
  () => {
    it(
      'uses the workspace mutation boundary',
      () => {
        expect(
          source,
        ).toContain(
          '/work/workspace',
        )

        for (
          const operation of [
            'createWorkManagementTask',
            'updateWorkManagementTask',
            'transitionWorkManagementTask',
            'archiveWorkManagementTask',
            'restoreWorkManagementTask',
            'assignWorkManagementTask',
            'endWorkManagementTaskAssignment',
          ]
        ) {
          expect(
            source,
          ).toContain(
            operation,
          )
        }
      },
    )

    it(
      'publishes governed selector kinds and mutation intents',
      () => {
        expect(
          source,
        ).toContain(
          "export type WorkManagementTaskOptionKind",
        )

        expect(
          source,
        ).toContain(
          "'User'",
        )

        expect(
          source,
        ).toContain(
          "'ResourceRole'",
        )

        expect(
          source,
        ).toContain(
          "'Assessment'",
        )

        expect(
          source,
        ).toContain(
          "'Create'",
        )

        expect(
          source,
        ).toContain(
          "'Manage'",
        )

        expect(
          source,
        ).toContain(
          "'Assign'",
        )
      },
    )

    it(
      'uses canonical concurrency tokens for mutable actions',
      () => {
        expect(
          source,
        ).toContain(
          'expectedConcurrencyToken',
        )

        expect(
          source,
        ).toContain(
          'expectedWorkItemConcurrencyToken',
        )

        expect(
          source,
        ).toContain(
          'expectedAssignmentConcurrencyToken',
        )
      },
    )

    it(
      'does not publish a Compliance Operations Task entity',
      () => {
        expect(
          source,
        ).not.toContain(
          'ComplianceTask',
        )

        expect(
          source,
        ).not.toContain(
          'compliance-task',
        )
      },
    )
  },
)