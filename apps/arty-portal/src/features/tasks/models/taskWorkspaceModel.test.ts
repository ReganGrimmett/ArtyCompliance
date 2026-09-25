import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  groupTaskWorkspaceItems,
  parseTaskWorkspaceQuery,
  serializeTaskWorkspaceQuery,
  taskAssigneeLabel,
  toTaskWorkspaceApiQuery,
} from './taskWorkspaceModel'

import type {
  WorkManagementTaskWorkspaceItem,
} from '../../../services/api/workManagementTasks'

function item(
  overrides:
    Partial<
      WorkManagementTaskWorkspaceItem
    > = {},
): WorkManagementTaskWorkspaceItem {
  return {
    workItemId:
      '11111111-1111-1111-1111-111111111111',
    assessmentId:
      null,
    workItemKey:
      'TASK-000001',
    title:
      'Test task',
    description:
      null,
    status:
      'Backlog',
    priority:
      'Normal',
    ownerUserId:
      null,
    ownerResourceRoleDefinitionId:
      null,
    ownerResourceRoleName:
      null,
    startAtUtc:
      null,
    dueAtUtc:
      null,
    isArchived:
      false,
    isAssignedToCurrentUser:
      false,
    activeAssigneeCount:
      0,
    sourceWorkspace:
      'Organization',
    changeReviewId:
      null,
    changeReviewReference:
      null,
    links:
      [],
    createdAtUtc:
      '2026-09-25T12:00:00Z',
    updatedAtUtc:
      null,
    concurrencyToken:
      '22222222-2222-2222-2222-222222222222',
    ...overrides,
  }
}

describe(
  'Task workspace query model',
  () => {
    it(
      'round trips governed filters and My Tasks view',
      () => {
        const source =
          new URLSearchParams({
            search:
              'review',
            statuses:
              'Backlog,Blocked',
            priorities:
              'High',
            view:
              'mine',
            groupBy:
              'status',
            sort:
              'updated',
            direction:
              'desc',
            page:
              '3',
            pageSize:
              '50',
          })

        const parsed =
          parseTaskWorkspaceQuery(
            source,
          )

        const serialized =
          serializeTaskWorkspaceQuery(
            parsed,
          )

        expect(
          serialized.get(
            'view',
          ),
        ).toBe(
          'mine',
        )

        expect(
          serialized.get(
            'statuses',
          ),
        ).toBe(
          'Backlog,Blocked',
        )

        expect(
          serialized.get(
            'page',
          ),
        ).toBe(
          '3',
        )
      },
    )

    it(
      'fails closed to known grouping and sorting values',
      () => {
        const parsed =
          parseTaskWorkspaceQuery(
            new URLSearchParams({
              groupBy:
                'raw-database-column',
              sort:
                'drop-table',
              direction:
                'sideways',
            }),
          )

        expect(
          parsed.groupBy,
        ).toBe(
          'none',
        )

        expect(
          parsed.sort,
        ).toBe(
          'due',
        )

        expect(
          parsed.direction,
        ).toBe(
          'asc',
        )
      },
    )

    it(
      'maps My Tasks to the server-side assignedToMeOnly query',
      () => {
        const parsed =
          parseTaskWorkspaceQuery(
            new URLSearchParams({
              view:
                'mine',
            }),
          )

        expect(
          toTaskWorkspaceApiQuery(
            parsed,
          ).assignedToMeOnly,
        ).toBe(
          true,
        )
      },
    )

    it(
      'groups canonical Task rows without duplicating data',
      () => {
        const groups =
          groupTaskWorkspaceItems(
            [
              item({
                workItemId:
                  '10000000-0000-0000-0000-000000000001',
                status:
                  'Backlog',
              }),
              item({
                workItemId:
                  '10000000-0000-0000-0000-000000000002',
                status:
                  'Blocked',
              }),
              item({
                workItemId:
                  '10000000-0000-0000-0000-000000000003',
                status:
                  'Backlog',
              }),
            ],
            'status',
          )

        expect(
          groups,
        ).toHaveLength(
          2,
        )

        expect(
          groups.reduce(
            (
              count,
              group,
            ) =>
              count +
              group.items.length,
            0,
          ),
        ).toBe(
          3,
        )
      },
    )

    it(
      'renders current-principal assignment without exposing a raw user id',
      () => {
        expect(
          taskAssigneeLabel(
            item({
              isAssignedToCurrentUser:
                true,
              activeAssigneeCount:
                1,
            }),
          ),
        ).toBe(
          'You',
        )
      },
    )
  },
)