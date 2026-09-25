import type {
  WorkManagementTaskDirection,
  WorkManagementTaskSort,
  WorkManagementTaskWorkspaceItem,
  WorkManagementTaskWorkspaceQuery,
} from '../../../services/api/workManagementTasks'

export type TaskWorkspaceView =
  | 'all'
  | 'mine'

export type TaskWorkspaceGroupBy =
  | 'none'
  | 'status'
  | 'priority'
  | 'source'
  | 'assignee'

export type TaskWorkspaceQueryState = {
  search: string
  statuses: readonly string[]
  priorities: readonly string[]
  view: TaskWorkspaceView
  assessmentId: string | null
  includeArchived: boolean
  groupBy: TaskWorkspaceGroupBy
  sort: WorkManagementTaskSort
  direction: WorkManagementTaskDirection
  page: number
  pageSize: number
}

export const defaultTaskWorkspaceQuery:
  TaskWorkspaceQueryState = {
    search: '',
    statuses: [],
    priorities: [],
    view: 'all',
    assessmentId: null,
    includeArchived: false,
    groupBy: 'none',
    sort: 'due',
    direction: 'asc',
    page: 1,
    pageSize: 25,
  }

const taskSorts =
  new Set<WorkManagementTaskSort>([
    'due',
    'reference',
    'title',
    'status',
    'priority',
    'updated',
  ])

const taskDirections =
  new Set<WorkManagementTaskDirection>([
    'asc',
    'desc',
  ])

const taskGroups =
  new Set<TaskWorkspaceGroupBy>([
    'none',
    'status',
    'priority',
    'source',
    'assignee',
  ])

const guid =
  /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

function csv(
  value: string | null,
) {
  if (!value) {
    return []
  }

  return Array.from(
    new Set(
      value
        .split(',')
        .map(
          item =>
            item.trim(),
        )
        .filter(
          item =>
            item.length > 0 &&
            item.length <= 50,
        ),
    ),
  ).slice(
    0,
    20,
  )
}

function integer(
  value: string | null,
  fallback: number,
  minimum: number,
  maximum: number,
) {
  const parsed =
    Number.parseInt(
      value ?? '',
      10,
    )

  if (
    !Number.isFinite(parsed) ||
    parsed < minimum ||
    parsed > maximum
  ) {
    return fallback
  }

  return parsed
}

export function parseTaskWorkspaceQuery(
  params: URLSearchParams,
): TaskWorkspaceQueryState {
  const rawView =
    params.get('view')

  const rawGroup =
    params.get('groupBy')

  const rawSort =
    params.get('sort')

  const rawDirection =
    params.get('direction')

  const rawAssessmentId =
    params.get('assessmentId')

  return {
    search:
      (
        params.get('search') ??
        ''
      ).slice(
        0,
        200,
      ),

    statuses:
      csv(
        params.get('statuses'),
      ),

    priorities:
      csv(
        params.get('priorities'),
      ),

    view:
      rawView === 'mine'
        ? 'mine'
        : 'all',

    assessmentId:
      rawAssessmentId &&
      guid.test(
        rawAssessmentId,
      )
        ? rawAssessmentId
        : null,

    includeArchived:
      params.get(
        'includeArchived',
      ) === 'true',

    groupBy:
      rawGroup &&
      taskGroups.has(
        rawGroup as
          TaskWorkspaceGroupBy,
      )
        ? rawGroup as
            TaskWorkspaceGroupBy
        : 'none',

    sort:
      rawSort &&
      taskSorts.has(
        rawSort as
          WorkManagementTaskSort,
      )
        ? rawSort as
            WorkManagementTaskSort
        : 'due',

    direction:
      rawDirection &&
      taskDirections.has(
        rawDirection as
          WorkManagementTaskDirection,
      )
        ? rawDirection as
            WorkManagementTaskDirection
        : 'asc',

    page:
      integer(
        params.get('page'),
        1,
        1,
        100000,
      ),

    pageSize:
      integer(
        params.get('pageSize'),
        25,
        10,
        100,
      ),
  }
}

export function serializeTaskWorkspaceQuery(
  query: TaskWorkspaceQueryState,
) {
  const params =
    new URLSearchParams()

  if (query.search.trim()) {
    params.set(
      'search',
      query.search.trim(),
    )
  }

  if (query.statuses.length > 0) {
    params.set(
      'statuses',
      query.statuses.join(','),
    )
  }

  if (query.priorities.length > 0) {
    params.set(
      'priorities',
      query.priorities.join(','),
    )
  }

  if (query.view === 'mine') {
    params.set(
      'view',
      'mine',
    )
  }

  if (query.assessmentId) {
    params.set(
      'assessmentId',
      query.assessmentId,
    )
  }

  if (query.includeArchived) {
    params.set(
      'includeArchived',
      'true',
    )
  }

  if (query.groupBy !== 'none') {
    params.set(
      'groupBy',
      query.groupBy,
    )
  }

  params.set(
    'sort',
    query.sort,
  )

  params.set(
    'direction',
    query.direction,
  )

  params.set(
    'page',
    String(query.page),
  )

  params.set(
    'pageSize',
    String(query.pageSize),
  )

  return params
}

export function toTaskWorkspaceApiQuery(
  query: TaskWorkspaceQueryState,
): WorkManagementTaskWorkspaceQuery {
  return {
    search:
      query.search,

    statuses:
      query.statuses,

    priorities:
      query.priorities,

    assignedToMeOnly:
      query.view === 'mine',

    assessmentId:
      query.assessmentId,

    includeArchived:
      query.includeArchived,

    page:
      query.page,

    pageSize:
      query.pageSize,

    sort:
      query.sort,

    direction:
      query.direction,
  }
}

function readableToken(
  value: string,
) {
  return value
    .replace(
      /([a-z0-9])([A-Z])/g,
      '$1 $2',
    )
    .replace(
      /[-_]+/g,
      ' ',
    )
    .trim()
    .replace(
      /\b\w/g,
      character =>
        character.toUpperCase(),
    )
}

export function taskStatusLabel(
  value: string,
) {
  return readableToken(
    value,
  )
}

export function taskPriorityLabel(
  value: string,
) {
  return readableToken(
    value,
  )
}

export function taskDateLabel(
  value: string | null,
) {
  if (
    !value ||
    !Number.isFinite(
      Date.parse(
        value,
      ),
    )
  ) {
    return 'Not set'
  }

  return new Intl.DateTimeFormat(
    undefined,
    {
      dateStyle:
        'medium',
    },
  ).format(
    new Date(
      value,
    ),
  )
}

export function taskAssigneeLabel(
  item:
    WorkManagementTaskWorkspaceItem,
) {
  if (
    item.isAssignedToCurrentUser
  ) {
    return item.activeAssigneeCount > 1
      ? `You + ${item.activeAssigneeCount - 1}`
      : 'You'
  }

  if (
    item.ownerResourceRoleName
  ) {
    return item.ownerResourceRoleName
  }

  if (
    item.activeAssigneeCount > 0
  ) {
    return item.activeAssigneeCount === 1
      ? '1 assigned'
      : `${item.activeAssigneeCount} assigned`
  }

  return 'Unassigned'
}

export type TaskWorkspaceGroup =
  Readonly<{
    key: string
    label: string
    items:
      readonly WorkManagementTaskWorkspaceItem[]
  }>

export function groupTaskWorkspaceItems(
  items:
    readonly WorkManagementTaskWorkspaceItem[],
  groupBy:
    TaskWorkspaceGroupBy,
): readonly TaskWorkspaceGroup[] {
  if (groupBy === 'none') {
    return [
      {
        key:
          'all',
        label:
          'Tasks',
        items,
      },
    ]
  }

  const groups =
    new Map<
      string,
      WorkManagementTaskWorkspaceItem[]
    >()

  for (const item of items) {
    const key =
      groupBy === 'status'
        ? item.status
        : groupBy === 'priority'
          ? item.priority
          : groupBy === 'source'
            ? item.sourceWorkspace
            : taskAssigneeLabel(
                item,
              )

    const bucket =
      groups.get(
        key,
      ) ?? []

    bucket.push(
      item,
    )

    groups.set(
      key,
      bucket,
    )
  }

  return Array.from(
    groups.entries(),
  )
    .sort(
      (
        [left],
        [right],
      ) =>
        left.localeCompare(
          right,
          undefined,
          {
            sensitivity:
              'base',
          },
        ),
    )
    .map(
      (
        [
          key,
          groupedItems,
        ],
      ) => ({
        key,
        label:
          groupBy === 'status'
            ? taskStatusLabel(
                key,
              )
            : groupBy ===
                'priority'
              ? taskPriorityLabel(
                  key,
                )
              : key,
        items:
          groupedItems,
      }),
    )
}

export function taskLinkedRoute(
  link: {
    linkType: string
    targetId: string
  },
) {
  switch (link.linkType) {
    case 'Assessment':
      return `/assessments/${link.targetId}`

    case 'Finding':
      return `/findings/${link.targetId}`

    case 'Artifact':
      return `/artifacts/${link.targetId}`

    default:
      return null
  }
}