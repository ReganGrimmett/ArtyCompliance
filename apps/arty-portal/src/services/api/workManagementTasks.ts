import {
  apiClient,
} from './client'

export type WorkManagementTaskSort =
  | 'due'
  | 'reference'
  | 'title'
  | 'status'
  | 'priority'
  | 'updated'

export type WorkManagementTaskDirection =
  | 'asc'
  | 'desc'

export type WorkManagementTaskWorkspaceQuery = {
  search: string
  statuses: readonly string[]
  priorities: readonly string[]
  assignedToMeOnly: boolean
  assessmentId: string | null
  includeArchived: boolean
  page: number
  pageSize: number
  sort: WorkManagementTaskSort
  direction: WorkManagementTaskDirection
}

export type WorkManagementTaskWorkspaceSummary = {
  matchingCount: number
  myMatchingCount: number
  overdueCount: number
  dueSoonCount: number
}

export type WorkManagementTaskWorkspaceLink = {
  linkId: string
  linkType: string
  targetId: string
  targetVersionId: string | null
  targetStableKey: string | null
}

export type WorkManagementTaskWorkspaceItem = {
  workItemId: string
  assessmentId: string | null
  workItemKey: string
  title: string
  description: string | null
  status: string
  priority: string
  ownerUserId: string | null
  ownerResourceRoleDefinitionId: string | null
  ownerResourceRoleName: string | null
  startAtUtc: string | null
  dueAtUtc: string | null
  isArchived: boolean
  isAssignedToCurrentUser: boolean
  activeAssigneeCount: number
  sourceWorkspace: string
  changeReviewId: string | null
  changeReviewReference: string | null
  links: readonly WorkManagementTaskWorkspaceLink[]
  createdAtUtc: string
  updatedAtUtc: string | null
  concurrencyToken: string
}

export type WorkManagementTaskWorkspaceResult = {
  items: readonly WorkManagementTaskWorkspaceItem[]
  summary: WorkManagementTaskWorkspaceSummary
  availableStatuses: readonly string[]
  availablePriorities: readonly string[]
  page: number
  pageSize: number
  totalCount: number
  sort: WorkManagementTaskSort
  direction: WorkManagementTaskDirection
}

export type WorkManagementTaskAssignment = {
  assignmentId: string
  assignedUserId: string
  assignmentKind: string
  effectiveFromUtc: string
  effectiveToUtc: string | null
  isActive: boolean
  isCurrentUser: boolean
  assignedAtUtc: string
  endedAtUtc: string | null
  changeReason: string | null
  concurrencyToken: string
}

export type WorkManagementTaskHistory = {
  historyId: string
  action: string
  actorUserId: string
  isCurrentActor: boolean
  actorOrganizationId: string | null
  accessPath: string
  designation: string | null
  accessGrantId: string | null
  createdAtUtc: string
}

export type WorkManagementTaskDetail = {
  item: WorkManagementTaskWorkspaceItem
  assignments: readonly WorkManagementTaskAssignment[]
  history: readonly WorkManagementTaskHistory[]
}

export function workManagementTaskWorkspacePath(
  organizationId: string,
) {
  return `/api/organizations/${organizationId}/work/workspace/items`
}

export function workManagementTaskDetailPath(
  organizationId: string,
  workItemId: string,
) {
  return `${workManagementTaskWorkspacePath(
    organizationId,
  )}/${workItemId}`
}

export function buildWorkManagementTaskWorkspaceParams(
  query: WorkManagementTaskWorkspaceQuery,
) {
  const params =
    new URLSearchParams()

  const search =
    query.search.trim()

  if (search) {
    params.set(
      'search',
      search,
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

  if (query.assignedToMeOnly) {
    params.set(
      'assignedToMeOnly',
      'true',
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

  params.set(
    'page',
    String(query.page),
  )

  params.set(
    'pageSize',
    String(query.pageSize),
  )

  params.set(
    'sort',
    query.sort,
  )

  params.set(
    'direction',
    query.direction,
  )

  return params
}

export async function listWorkManagementTasks(
  organizationId: string,
  query: WorkManagementTaskWorkspaceQuery,
  signal?: AbortSignal,
) {
  const response =
    await apiClient.get<
      WorkManagementTaskWorkspaceResult
    >(
      workManagementTaskWorkspacePath(
        organizationId,
      ),
      {
        params:
          buildWorkManagementTaskWorkspaceParams(
            query,
          ),
        signal,
      },
    )

  return response.data
}

export async function getWorkManagementTask(
  organizationId: string,
  workItemId: string,
  signal?: AbortSignal,
) {
  const response =
    await apiClient.get<
      WorkManagementTaskDetail
    >(
      workManagementTaskDetailPath(
        organizationId,
        workItemId,
      ),
      {
        signal,
      },
    )

  return response.data
}
/*
 * STEP240OBR35BB2BA_TASK_MUTATION_API
 */

export type WorkManagementTaskOptionKind =
  | 'User'
  | 'ResourceRole'
  | 'Assessment'

export type WorkManagementTaskMutationIntent =
  | 'Create'
  | 'Manage'
  | 'Assign'

export type WorkManagementTaskOption = {
  id: string
  kind: WorkManagementTaskOptionKind
  label: string
  secondaryLabel: string | null
  organizationId: string | null
}

export type WorkManagementTaskOptionsResult = {
  kind: WorkManagementTaskOptionKind
  intent: WorkManagementTaskMutationIntent
  items: readonly WorkManagementTaskOption[]
}

export type WorkManagementTaskMutationResult = {
  workItemId: string
  assessmentId: string | null
  workItemKey: string
  title: string
  status: string
  priority: string
  ownerUserId: string | null
  ownerResourceRoleDefinitionId: string | null
  startAtUtc: string | null
  dueAtUtc: string | null
  isArchived: boolean
  concurrencyToken: string
}

export type CreateWorkManagementTaskRequest = {
  assessmentId: string | null
  workItemKey: string | null
  title: string
  description: string | null
  priority: string
  ownerUserId: string | null
  ownerResourceRoleDefinitionId: string | null
  startAtUtc: string | null
  dueAtUtc: string | null
}

export type UpdateWorkManagementTaskRequest = {
  expectedConcurrencyToken: string
  title: string
  description: string | null
  priority: string
  ownerUserId: string | null
  ownerResourceRoleDefinitionId: string | null
  startAtUtc: string | null
  dueAtUtc: string | null
}

export type TransitionWorkManagementTaskRequest = {
  expectedConcurrencyToken: string
  toState: string
  comment: string | null
}

export type AssignWorkManagementTaskRequest = {
  expectedWorkItemConcurrencyToken: string
  assignedUserId: string
  assignmentKind:
    | 'Owner'
    | 'Contributor'
    | 'Reviewer'
    | 'Approver'
    | 'Observer'
  effectiveFromUtc: string
  effectiveToUtc: string | null
  changeReason: string | null
}

export type EndWorkManagementTaskAssignmentRequest = {
  expectedWorkItemConcurrencyToken: string
  expectedAssignmentConcurrencyToken: string
  reason: string | null
}

function workManagementTaskWorkspaceBase(
  organizationId: string,
) {
  return `/api/organizations/${organizationId}/work/workspace`
}

export async function listWorkManagementTaskOptions(
  organizationId: string,
  kind:
    'user' |
    'resource-role' |
    'assessment',
  intent:
    WorkManagementTaskMutationIntent,
  search = '',
  take = 50,
  signal?: AbortSignal,
) {
  const response =
    await apiClient.get<
      WorkManagementTaskOptionsResult
    >(
      `${workManagementTaskWorkspaceBase(
        organizationId,
      )}/options/${kind}`,
      {
        params: {
          intent,
          search:
            search.trim() ||
            undefined,
          take,
        },
        signal,
      },
    )

  return response.data
}

export async function createWorkManagementTask(
  organizationId: string,
  request:
    CreateWorkManagementTaskRequest,
) {
  const response =
    await apiClient.post<
      WorkManagementTaskMutationResult
    >(
      `${workManagementTaskWorkspaceBase(
        organizationId,
      )}/items`,
      request,
    )

  return response.data
}

export async function updateWorkManagementTask(
  organizationId: string,
  workItemId: string,
  request:
    UpdateWorkManagementTaskRequest,
) {
  const response =
    await apiClient.put<
      WorkManagementTaskMutationResult
    >(
      `${workManagementTaskWorkspaceBase(
        organizationId,
      )}/items/${workItemId}`,
      request,
    )

  return response.data
}

export async function transitionWorkManagementTask(
  organizationId: string,
  workItemId: string,
  request:
    TransitionWorkManagementTaskRequest,
) {
  const response =
    await apiClient.post<
      WorkManagementTaskMutationResult
    >(
      `${workManagementTaskWorkspaceBase(
        organizationId,
      )}/items/${workItemId}/workflow`,
      request,
    )

  return response.data
}

export async function archiveWorkManagementTask(
  organizationId: string,
  workItemId: string,
  expectedConcurrencyToken: string,
) {
  const response =
    await apiClient.post<
      WorkManagementTaskMutationResult
    >(
      `${workManagementTaskWorkspaceBase(
        organizationId,
      )}/items/${workItemId}/archive`,
      {
        expectedConcurrencyToken,
      },
    )

  return response.data
}

export async function restoreWorkManagementTask(
  organizationId: string,
  workItemId: string,
  expectedConcurrencyToken: string,
) {
  const response =
    await apiClient.post<
      WorkManagementTaskMutationResult
    >(
      `${workManagementTaskWorkspaceBase(
        organizationId,
      )}/items/${workItemId}/restore`,
      {
        expectedConcurrencyToken,
      },
    )

  return response.data
}

export async function assignWorkManagementTask(
  organizationId: string,
  workItemId: string,
  request:
    AssignWorkManagementTaskRequest,
) {
  const response =
    await apiClient.post(
      `${workManagementTaskWorkspaceBase(
        organizationId,
      )}/items/${workItemId}/assignments`,
      request,
    )

  return response.data
}

export async function endWorkManagementTaskAssignment(
  organizationId: string,
  assignmentId: string,
  request:
    EndWorkManagementTaskAssignmentRequest,
) {
  await apiClient.post(
    `${workManagementTaskWorkspaceBase(
      organizationId,
    )}/assignments/${assignmentId}/end`,
    request,
  )
}