import {
  act,
  type ReactNode,
} from 'react'

import {
  createRoot,
  type Root,
} from 'react-dom/client'

import {
  afterEach,
  beforeEach,
  describe,
  expect,
  it,
  vi,
} from 'vitest'

import {
  page,
  userEvent,
} from 'vitest/browser'

import {
  CssBaseline,
  ThemeProvider,
  createTheme,
} from '@mui/material'

import {
  MemoryRouter,
  Route,
  Routes,
  useLocation,
} from 'react-router-dom'

import {
  artyPermissions as P,
} from '../../src/auth/permissions'

import type {
  AssignWorkManagementTaskRequest,
  CreateWorkManagementTaskRequest,
  EndWorkManagementTaskAssignmentRequest,
  TransitionWorkManagementTaskRequest,
  UpdateWorkManagementTaskRequest,
  WorkManagementTaskAssignment,
  WorkManagementTaskDetail,
  WorkManagementTaskMutationIntent,
  WorkManagementTaskMutationResult,
  WorkManagementTaskOption,
  WorkManagementTaskOptionKind,
  WorkManagementTaskWorkspaceItem,
  WorkManagementTaskWorkspaceResult,
} from '../../src/services/api/workManagementTasks'

const services =
  vi.hoisted(
    () => ({
      workspace:
        vi.fn(),
      list:
        vi.fn(),
      detail:
        vi.fn(),
      options:
        vi.fn(),
      create:
        vi.fn(),
      update:
        vi.fn(),
      transition:
        vi.fn(),
      archive:
        vi.fn(),
      restore:
        vi.fn(),
      assign:
        vi.fn(),
      endAssignment:
        vi.fn(),
    }),
  )

vi.mock(
  '../../src/features/compliance/context/ComplianceOperationsWorkspaceContext',
  () => ({
    useComplianceWorkspace:
      services.workspace,
  }),
)

vi.mock(
  '../../src/services/api/workManagementTasks',
  async importOriginal => {
    const actual =
      await importOriginal<
        typeof import(
          '../../src/services/api/workManagementTasks'
        )
      >()

    return {
      ...actual,
      listWorkManagementTasks:
        services.list,
      getWorkManagementTask:
        services.detail,
      listWorkManagementTaskOptions:
        services.options,
      createWorkManagementTask:
        services.create,
      updateWorkManagementTask:
        services.update,
      transitionWorkManagementTask:
        services.transition,
      archiveWorkManagementTask:
        services.archive,
      restoreWorkManagementTask:
        services.restore,
      assignWorkManagementTask:
        services.assign,
      endWorkManagementTaskAssignment:
        services.endAssignment,
    }
  },
)

import TasksWorkspaceExperience
  from '../../src/features/tasks/components/workspace/TasksWorkspaceExperience'

import TaskWorkspaceExperience
  from '../../src/features/tasks/components/workspace/TaskWorkspaceExperience'

globalThis.IS_REACT_ACT_ENVIRONMENT =
  true

const targetOrganizationId =
  '10000000-0000-4000-8000-000000000001'

const workItemId =
  '20000000-0000-4000-8000-000000000001'

const createdWorkItemId =
  '20000000-0000-4000-8000-000000000002'

const assessmentId =
  '30000000-0000-4000-8000-000000000001'

const ownerUserId =
  '40000000-0000-4000-8000-000000000001'

const alternateUserId =
  '40000000-0000-4000-8000-000000000002'

const resourceRoleId =
  '50000000-0000-4000-8000-000000000001'

const assignmentId =
  '60000000-0000-4000-8000-000000000001'

const now =
  '2026-09-25T18:00:00Z'

const theme =
  createTheme()

let root:
  Root | null =
  null

let host:
  HTMLDivElement | null =
  null

let livePermissions:
  string[] =
  []

let currentItem:
  WorkManagementTaskWorkspaceItem

let currentAssignments:
  WorkManagementTaskAssignment[] =
  []

let tokenVersion =
  1

function nextTaskToken() {
  tokenVersion +=
    1

  return `task-token-${tokenVersion}`
}

function taskItem(
  overrides:
    Partial<
      WorkManagementTaskWorkspaceItem
    > = {},
): WorkManagementTaskWorkspaceItem {
  return {
    workItemId,
    assessmentId:
      null,
    workItemKey:
      'TASK-000101',
    title:
      'Review privileged membership',
    description:
      'Review the canonical privileged membership change.',
    status:
      'Backlog',
    priority:
      'High',
    ownerUserId,
    ownerResourceRoleDefinitionId:
      resourceRoleId,
    ownerResourceRoleName:
      'Compliance Analyst',
    startAtUtc:
      '2026-09-25T13:00:00Z',
    dueAtUtc:
      '2026-09-30T17:00:00Z',
    isArchived:
      false,
    isAssignedToCurrentUser:
      true,
    activeAssigneeCount:
      0,
    sourceWorkspace:
      'Compliance Operations',
    changeReviewId:
      null,
    changeReviewReference:
      null,
    links: [],
    createdAtUtc:
      now,
    updatedAtUtc:
      now,
    concurrencyToken:
      'task-token-1',
    ...overrides,
  }
}

function assignment(
  overrides:
    Partial<
      WorkManagementTaskAssignment
    > = {},
): WorkManagementTaskAssignment {
  return {
    assignmentId,
    assignedUserId:
      alternateUserId,
    assignmentKind:
      'Contributor',
    effectiveFromUtc:
      now,
    effectiveToUtc:
      null,
    isActive:
      true,
    isCurrentUser:
      false,
    assignedAtUtc:
      now,
    endedAtUtc:
      null,
    changeReason:
      'Runtime browser assignment.',
    concurrencyToken:
      'assignment-token-1',
    ...overrides,
  }
}

function detailSnapshot():
  WorkManagementTaskDetail {
  return {
    item: {
      ...currentItem,
      links: [
        ...currentItem.links,
      ],
    },
    assignments:
      currentAssignments.map(
        item => ({
          ...item,
        }),
      ),
    history: [
      {
        historyId:
          '70000000-0000-4000-8000-000000000001',
        action:
          'Created',
        actorUserId:
          ownerUserId,
        isCurrentActor:
          true,
        actorOrganizationId:
          targetOrganizationId,
        accessPath:
          'DirectMember',
        designation:
          null,
        accessGrantId:
          null,
        createdAtUtc:
          now,
      },
    ],
  }
}

function listSnapshot():
  WorkManagementTaskWorkspaceResult {
  return {
    items: [
      {
        ...currentItem,
        links: [
          ...currentItem.links,
        ],
      },
    ],
    summary: {
      matchingCount:
        1,
      myMatchingCount:
        currentItem
          .isAssignedToCurrentUser
          ? 1
          : 0,
      overdueCount:
        0,
      dueSoonCount:
        1,
    },
    availableStatuses: [
      'Backlog',
      'Ready',
      'InProgress',
      'Blocked',
      'Complete',
      'Cancelled',
    ],
    availablePriorities: [
      'Low',
      'Normal',
      'High',
      'Critical',
    ],
    page:
      1,
    pageSize:
      25,
    totalCount:
      1,
    sort:
      'due',
    direction:
      'asc',
  }
}

function mutationResult(
  item:
    WorkManagementTaskWorkspaceItem,
): WorkManagementTaskMutationResult {
  return {
    workItemId:
      item.workItemId,
    assessmentId:
      item.assessmentId,
    workItemKey:
      item.workItemKey,
    title:
      item.title,
    status:
      item.status,
    priority:
      item.priority,
    ownerUserId:
      item.ownerUserId,
    ownerResourceRoleDefinitionId:
      item.ownerResourceRoleDefinitionId,
    startAtUtc:
      item.startAtUtc,
    dueAtUtc:
      item.dueAtUtc,
    isArchived:
      item.isArchived,
    concurrencyToken:
      item.concurrencyToken,
  }
}

function optionsFor(
  kind:
    'user' |
    'resource-role' |
    'assessment',
  intent:
    WorkManagementTaskMutationIntent,
) {
  let optionKind:
    WorkManagementTaskOptionKind

  let items:
    readonly WorkManagementTaskOption[]

  switch (kind) {
    case 'assessment':
      optionKind =
        'Assessment'

      items = [
        {
          id:
            assessmentId,
          kind:
            'Assessment',
          label:
            'FY26 CMMC Level 2 Assessment',
          secondaryLabel:
            'In Progress',
          organizationId:
            targetOrganizationId,
        },
      ]
      break

    case 'resource-role':
      optionKind =
        'ResourceRole'

      items = [
        {
          id:
            resourceRoleId,
          kind:
            'ResourceRole',
          label:
            'Compliance Analyst',
          secondaryLabel:
            'Active resource role',
          organizationId:
            targetOrganizationId,
        },
      ]
      break

    default:
      optionKind =
        'User'

      items = [
        {
          id:
            ownerUserId,
          kind:
            'User',
          label:
            'Taylor Analyst',
          secondaryLabel:
            'taylor@example.test',
          organizationId:
            targetOrganizationId,
        },
        {
          id:
            alternateUserId,
          kind:
            'User',
          label:
            'Morgan Reviewer',
          secondaryLabel:
            'morgan@example.test',
          organizationId:
            targetOrganizationId,
        },
      ]
      break
  }

  return {
    kind:
      optionKind,
    intent,
    items,
  }
}

const stableRuntimeScope = {
  targetOrganizationId,
  permissions:
    [] as string[],
}

const stableRuntimeRefresh =
  vi.fn()

const stableWorkspaceRuntime = {
  scope:
    stableRuntimeScope,
  refreshVersion:
    0,
  refresh:
    stableRuntimeRefresh,
}

function workspaceRuntime() {
  stableRuntimeScope.permissions =
    livePermissions

  return stableWorkspaceRuntime
}

export function LocationProbe() {
  const location =
    useLocation()

  return (
    <output aria-label="Current route">
      {location.pathname}
      {location.search}
    </output>
  )
}

function application(
  path:
    string,
): ReactNode {
  return (
    <ThemeProvider theme={theme}>
      <CssBaseline />

      <MemoryRouter
        initialEntries={[
          path,
        ]}
      >
        <Routes>
          <Route
            path="/compliance/tasks"
            element={
              <TasksWorkspaceExperience />
            }
          />

          <Route
            path="/compliance/tasks/:workItemId"
            element={
              <TaskWorkspaceExperience />
            }
          />
        </Routes>

        <LocationProbe />
      </MemoryRouter>
    </ThemeProvider>
  )
}

async function renderAt(
  path:
    string,
) {
  if (!host) {
    host =
      document.createElement(
        'div',
      )

    document.body.appendChild(
      host,
    )

    root =
      createRoot(
        host,
      )
  }

  await act(
    async () => {
      root!.render(
        application(
          path,
        ),
      )

      await Promise.resolve()
    },
  )
}

async function clickButton(
  name:
    string,
) {
  await act(
    async () => {
      await userEvent.click(
        page.getByRole(
          'button',
          {
            name,
            exact:
              true,
          },
        ),
      )
    },
  )
}

async function fillTextbox(
  name:
    string,
  value:
    string,
) {
  await act(
    async () => {
      await userEvent.fill(
        page.getByRole(
          'textbox',
          {
            name,
            exact:
              true,
          },
        ),
        value,
      )
    },
  )
}

async function chooseOption(
  combobox:
    string,
  option:
    string |
    RegExp,
) {
  /*
   * Governed selectors debounce their authorized-option request
   * by 200 ms. Settle that timer and resulting React state inside
   * act before interacting with the MUI Select.
   */
  await act(
    async () => {
      await new Promise<void>(
        resolve => {
          window.setTimeout(
            resolve,
            250,
          )
        },
      )

      await Promise.resolve()
    },
  )

  const selector =
    page.getByRole(
      'combobox',
      {
        name:
          combobox,
        exact:
          true,
      },
    )

  await act(
    async () => {
      await userEvent.click(
        selector,
      )
    },
  )

  const optionElement =
    page.getByRole(
      'option',
      {
        name:
          option,
      },
    )

  await expect.element(
    optionElement,
  ).toBeVisible()

  /*
   * Keep the MUI Menu closing transition inside the React act
   * boundary. Its Modal/Popover/MenuList state settles after the
   * option click, and the invisible backdrop remains pointer-active
   * until that transition finishes.
   */
  await act(
    async () => {
      await userEvent.click(
        optionElement,
      )

      await new Promise<void>(
        resolve => {
          window.setTimeout(
            resolve,
            350,
          )
        },
      )

      await Promise.resolve()
    },
  )

  expect(
    document.querySelector(
      '[role="presentation"] [role="listbox"]',
    ),
  ).toBeNull()
}
async function waitForDetail() {
  await expect.element(
    page.getByRole(
      'heading',
      {
        name:
          /TASK-000101/,
      },
    ),
  ).toBeVisible()
}

beforeEach(
  () => {
    vi.resetAllMocks()

    tokenVersion =
      1

    currentItem =
      taskItem()

    currentAssignments =
      []

    livePermissions = [
      P.workView,
      P.workCreate,
      P.workManage,
      P.workAssign,
    ]

    stableRuntimeRefresh.mockReset()

    stableRuntimeScope.permissions =
      livePermissions

    services.workspace.mockImplementation(
      () =>
        workspaceRuntime(),
    )

    services.list.mockImplementation(
      async () =>
        listSnapshot(),
    )

    services.detail.mockImplementation(
      async () =>
        detailSnapshot(),
    )

    services.options.mockImplementation(
      async (
        _organizationId,
        kind,
        intent,
      ) =>
        optionsFor(
          kind,
          intent,
        ),
    )

    services.create.mockImplementation(
      async (
        _organizationId,
        rawRequest,
      ) => {
        const request =
          rawRequest as
            CreateWorkManagementTaskRequest

        const created =
          taskItem({
            workItemId:
              createdWorkItemId,
            assessmentId:
              request.assessmentId,
            workItemKey:
              'TASK-000102',
            title:
              request.title,
            description:
              request.description,
            priority:
              request.priority,
            ownerUserId:
              request.ownerUserId,
            ownerResourceRoleDefinitionId:
              request.ownerResourceRoleDefinitionId,
            concurrencyToken:
              'created-token-1',
          })

        return mutationResult(
          created,
        )
      },
    )

    services.update.mockImplementation(
      async (
        _organizationId,
        _workItemId,
        rawRequest,
      ) => {
        const request =
          rawRequest as
            UpdateWorkManagementTaskRequest

        currentItem = {
          ...currentItem,
          title:
            request.title,
          description:
            request.description,
          priority:
            request.priority,
          ownerUserId:
            request.ownerUserId,
          ownerResourceRoleDefinitionId:
            request.ownerResourceRoleDefinitionId,
          ownerResourceRoleName:
            request.ownerResourceRoleDefinitionId
              ? 'Compliance Analyst'
              : null,
          startAtUtc:
            request.startAtUtc,
          dueAtUtc:
            request.dueAtUtc,
          updatedAtUtc:
            now,
          concurrencyToken:
            nextTaskToken(),
        }

        return mutationResult(
          currentItem,
        )
      },
    )

    services.transition.mockImplementation(
      async (
        _organizationId,
        _workItemId,
        rawRequest,
      ) => {
        const request =
          rawRequest as
            TransitionWorkManagementTaskRequest

        currentItem = {
          ...currentItem,
          status:
            request.toState,
          updatedAtUtc:
            now,
          concurrencyToken:
            nextTaskToken(),
        }

        return mutationResult(
          currentItem,
        )
      },
    )

    services.archive.mockImplementation(
      async () => {
        currentItem = {
          ...currentItem,
          isArchived:
            true,
          updatedAtUtc:
            now,
          concurrencyToken:
            nextTaskToken(),
        }

        return mutationResult(
          currentItem,
        )
      },
    )

    services.restore.mockImplementation(
      async () => {
        currentItem = {
          ...currentItem,
          isArchived:
            false,
          updatedAtUtc:
            now,
          concurrencyToken:
            nextTaskToken(),
        }

        return mutationResult(
          currentItem,
        )
      },
    )

    services.assign.mockImplementation(
      async (
        _organizationId,
        _workItemId,
        rawRequest,
      ) => {
        const request =
          rawRequest as
            AssignWorkManagementTaskRequest

        const created =
          assignment({
            assignedUserId:
              request.assignedUserId,
            assignmentKind:
              request.assignmentKind,
            effectiveFromUtc:
              request.effectiveFromUtc,
            effectiveToUtc:
              request.effectiveToUtc,
            changeReason:
              request.changeReason,
          })

        currentAssignments = [
          ...currentAssignments,
          created,
        ]

        currentItem = {
          ...currentItem,
          activeAssigneeCount:
            currentAssignments.filter(
              item =>
                item.isActive,
            ).length,
          updatedAtUtc:
            now,
          concurrencyToken:
            nextTaskToken(),
        }

        return created
      },
    )

    services.endAssignment.mockImplementation(
      async (
        _organizationId,
        selectedAssignmentId,
        rawRequest,
      ) => {
        const request =
          rawRequest as
            EndWorkManagementTaskAssignmentRequest

        currentAssignments =
          currentAssignments.map(
            item =>
              item.assignmentId ===
              selectedAssignmentId
                ? {
                    ...item,
                    isActive:
                      false,
                    effectiveToUtc:
                      now,
                    endedAtUtc:
                      now,
                    changeReason:
                      request.reason ??
                      item.changeReason,
                    concurrencyToken:
                      'assignment-token-2',
                  }
                : item,
          )

        currentItem = {
          ...currentItem,
          activeAssigneeCount:
            currentAssignments.filter(
              item =>
                item.isActive,
            ).length,
          updatedAtUtc:
            now,
          concurrencyToken:
            nextTaskToken(),
        }
      },
    )
  },
)

afterEach(
  async () => {
    if (root) {
      await act(
        async () => {
          root!.unmount()
        },
      )
    }

    host?.remove()

    root =
      null

    host =
      null

    document.body.innerHTML =
      ''

    await page.viewport(
      1440,
      900,
    )
  },
)

describe(
  'Compliance Operations Tasks real Chromium acceptance',
  () => {
    it(
      'hides Create Task from a work.view-only caller without loading mutation selectors',
      async () => {
        livePermissions = [
          P.workView,
        ]

        await renderAt(
          '/compliance/tasks',
        )

        await expect.element(
          page.getByText(
            'TASK-000101',
            {
              exact:
                true,
            },
          ),
        ).toBeVisible()

        await expect.element(
          page.getByRole(
            'button',
            {
              name:
                'Create Task',
              exact:
                true,
            },
          ),
        ).not.toBeInTheDocument()

        expect(
          services.options,
        ).not.toHaveBeenCalled()

        expect(
          services.create,
        ).not.toHaveBeenCalled()
      },
    )

    it(
      'hides every mutation command from a work.view-only Task detail caller',
      async () => {
        livePermissions = [
          P.workView,
        ]

        currentAssignments = [
          assignment(),
        ]

        await renderAt(
          `/compliance/tasks/${workItemId}`,
        )

        await waitForDetail()

        for (
          const name of [
            'Edit Task',
            'Change Status',
            'Archive Task',
            'Assign User',
            'End assignment',
          ]
        ) {
          await expect.element(
            page.getByRole(
              'button',
              {
                name,
                exact:
                  true,
              },
            ),
          ).not.toBeInTheDocument()
        }

        expect(
          services.options,
        ).not.toHaveBeenCalled()
      },
    )

    it(
      'keeps Work.Manage independent from Work.Assign',
      async () => {
        livePermissions = [
          P.workView,
          P.workManage,
        ]

        currentAssignments = [
          assignment(),
        ]

        await renderAt(
          `/compliance/tasks/${workItemId}`,
        )

        await waitForDetail()

        await expect.element(
          page.getByRole(
            'button',
            {
              name:
                'Edit Task',
              exact:
                true,
            },
          ),
        ).toBeVisible()

        await expect.element(
          page.getByRole(
            'button',
            {
              name:
                'Change Status',
              exact:
                true,
            },
          ),
        ).toBeVisible()

        await expect.element(
          page.getByRole(
            'button',
            {
              name:
                'Archive Task',
              exact:
                true,
            },
          ),
        ).toBeVisible()

        await expect.element(
          page.getByRole(
            'button',
            {
              name:
                'Assign User',
              exact:
                true,
            },
          ),
        ).not.toBeInTheDocument()

        await expect.element(
          page.getByRole(
            'button',
            {
              name:
                'End assignment',
              exact:
                true,
            },
          ),
        ).not.toBeInTheDocument()
      },
    )

    it(
      'keeps Work.Assign independent from Work.Manage',
      async () => {
        livePermissions = [
          P.workView,
          P.workAssign,
        ]

        currentAssignments = [
          assignment(),
        ]

        await renderAt(
          `/compliance/tasks/${workItemId}`,
        )

        await waitForDetail()

        await expect.element(
          page.getByRole(
            'button',
            {
              name:
                'Assign User',
              exact:
                true,
            },
          ),
        ).toBeVisible()

        await expect.element(
          page.getByRole(
            'button',
            {
              name:
                'End assignment',
              exact:
                true,
            },
          ),
        ).toBeVisible()

        for (
          const name of [
            'Edit Task',
            'Change Status',
            'Archive Task',
          ]
        ) {
          await expect.element(
            page.getByRole(
              'button',
              {
                name,
                exact:
                  true,
              },
            ),
          ).not.toBeInTheDocument()
        }
      },
    )

    it(
      'creates a Task through governed Create selectors and navigates to the canonical detail route',
      async () => {
        livePermissions = [
          P.workView,
          P.workCreate,
        ]

        await renderAt(
          '/compliance/tasks',
        )

        await clickButton(
          'Create Task',
        )

        await expect.element(
          page.getByRole(
            'dialog',
            {
              name:
                'Create Task',
              exact:
                true,
            },
          ),
        ).toBeVisible()

        await fillTextbox(
          'Title',
          'Runtime created governance Task',
        )

        await chooseOption(
          'Assessment',
          /FY26 CMMC Level 2 Assessment/,
        )

        await chooseOption(
          'Owner user',
          /Taylor Analyst/,
        )

        await chooseOption(
          'Owner role',
          /Compliance Analyst/,
        )

        await clickButton(
          'Create Task',
        )

        await expect.poll(
          () =>
            services.create
              .mock.calls.length,
        ).toBe(
          1,
        )

        const request =
          services.create
            .mock.calls[0][1] as
              CreateWorkManagementTaskRequest

        expect(
          request,
        ).toMatchObject({
          assessmentId,
          workItemKey:
            null,
          title:
            'Runtime created governance Task',
          priority:
            'Normal',
          ownerUserId,
          ownerResourceRoleDefinitionId:
            resourceRoleId,
        })

        expect(
          services.options
            .mock.calls.some(
              call =>
                call[1] ===
                  'assessment' &&
                call[2] ===
                  'Create',
            ),
        ).toBe(
          true,
        )

        expect(
          services.options
            .mock.calls.some(
              call =>
                call[1] ===
                  'user' &&
                call[2] ===
                  'Create',
            ),
        ).toBe(
          true,
        )

        expect(
          services.options
            .mock.calls.some(
              call =>
                call[1] ===
                  'resource-role' &&
                call[2] ===
                  'Create',
            ),
        ).toBe(
          true,
        )

        await expect.poll(
          () =>
            host?.querySelector(
              'output[aria-label="Current route"]',
            )?.textContent,
        ).toBe(
          `/compliance/tasks/${createdWorkItemId}`,
        )
      },
    )

    it(
      'edits a Task with the canonical concurrency token and refreshes from authoritative detail state',
      async () => {
        livePermissions = [
          P.workView,
          P.workManage,
        ]

        await renderAt(
          `/compliance/tasks/${workItemId}`,
        )

        await waitForDetail()

        expect(
          services.detail,
        ).toHaveBeenCalledTimes(
          1,
        )

        await clickButton(
          'Edit Task',
        )

        await fillTextbox(
          'Title',
          'Updated runtime Task title',
        )

        await chooseOption(
          'Owner user',
          /Morgan Reviewer/,
        )

        await clickButton(
          'Save Task',
        )

        await expect.poll(
          () =>
            services.update
              .mock.calls.length,
        ).toBe(
          1,
        )

        const request =
          services.update
            .mock.calls[0][2] as
              UpdateWorkManagementTaskRequest

        expect(
          request,
        ).toMatchObject({
          expectedConcurrencyToken:
            'task-token-1',
          title:
            'Updated runtime Task title',
          ownerUserId:
            alternateUserId,
          ownerResourceRoleDefinitionId:
            resourceRoleId,
        })

        expect(
          services.options
            .mock.calls.some(
              call =>
                call[1] ===
                  'user' &&
                call[2] ===
                  'Manage',
            ),
        ).toBe(
          true,
        )

        await expect.poll(
          () =>
            services.detail
              .mock.calls.length,
        ).toBeGreaterThanOrEqual(
          2,
        )

        await expect.element(
          page.getByRole(
            'heading',
            {
              name:
                'TASK-000101 — Updated runtime Task title',
              exact:
                true,
            },
          ),
        ).toBeVisible()
      },
    )

    it(
      'applies a governed lifecycle transition and refreshes the displayed canonical status',
      async () => {
        livePermissions = [
          P.workView,
          P.workManage,
        ]

        await renderAt(
          `/compliance/tasks/${workItemId}`,
        )

        await waitForDetail()

        await clickButton(
          'Change Status',
        )

        await fillTextbox(
          'Comment',
          'Ready for governed execution.',
        )

        await clickButton(
          'Change Status',
        )

        await expect.poll(
          () =>
            services.transition
              .mock.calls.length,
        ).toBe(
          1,
        )

        const request =
          services.transition
            .mock.calls[0][2] as
              TransitionWorkManagementTaskRequest

        expect(
          request,
        ).toEqual({
          expectedConcurrencyToken:
            'task-token-1',
          toState:
            'Ready',
          comment:
            'Ready for governed execution.',
        })

        await expect.poll(
          () =>
            services.detail
              .mock.calls.length,
        ).toBeGreaterThanOrEqual(
          2,
        )

        await expect.poll(
          () =>
            host?.textContent,
        ).toContain(
          'Ready',
        )
      },
    )

    it(
      'archives and restores through successive authoritative concurrency states',
      async () => {
        livePermissions = [
          P.workView,
          P.workManage,
          P.workAssign,
        ]

        await renderAt(
          `/compliance/tasks/${workItemId}`,
        )

        await waitForDetail()

        await clickButton(
          'Archive Task',
        )

        await clickButton(
          'Archive Task',
        )

        await expect.poll(
          () =>
            services.archive
              .mock.calls.length,
        ).toBe(
          1,
        )

        expect(
          services.archive
            .mock.calls[0][2],
        ).toBe(
          'task-token-1',
        )

        await expect.poll(
          () =>
            services.detail
              .mock.calls.length,
        ).toBeGreaterThanOrEqual(
          2,
        )

        await expect.element(
          page.getByText(
            'Archived',
            {
              exact:
                true,
            },
          ),
        ).toBeVisible()

        await expect.element(
          page.getByRole(
            'button',
            {
              name:
                'Restore Task',
              exact:
                true,
            },
          ),
        ).toBeVisible()

        await expect.element(
          page.getByRole(
            'button',
            {
              name:
                'Edit Task',
              exact:
                true,
            },
          ),
        ).not.toBeInTheDocument()

        await expect.element(
          page.getByRole(
            'button',
            {
              name:
                'Assign User',
              exact:
                true,
            },
          ),
        ).not.toBeInTheDocument()

        await clickButton(
          'Restore Task',
        )

        await clickButton(
          'Restore Task',
        )

        await expect.poll(
          () =>
            services.restore
              .mock.calls.length,
        ).toBe(
          1,
        )

        expect(
          services.restore
            .mock.calls[0][2],
        ).toBe(
          'task-token-2',
        )

        await expect.poll(
          () =>
            services.detail
              .mock.calls.length,
        ).toBeGreaterThanOrEqual(
          3,
        )

        await expect.element(
          page.getByText(
            'Archived',
            {
              exact:
                true,
            },
          ),
        ).not.toBeInTheDocument()

        await expect.element(
          page.getByRole(
            'button',
            {
              name:
                'Archive Task',
              exact:
                true,
            },
          ),
        ).toBeVisible()
      },
    )

    it(
      'creates and ends an assignment through the governed user selector and both concurrency tokens',
      async () => {
        livePermissions = [
          P.workView,
          P.workAssign,
        ]

        await renderAt(
          `/compliance/tasks/${workItemId}`,
        )

        await waitForDetail()

        await clickButton(
          'Assign User',
        )

        await chooseOption(
          'Assigned user',
          /Morgan Reviewer/,
        )

        await clickButton(
          'Assign User',
        )

        await expect.poll(
          () =>
            services.assign
              .mock.calls.length,
        ).toBe(
          1,
        )

        const assignRequest =
          services.assign
            .mock.calls[0][2] as
              AssignWorkManagementTaskRequest

        expect(
          assignRequest,
        ).toMatchObject({
          expectedWorkItemConcurrencyToken:
            'task-token-1',
          assignedUserId:
            alternateUserId,
          assignmentKind:
            'Contributor',
        })

        expect(
          services.options
            .mock.calls.some(
              call =>
                call[1] ===
                  'user' &&
                call[2] ===
                  'Assign',
            ),
        ).toBe(
          true,
        )

        await expect.poll(
          () =>
            services.detail
              .mock.calls.length,
        ).toBeGreaterThanOrEqual(
          2,
        )

        await expect.element(
          page.getByText(
            'Contributor',
            {
              exact:
                true,
            },
          ),
        ).toBeVisible()

        await clickButton(
          'End assignment',
        )

        await fillTextbox(
          'Reason',
          'Assignment no longer required.',
        )

        await clickButton(
          'End Assignment',
        )

        await expect.poll(
          () =>
            services.endAssignment
              .mock.calls.length,
        ).toBe(
          1,
        )

        const endRequest =
          services.endAssignment
            .mock.calls[0][2] as
              EndWorkManagementTaskAssignmentRequest

        expect(
          services.endAssignment
            .mock.calls[0][1],
        ).toBe(
          assignmentId,
        )

        expect(
          endRequest,
        ).toEqual({
          expectedWorkItemConcurrencyToken:
            'task-token-2',
          expectedAssignmentConcurrencyToken:
            'assignment-token-1',
          reason:
            'Assignment no longer required.',
        })

        await expect.poll(
          () =>
            services.detail
              .mock.calls.length,
        ).toBeGreaterThanOrEqual(
          3,
        )

        await expect.element(
          page.getByText(
            'Ended',
            {
              exact:
                true,
            },
          ),
        ).toBeVisible()

        await expect.element(
          page.getByRole(
            'button',
            {
              name:
                'End assignment',
              exact:
                true,
            },
          ),
        ).not.toBeInTheDocument()
      },
    )

    it(
      'keeps stale mutation state fail closed when the server rejects optimistic concurrency',
      async () => {
        livePermissions = [
          P.workView,
          P.workManage,
        ]

        services.update.mockRejectedValueOnce({
          response: {
            data: {
              detail:
                'Task changed by another user. Refresh before retrying.',
            },
          },
        })

        await renderAt(
          `/compliance/tasks/${workItemId}`,
        )

        await waitForDetail()

        await clickButton(
          'Edit Task',
        )

        await fillTextbox(
          'Title',
          'Stale runtime update',
        )

        await clickButton(
          'Save Task',
        )

        await expect.poll(
          () =>
            services.update
              .mock.calls.length,
        ).toBe(
          1,
        )

        const request =
          services.update
            .mock.calls[0][2] as
              UpdateWorkManagementTaskRequest

        expect(
          request
            .expectedConcurrencyToken,
        ).toBe(
          'task-token-1',
        )

        await expect.element(
          page.getByText(
            'Task changed by another user. Refresh before retrying.',
            {
              exact:
                true,
            },
          ),
        ).toBeVisible()

        await expect.element(
          page.getByRole(
            'dialog',
            {
              name:
                'Edit Task',
              exact:
                true,
            },
          ),
        ).toBeVisible()

        expect(
          services.detail,
        ).toHaveBeenCalledTimes(
          1,
        )

        expect(
          currentItem.title,
        ).toBe(
          'Review privileged membership',
        )
      },
    )

    it(
      'keeps the governed Create dialog contained on a narrow mobile viewport',
      async () => {
        livePermissions = [
          P.workView,
          P.workCreate,
        ]

        await page.viewport(
          390,
          844,
        )

        await renderAt(
          '/compliance/tasks',
        )

        await clickButton(
          'Create Task',
        )

        await expect.element(
          page.getByRole(
            'dialog',
            {
              name:
                'Create Task',
              exact:
                true,
            },
          ),
        ).toBeVisible()

        const dialog =
          document.querySelector<HTMLElement>(
            '[role="dialog"]',
          )

        expect(
          dialog,
        ).not.toBeNull()

        const bounds =
          dialog!.getBoundingClientRect()

        expect(
          bounds.left,
        ).toBeGreaterThanOrEqual(
          0,
        )

        expect(
          bounds.right,
        ).toBeLessThanOrEqual(
          window.innerWidth +
            1,
        )

        expect(
          bounds.width,
        ).toBeGreaterThan(
          280,
        )

        await expect.element(
          page.getByRole(
            'textbox',
            {
              name:
                'Title',
              exact:
                true,
            },
          ),
        ).toBeVisible()
      },
    )
  },
)