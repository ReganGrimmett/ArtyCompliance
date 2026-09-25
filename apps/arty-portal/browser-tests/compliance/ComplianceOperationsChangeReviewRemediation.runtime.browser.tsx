import {
  act,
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
} from 'react-router-dom'

import type {
  ComplianceOperationsChangeReviewDetailResponse,
  ComplianceOperationsChangeReviewListItem,
  ComplianceOperationsChangeReviewsListResponse,
  ComplianceOperationsRemediationCandidate,
  ComplianceOperationsRemediationCandidateKind,
  ComplianceOperationsRemediationCandidatesResponse,
} from '../../src/services/api/complianceOperationsChangeReviews'

const services =
  vi.hoisted(
    () => ({
      session:
        vi.fn(),
      workspace:
        vi.fn(),
      listReviews:
        vi.fn(),
      getDetail:
        vi.fn(),
      recordViewed:
        vi.fn(),
      candidates:
        vi.fn(),
      creationOptions:
        vi.fn(),
      decline:
        vi.fn(),
      createAndDecline:
        vi.fn(),
      approve:
        vi.fn(),
      bulkApprove:
        vi.fn(),
      resolve:
        vi.fn(),
      manageSupport:
        vi.fn(),
    }),
  )

vi.mock(
  '../../src/auth/ArtySessionContext',
  () => ({
    useArtySession:
      services.session,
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
  '../../src/services/api/complianceOperationsChangeReviews',
  async importOriginal => {
    const actual =
      await importOriginal<
        typeof import(
          '../../src/services/api/complianceOperationsChangeReviews'
        )
      >()

    return {
      ...actual,
      getComplianceOperationsChangeReviews:
        services.listReviews,
      getComplianceOperationsChangeReviewDetail:
        services.getDetail,
      recordComplianceChangeReviewViewed:
        services.recordViewed,
      listComplianceChangeReviewRemediationCandidates:
        services.candidates,
      listComplianceChangeReviewRemediationCreationOptions:
        services.creationOptions,
      declineComplianceChangeReview:
        services.decline,
      createComplianceChangeReviewRemediationAndDecline:
        services.createAndDecline,
      approveComplianceChangeReview:
        services.approve,
      bulkApproveComplianceChangeReviews:
        services.bulkApprove,
      resolveComplianceChangeReview:
        services.resolve,
      manageComplianceChangeReviewSupportCase:
        services.manageSupport,
    }
  },
)

import ComplianceOperationsChangeReviewWorkspacePage
  from '../../src/features/compliance/components/workspace/ComplianceOperationsChangeReviewWorkspacePage'

import ComplianceOperationsChangeReviewDetailWorkspacePage
  from '../../src/features/compliance/components/workspace/ComplianceOperationsChangeReviewDetailWorkspacePage'

import {
  complianceOperationsPermissions as P,
} from '../../src/features/compliance/security/complianceOperationsPermissions'

globalThis.IS_REACT_ACT_ENVIRONMENT =
  true

const targetOrganizationId =
  '10000000-0000-0000-0000-000000000001'

const reviewId =
  '20000000-0000-0000-0000-000000000001'

const subjectId =
  '30000000-0000-0000-0000-000000000001'

const concurrencyToken =
  '40000000-0000-0000-0000-000000000001'

const existingTaskId =
  '50000000-0000-0000-0000-000000000001'

const assessmentId =
  '60000000-0000-0000-0000-000000000001'

const userId =
  '70000000-0000-0000-0000-000000000001'

const roleId =
  '80000000-0000-0000-0000-000000000001'

const now =
  '2026-09-25T13:00:00Z'

const theme =
  createTheme()

let root:
  Root | null =
  null

let host:
  HTMLDivElement | null =
  null

function review(
  overrides:
    Partial<
      ComplianceOperationsChangeReviewListItem
    > = {},
): ComplianceOperationsChangeReviewListItem {
  return {
    id:
      reviewId,
    friendlyNumber:
      'CR-000101',
    changeType:
      'Updated',
    categoryKey:
      'Users',
    subjectObjectKind:
      'User',
    subjectObjectId:
      subjectId,
    title:
      'Privileged access membership changed',
    status:
      'Pending',
    assignedReviewer: {
      visible:
        true,
      userId:
        userId,
      displayName:
        'Arty Reviewer',
      userPrincipalName:
        'reviewer@example.test',
    },
    assignedToCurrentUser:
      true,
    dueAtUtc:
      null,
    supportCaseReference:
      null,
    supportCaseUrl:
      null,
    linkedWork:
      null,
    sourceKey:
      'Entra',
    detectedAtUtc:
      now,
    createdAtUtc:
      now,
    updatedAtUtc:
      now,
    concurrencyToken,
    capabilities: {
      canExport:
        true,
      canViewSourceEvidence:
        false,
      canApprove:
        true,
      canDecline:
        true,
      canBulkApprove:
        true,
      canManageSupportCase:
        true,
    },
    ...overrides,
  }
}

function listResponse(
  item:
    ComplianceOperationsChangeReviewListItem,
): ComplianceOperationsChangeReviewsListResponse {
  return {
    summary: {
      total:
        1,
      pending:
        item.status ===
          'Pending'
          ? 1
          : 0,
      approved:
        item.status ===
          'Approved'
          ? 1
          : 0,
      declined:
        item.status ===
          'Declined'
          ? 1
          : 0,
      resolved:
        item.status ===
          'Resolved'
          ? 1
          : 0,
      overdue:
        0,
      assignedToCurrentUser:
        item.assignedToCurrentUser
          ? 1
          : 0,
    },
    items: [
      item,
    ],
    page:
      1,
    pageSize:
      25,
    totalCount:
      1,
    sort:
      'detected',
    direction:
      'desc',
  }
}

function detailResponse(
  item:
    ComplianceOperationsChangeReviewListItem,
): ComplianceOperationsChangeReviewDetailResponse {
  return {
    overview:
      item,
    decisionReason:
      null,
    decisionActor: {
      visible:
        true,
      userId:
        null,
      displayName:
        null,
      userPrincipalName:
        null,
    },
    decidedAtUtc:
      null,
    resolvedAtUtc:
      null,
    sourceEvidence:
      null,
    recipients: [],
    events: [],
  }
}

const existingTask:
  ComplianceOperationsRemediationCandidate = {
    kind:
      'Task',
    id:
      existingTaskId,
    reference:
      'TASK-000901',
    title:
      'Existing remediation task',
    status:
      'Open',
    assessmentId:
      null,
  }

function candidateResponse(
  creatableKinds:
    readonly ComplianceOperationsRemediationCandidateKind[] = [
      'Task',
      'Finding',
      'POAM',
    ],
): ComplianceOperationsRemediationCandidatesResponse {
  return {
    changeReviewId:
      reviewId,
    categoryKey:
      'Users',
    availableKinds: [
      'Task',
    ],
    creatableKinds,
    items: [
      existingTask,
    ],
  }
}

function creationOptions(
  optionKind:
    string,
) {
  switch (optionKind) {
    case 'Assessment':
      return {
        items: [
          {
            kind:
              'Assessment',
            id:
              assessmentId,
            displayName:
              'FY26 CMMC Level 2 Assessment',
            detail:
              'In Progress',
          },
        ],
      }

    case 'User':
      return {
        items: [
          {
            kind:
              'User',
            id:
              userId,
            displayName:
              'Arty Remediation Owner',
            detail:
              'owner@example.test',
          },
        ],
      }

    case 'ResourceRole':
      return {
        items: [
          {
            kind:
              'ResourceRole',
            id:
              roleId,
            displayName:
              'Compliance Analyst',
            detail:
              'Active resource role',
          },
        ],
      }

    default:
      return {
        items: [],
      }
  }
}

function lifecycleResult() {
  return {
    changeReviewId:
      reviewId,
    friendlyNumber:
      'CR-000101',
    status:
      'Declined',
    concurrencyToken:
      '40000000-0000-0000-0000-000000000002',
    updatedAtUtc:
      now,
    resolvedAtUtc:
      null,
    assignedReviewerUserId:
      userId,
    linkedWorkKind:
      'Task',
    linkedWorkId:
      existingTaskId,
    supportCaseReference:
      null,
    supportCaseUrl:
      null,
  }
}

function session() {
  return {
    context: {
      organizationId:
        targetOrganizationId,
      organizationName:
        'Arty Test Organization',
      targetOrganizationId,
      targetOrganizationName:
        'Arty Test Organization',
      actorOrganizationId:
        targetOrganizationId,
      actorOrganizationName:
        'Arty Test Organization',
      role:
        'Compliance Administrator',
      accessPath:
        'DirectMember',
      designation:
        null,
      accessGrantId:
        null,
      token:
        'change-review-runtime-token',
      permissions: [
        P.workspaceView,
        P.changeReviewsView,
        P.changeReviewsDecline,
        P.usersReviewChanges,
      ],
    },
    workspaceSessionKey:
      'step240-r34-remediation-runtime',
  }
}

function queueElement() {
  return (
    <ThemeProvider
      theme={theme}
    >
      <CssBaseline />

      <MemoryRouter
        initialEntries={[
          '/compliance/change-reviews',
        ]}
      >
        <ComplianceOperationsChangeReviewWorkspacePage />
      </MemoryRouter>
    </ThemeProvider>
  )
}

function detailElement() {
  return (
    <ThemeProvider
      theme={theme}
    >
      <CssBaseline />

      <MemoryRouter
        initialEntries={[
          `/compliance/change-reviews/${reviewId}`,
        ]}
      >
        <Routes>
          <Route
            path="/compliance/change-reviews/:changeReviewId"
            element={
              <ComplianceOperationsChangeReviewDetailWorkspacePage />
            }
          />
        </Routes>
      </MemoryRouter>
    </ThemeProvider>
  )
}

async function render(
  node:
    React.ReactNode,
) {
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

  await act(
    async () => {
      root!.render(
        node,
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
    string,
) {
  await act(
    async () => {
      await userEvent.click(
        page.getByRole(
          'combobox',
          {
            name:
              combobox,
            exact:
              true,
          },
        ),
      )
    },
  )

  await expect.element(
    page.getByRole(
      'option',
      {
        name:
          option,
      },
    ),
  ).toBeVisible()

  await act(
    async () => {
      await userEvent.click(
        page.getByRole(
          'option',
          {
            name:
              option,
          },
        ),
      )
    },
  )
}

beforeEach(
  () => {
    vi.resetAllMocks()

    const current =
      review()

    services.session.mockReturnValue(
      session(),
    )

    services.workspace.mockReturnValue({
      refreshVersion:
        0,
      refresh:
        vi.fn(),
    })

    services.listReviews.mockResolvedValue(
      listResponse(
        current,
      ),
    )

    services.getDetail.mockResolvedValue(
      detailResponse(
        current,
      ),
    )

    services.recordViewed.mockResolvedValue(
      undefined,
    )

    services.candidates.mockResolvedValue(
      candidateResponse(),
    )

    services.creationOptions.mockImplementation(
      async (
        _readScope,
        request,
      ) =>
        creationOptions(
          request.optionKind,
        ),
    )

    services.decline.mockResolvedValue(
      lifecycleResult(),
    )

    services.createAndDecline.mockResolvedValue(
      lifecycleResult(),
    )

    services.approve.mockResolvedValue(
      lifecycleResult(),
    )

    services.bulkApprove.mockResolvedValue({
      requestedCount:
        0,
      succeededCount:
        0,
      failedCount:
        0,
      items: [],
    })

    services.resolve.mockResolvedValue(
      lifecycleResult(),
    )

    services.manageSupport.mockResolvedValue(
      lifecycleResult(),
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
  },
)

describe(
  'Change Review remediation real Chromium acceptance',
  () => {
    it(
      'links an existing remediation from the queue decline workflow',
      async () => {
        await render(
          queueElement(),
        )

        await expect.element(
          page.getByText(
            'CR-000101',
            {
              exact:
                true,
            },
          ),
        ).toBeVisible()

        await clickButton(
          'Decline CR-000101',
        )

        await expect.element(
          page.getByRole(
            'dialog',
          ),
        ).toBeVisible()

        await fillTextbox(
          'Decision reason',
          'Existing remediation required.',
        )

        await chooseOption(
          'Search existing remediation',
          'TASK-000901 - Existing remediation task',
        )

        await clickButton(
          'Decline',
        )

        await vi.waitFor(
          () => {
            expect(
              services.decline,
            ).toHaveBeenCalledTimes(
              1,
            )
          },
        )

        const request =
          services.decline
            .mock
            .calls[0][1]

        expect(
          request,
        ).toMatchObject({
          changeReviewId:
            reviewId,
          categoryKey:
            'Users',
          expectedConcurrencyToken:
            concurrencyToken,
          reason:
            'Existing remediation required.',
          linkedWorkKind:
            'Task',
          linkedWorkId:
            existingTaskId,
        })

        expect(
          services.createAndDecline,
        ).not.toHaveBeenCalled()
      },
    )

    it(
      'creates a canonical Task from the queue and uses the atomic create-and-decline command',
      async () => {
        await render(
          queueElement(),
        )

        await expect.element(
          page.getByText(
            'CR-000101',
            {
              exact:
                true,
            },
          ),
        ).toBeVisible()

        await clickButton(
          'Decline CR-000101',
        )

        await expect.element(
          page.getByRole(
            'button',
            {
              name:
                'Create new',
              exact:
                true,
            },
          ),
        ).toBeEnabled()

        await clickButton(
          'Create new',
        )

        await expect.element(
          page.getByRole(
            'textbox',
            {
              name:
                'Task title',
              exact:
                true,
            },
          ),
        ).toBeVisible()

        await fillTextbox(
          'Task title',
          'Remove stale privileged membership',
        )

        await fillTextbox(
          'Decision reason',
          'Create a governed remediation Task.',
        )

        await clickButton(
          'Decline',
        )

        await vi.waitFor(
          () => {
            expect(
              services.createAndDecline,
            ).toHaveBeenCalledTimes(
              1,
            )
          },
        )

        const request =
          services.createAndDecline
            .mock
            .calls[0][1]

        expect(
          request,
        ).toMatchObject({
          changeReviewId:
            reviewId,
          categoryKey:
            'Users',
          expectedConcurrencyToken:
            concurrencyToken,
          reason:
            'Create a governed remediation Task.',
          remediationKind:
            'Task',
          task: {
            title:
              'Remove stale privileged membership',
            priority:
              'Normal',
          },
          finding:
            null,
          poam:
            null,
        })

        expect(
          services.decline,
        ).not.toHaveBeenCalled()
      },
    )

    it(
      'retains an already-linked remediation from the detail decline workflow',
      async () => {
        const linked =
          review({
            linkedWork: {
              kind:
                'Task',
              id:
                existingTaskId,
            },
          })

        services.getDetail.mockResolvedValue(
          detailResponse(
            linked,
          ),
        )

        await render(
          detailElement(),
        )

        await expect.element(
          page.getByText(
            'CR-000101',
            {
              exact:
                true,
            },
          ),
        ).toBeVisible()

        await clickButton(
          'Decline',
        )

        await expect.element(
          page.getByText(
            /already has a linked Task remediation/,
          ),
        ).toBeVisible()

        await fillTextbox(
          'Reason',
          'Retain the existing remediation.',
        )

        await clickButton(
          'Decline',
        )

        await vi.waitFor(
          () => {
            expect(
              services.decline,
            ).toHaveBeenCalledTimes(
              1,
            )
          },
        )

        const request =
          services.decline
            .mock
            .calls[0][1]

        expect(
          request,
        ).toMatchObject({
          linkedWorkKind:
            'Task',
          linkedWorkId:
            existingTaskId,
          reason:
            'Retain the existing remediation.',
        })

        expect(
          services.createAndDecline,
        ).not.toHaveBeenCalled()
      },
    )

    it(
      'creates a canonical Finding from the detail decline workflow with a governed Assessment selection',
      async () => {
        await render(
          detailElement(),
        )

        await expect.element(
          page.getByText(
            'CR-000101',
            {
              exact:
                true,
            },
          ),
        ).toBeVisible()

        await clickButton(
          'Decline',
        )

        await expect.element(
          page.getByRole(
            'button',
            {
              name:
                'Create new',
              exact:
                true,
            },
          ),
        ).toBeEnabled()

        await clickButton(
          'Create new',
        )

        await clickButton(
          'Finding',
        )

        await chooseOption(
          'Assessment',
          'FY26 CMMC Level 2 Assessment',
        )

        await fillTextbox(
          'Finding title',
          'Privileged membership governance gap',
        )

        await fillTextbox(
          'Finding statement',
          'The reviewed membership requires corrective governance.',
        )

        await fillTextbox(
          'Reason',
          'Create a governed Finding.',
        )

        await clickButton(
          'Decline',
        )

        await vi.waitFor(
          () => {
            expect(
              services.createAndDecline,
            ).toHaveBeenCalledTimes(
              1,
            )
          },
        )

        const request =
          services.createAndDecline
            .mock
            .calls[0][1]

        expect(
          request,
        ).toMatchObject({
          remediationKind:
            'Finding',
          task:
            null,
          finding: {
            assessmentId,
            title:
              'Privileged membership governance gap',
            statement:
              'The reviewed membership requires corrective governance.',
            findingTypeKey:
              'Gap',
          },
          poam:
            null,
        })
      },
    )

    it(
      'creates a canonical POA&M from the detail decline workflow with a governed Assessment selection',
      async () => {
        await render(
          detailElement(),
        )

        await expect.element(
          page.getByText(
            'CR-000101',
            {
              exact:
                true,
            },
          ),
        ).toBeVisible()

        await clickButton(
          'Decline',
        )

        await clickButton(
          'Create new',
        )

        await clickButton(
          'POA&M',
        )

        await chooseOption(
          'Assessment',
          'FY26 CMMC Level 2 Assessment',
        )

        await fillTextbox(
          'POA&M title',
          'Privileged access remediation',
        )

        await fillTextbox(
          'Deficiency',
          'The privileged assignment requires remediation.',
        )

        await fillTextbox(
          'Remediation plan',
          'Remove the assignment and validate least privilege.',
        )

        await fillTextbox(
          'Reason',
          'Create a governed POA&M remediation.',
        )

        await clickButton(
          'Decline',
        )

        await vi.waitFor(
          () => {
            expect(
              services.createAndDecline,
            ).toHaveBeenCalledTimes(
              1,
            )
          },
        )

        const request =
          services.createAndDecline
            .mock
            .calls[0][1]

        expect(
          request,
        ).toMatchObject({
          remediationKind:
            'POAM',
          task:
            null,
          finding:
            null,
          poam: {
            assessmentId,
            title:
              'Privileged access remediation',
            deficiency:
              'The privileged assignment requires remediation.',
            remediationPlan:
              'Remove the assignment and validate least privilege.',
          },
        })
      },
    )

    it(
      'renders only server-authorized Create New remediation kinds',
      async () => {
        services.candidates.mockResolvedValue(
          candidateResponse([
            'Finding',
          ]),
        )

        await render(
          queueElement(),
        )

        await expect.element(
          page.getByText(
            'CR-000101',
            {
              exact:
                true,
            },
          ),
        ).toBeVisible()

        await clickButton(
          'Decline CR-000101',
        )

        await expect.element(
          page.getByRole(
            'button',
            {
              name:
                'Create new',
              exact:
                true,
            },
          ),
        ).toBeEnabled()

        await clickButton(
          'Create new',
        )

        await expect.element(
          page.getByRole(
            'textbox',
            {
              name:
                'Finding title',
              exact:
                true,
            },
          ),
        ).toBeVisible()

        const group =
          document.querySelector<HTMLElement>(
            '[aria-label="New remediation type"]',
          )

        expect(
          group,
        ).not.toBeNull()

        const renderedKinds =
          Array.from(
            group!.querySelectorAll(
              'button',
            ),
          ).map(
            button =>
              button.textContent
                ?.trim(),
          )

        expect(
          renderedKinds,
        ).toEqual([
          'Finding',
        ])

        expect(
          services.createAndDecline,
        ).not.toHaveBeenCalled()

        expect(
          services.decline,
        ).not.toHaveBeenCalled()
      },
    )
  },
)