/* eslint-disable react-refresh/only-export-components */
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
} from '@mui/material'

import {
  MemoryRouter,
  useLocation,
} from 'react-router-dom'

import {
  createArtyTheme,
  type ArtyThemeMode,
} from '../../src/app/theme'

import {
  ComplianceOperationsWorkspaceContext,
  type ComplianceWorkspaceRuntime,
} from '../../src/features/compliance/context/ComplianceOperationsWorkspaceContext'

import type {
  ComplianceRequestScope,
} from '../../src/features/compliance/security/complianceOperationsAccess'

import {
  complianceOperationsPermissions as P,
} from '../../src/features/compliance/security/complianceOperationsPermissions'

import {
  complianceWorkspaceRuntimeStamp,
} from '../../src/services/api/complianceOperationsWorkspaceRuntime'

import {
  FindingConnectedWorkPanel,
  PoamConnectedWorkPanel,
} from '../../src/features/findings/components/workspace/FindingsPoamRelationshipPanels'

import ComplianceOperationsLinkedRemediationButton
  from '../../src/features/compliance/components/workspace/ComplianceOperationsLinkedRemediationButton'

import findingWorkspaceSource
  from '../../src/features/findings/components/workspace/FindingWorkspaceExperience.tsx?raw'

import poamWorkspaceSource
  from '../../src/features/poam/components/workspace/POAMWorkspaceExperience.tsx?raw'

import combinedWorkspaceSource
  from '../../src/features/findings/components/workspace/FindingsPoamWorkspacePage.tsx?raw'

const transport =
  vi.hoisted(
    () => ({
      finding:
        vi.fn(),
      poam:
        vi.fn(),
      poamRoute:
        vi.fn(),
    }),
  )

vi.mock(
  '../../src/services/api/findingsPoamRelationships',
  async importOriginal => {
    const actual =
      await importOriginal<
        typeof import(
          '../../src/services/api/findingsPoamRelationships'
        )
      >()

    return {
      ...actual,

      getFindingRelationships:
        transport.finding,

      getPoamRelationships:
        transport.poam,

      getPoamItemRoute:
        transport.poamRoute,
    }
  },
)

globalThis.IS_REACT_ACT_ENVIRONMENT =
  true

const targetId =
  '10000000-0000-0000-0000-000000000001'

const findingId =
  '20000000-0000-0000-0000-000000000001'

const taskId =
  '30000000-0000-0000-0000-000000000001'

const planId =
  '40000000-0000-0000-0000-000000000001'

const poamItemId =
  '50000000-0000-0000-0000-000000000001'

const changeReviewId =
  '60000000-0000-0000-0000-000000000001'

const deviceId =
  '70000000-0000-0000-0000-000000000001'

const assessmentId =
  '80000000-0000-0000-0000-000000000001'

const linkId =
  '90000000-0000-0000-0000-000000000001'

const findingRelationships =
  {
    organizationId:
      targetId,

    findingId,

    assessmentId,

    changeReviews: [
      {
        id:
          changeReviewId,

        friendlyNumber:
          'CR-000101',

        title:
          'Unauthorized software detected',

        status:
          'Pending',

        categoryKey:
          'Software',
      },
    ],

    tasks: [
      {
        id:
          taskId,

        workItemKey:
          'TASK-000201',

        title:
          'Remove unauthorized package',

        status:
          'InProgress',

        priority:
          'High',

        dueAtUtc:
          '2026-10-01T12:00:00Z',

        isArchived:
          false,

        linkId,
      },
    ],

    poams: [
      {
        planId,

        planKey:
          'POAM-000301',

        planTitle:
          'Remediate device drift',

        planStatus:
          'Active',

        planIsArchived:
          false,

        itemId:
          poamItemId,

        itemTitle:
          'Remove unauthorized package',

        itemStatus:
          'Open',

        itemIsArchived:
          false,
      },
    ],

    devices: [
      {
        deviceId,

        displayName:
          'WIN-SEC-01',

        hostName:
          'win-sec-01',

        operatingSystem:
          'Windows 11',

        relationshipType:
          'RelatesTo',

        notes:
          null,
      },
    ],
  }

const poamRelationships =
  {
    organizationId:
      targetId,

    planId,

    assessmentId,

    changeReviews: [
      {
        id:
          changeReviewId,

        friendlyNumber:
          'CR-000101',

        title:
          'Unauthorized software detected',

        status:
          'Pending',

        categoryKey:
          'Software',
      },
    ],

    tasks: [
      {
        id:
          taskId,

        workItemKey:
          'TASK-000201',

        title:
          'Remove unauthorized package',

        status:
          'InProgress',

        priority:
          'High',

        dueAtUtc:
          '2026-10-01T12:00:00Z',

        isArchived:
          false,

        linkId,
      },
    ],

    findings: [
      {
        findingId,

        referenceCode:
          'FND-000401',

        title:
          'Unsupported application installed',

        lifecycleState:
          'Open',

        severityKey:
          'High',

        isArchived:
          false,

        poamItemId,

        poamItemTitle:
          'Remove unauthorized package',

        poamItemStatus:
          'Open',
      },
    ],
  }

const poamRoute =
  {
    itemId:
      poamItemId,

    planId,

    planKey:
      'POAM-000301',

    planTitle:
      'Remediate device drift',

    planStatus:
      'Active',
  }

function scope():
  ComplianceRequestScope
{
  return {
    sessionKey:
      'step240-r36-browser',

    target: {
      kind:
        'Organization',

      id:
        targetId,
    },

    targetOrganizationId:
      targetId,

    actorOrganizationId:
      targetId,

    accessPath:
      'DirectMember',

    designation:
      null,

    accessGrantId:
      null,

    permissions: [
      P.workspaceView,
      'finding.view',
      'poam.view',
      'work.view',
      P.changeReviewsView,
      P.devicesView,
    ],
  }
}

function runtime():
  ComplianceWorkspaceRuntime
{
  const current =
    scope()

  return {
    scope:
      current,

    stamp:
      complianceWorkspaceRuntimeStamp(
        current,
      ),

    readScope:
      () =>
        current,

    access:
      null,

    loading:
      false,

    error:
      null,

    refreshVersion:
      0,

    refresh:
      () =>
        undefined,
  }
}

function Location()
{
  const value =
    useLocation()

  return (
    <output
      aria-label="Current route"
    >
      {value.pathname}
      {value.search}
    </output>
  )
}

let root:
  Root |
  null =
    null

let host:
  HTMLDivElement |
  null =
    null

async function flush()
{
  await act(
    async () => {
      await Promise.resolve()

      await new Promise<void>(
        resolve => {
          window.setTimeout(
            resolve,
            0,
          )
        },
      )
    },
  )
}

async function render(
  node:
    ReactNode,
  path:
    string,
  mode:
    ArtyThemeMode =
      'light',
)
{
  if (!host) {
    host =
      document.createElement(
        'div',
      )

    document.body.append(
      host,
    )

    root =
      createRoot(
        host,
      )
  }

  const value =
    runtime()

  await act(
    async () => {
      root!.render(
        <ThemeProvider
          theme={
            createArtyTheme(
              mode,
            )
          }
        >
          <CssBaseline />

          <MemoryRouter
            initialEntries={[
              path,
            ]}
          >
            <ComplianceOperationsWorkspaceContext.Provider
              value={
                value
              }
            >
              {node}

              <Location />
            </ComplianceOperationsWorkspaceContext.Provider>
          </MemoryRouter>
        </ThemeProvider>,
      )
    },
  )

  await flush()
}

async function clickButton(
  name:
    string,
)
{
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

  await flush()
}

beforeEach(
  () => {
    vi.clearAllMocks()

    transport.finding
      .mockResolvedValue(
        findingRelationships,
      )

    transport.poam
      .mockResolvedValue(
        poamRelationships,
      )

    transport.poamRoute
      .mockResolvedValue(
        poamRoute,
      )
  },
)

afterEach(
  async () => {
    await act(
      async () => {
        root?.unmount()
      },
    )

    host?.remove()

    root =
      null

    host =
      null
  },
)

describe(
  'Compliance Operations Findings / POA&M real Chromium acceptance',
  () => {
    it(
      'removes the obsolete generic WorkspaceContext dependency from the real Findings and POA&M workspaces',
      () => {
        for (
          const source
          of [
            findingWorkspaceSource,
            poamWorkspaceSource,
            combinedWorkspaceSource,
          ]
        ) {
          expect(
            source,
          ).not.toContain(
            'useWorkspaceContext',
          )

          expect(
            source,
          ).not.toContain(
            'WorkspaceBoundaryGuard',
          )

          expect(
            source,
          ).not.toContain(
            'useWorkspaceContext must be used inside WorkspaceContextProvider',
          )
        }

        expect(
          findingWorkspaceSource,
        ).toContain(
          'useComplianceWorkspace',
        )

        expect(
          poamWorkspaceSource,
        ).toContain(
          'useComplianceWorkspace',
        )
      },
    )

    for (
      const mode
      of [
        'light',
        'dark',
      ] as const
    ) {
      it(
        `renders canonical Finding connected work in ${mode} mode without the obsolete workspace-context crash`,
        async () => {
          await render(
            <FindingConnectedWorkPanel
              organizationId={
                targetId
              }
              findingId={
                findingId
              }
            />,
            `/compliance/findings/finding/${findingId}`,
            mode,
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

          await expect.element(
            page.getByText(
              'TASK-000201',
              {
                exact:
                  true,
              },
            ),
          ).toBeVisible()

          await expect.element(
            page.getByText(
              'POAM-000301',
              {
                exact:
                  true,
              },
            ),
          ).toBeVisible()

          await expect.element(
            page.getByText(
              'WIN-SEC-01',
              {
                exact:
                  true,
              },
            ),
          ).toBeVisible()
        },
      )
    }

    it(
      'renders canonical POA&M connected work and exposes its linked Finding',
      async () => {
        await render(
          <PoamConnectedWorkPanel
            organizationId={
              targetId
            }
            planId={
              planId
            }
          />,
          `/compliance/findings/poam/${planId}`,
        )

        await expect.element(
          page.getByText(
            'FND-000401',
            {
              exact:
                true,
            },
          ),
        ).toBeVisible()

        await expect.element(
          page.getByText(
            'TASK-000201',
            {
              exact:
                true,
            },
          ),
        ).toBeVisible()

        await expect.element(
          page.getByText(
            'CR-000101',
            {
              exact:
                true,
            },
          ),
        ).toBeVisible()
      },
    )

    it(
      'navigates linked Task remediation to the canonical Compliance Operations Task route',
      async () => {
        await render(
          <ComplianceOperationsLinkedRemediationButton
            linkedWork={{
              kind:
                'Task',

              id:
                taskId,
            }}
          />,
          `/compliance/change-reviews/${changeReviewId}`,
        )

        await clickButton(
          'Open linked Task',
        )

        await expect.element(
          page.getByLabelText(
            'Current route',
          ),
        ).toHaveTextContent(
          `/compliance/tasks/${taskId}`,
        )
      },
    )

    it(
      'navigates linked Finding remediation to the canonical Findings route',
      async () => {
        await render(
          <ComplianceOperationsLinkedRemediationButton
            linkedWork={{
              kind:
                'Finding',

              id:
                findingId,
            }}
          />,
          `/compliance/change-reviews/${changeReviewId}`,
        )

        await clickButton(
          'Open linked Finding',
        )

        await expect.element(
          page.getByLabelText(
            'Current route',
          ),
        ).toHaveTextContent(
          `/compliance/findings/finding/${findingId}`,
        )
      },
    )

    it(
      'resolves linked POA&M item lineage before navigating to the canonical plan route',
      async () => {
        await render(
          <ComplianceOperationsLinkedRemediationButton
            linkedWork={{
              kind:
                'POAM',

              id:
                poamItemId,
            }}
          />,
          `/compliance/change-reviews/${changeReviewId}`,
        )

        await expect.element(
          page.getByRole(
            'button',
            {
              name:
                'Open linked POA&M',

              exact:
                true,
            },
          ),
        ).toBeEnabled()

        expect(
          transport.poamRoute,
        ).toHaveBeenCalledWith(
          targetId,
          poamItemId,
          expect.any(
            AbortSignal,
          ),
        )

        await clickButton(
          'Open linked POA&M',
        )

        await expect.element(
          page.getByLabelText(
            'Current route',
          ),
        ).toHaveTextContent(
          `/compliance/findings/poam/${planId}`,
        )
      },
    )
  },
)
