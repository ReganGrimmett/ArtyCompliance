import {
  describe,
  expect,
  it,
} from 'vitest'

import router
  from '../../../../app/router.tsx?raw'

import permissions
  from '../../../../auth/permissions.ts?raw'

import gui
  from '../../../compliance/models/complianceOperationsWorkspaceGuiModel.ts?raw'

import findings
  from './FindingWorkspaceExperience.tsx?raw'

import combined
  from './FindingsPoamWorkspacePage.tsx?raw'

import findingDetail
  from '../../FindingDetailWorkspacePage.tsx?raw'

import poam
  from '../../../poam/components/workspace/POAMWorkspaceExperience.tsx?raw'

import poamDetail
  from '../../../poam/components/workspace/POAMDetailWorkspacePage.tsx?raw'

describe(
  'Compliance Operations Findings / POA&M workspace',
  () => {
    it(
      'uses one canonical Compliance Operations workspace route and retains legacy redirects',
      () => {
        expect(
          router,
        ).toContain(
          "path: 'compliance/findings'",
        )

        expect(
          router,
        ).toContain(
          'to="/compliance/findings?view=findings"',
        )

        expect(
          router,
        ).toContain(
          'to="/compliance/findings?view=poam"',
        )

        expect(
          router,
        ).toContain(
          "path: 'compliance/findings/finding/:findingId'",
        )

        expect(
          router,
        ).toContain(
          "path: 'compliance/findings/poam/:planId'",
        )
      },
    )

    it(
      'uses typed canonical Finding and POA&M permissions',
      () => {
        for (
          const marker
          of [
            "'finding.view'",
            "'finding.create'",
            "'finding.manage'",
            "'finding.review'",
            "'finding.close'",
            "'poam.view'",
            "'poam.create'",
            "'poam.manage'",
            "'poam.validate'",
            "'poam.close'",
          ]
        ) {
          expect(
            permissions,
          ).toContain(
            marker,
          )
        }

        expect(
          gui,
        ).toContain(
          'artyPermissions.poamView',
        )

        expect(
          gui,
        ).toContain(
          "path: '/compliance/findings'",
        )
      },
    )

    it(
      'removes the obsolete generic WorkspaceContext dependency from production Findings and POA&M',
      () => {
        expect(
          findings,
        ).toContain(
          'useComplianceWorkspace',
        )

        expect(
          poam,
        ).toContain(
          'useComplianceWorkspace',
        )

        expect(
          findings,
        ).not.toContain(
          'WorkspaceBoundaryGuard',
        )

        expect(
          poam,
        ).not.toContain(
          'WorkspaceBoundaryGuard',
        )

        expect(
          poam,
        ).not.toContain(
          'poamWorkspacePreview',
        )

        expect(
          poam,
        ).not.toContain(
          'useWorkspaceQuery',
        )
      },
    )

    it(
      'binds all production reads to the authorized target organization',
      () => {
        expect(
          findings,
        ).toContain(
          'runtime.scope',
        )

        expect(
          findings,
        ).toContain(
          'targetOrganizationId',
        )

        expect(
          poam,
        ).toContain(
          'runtime.scope',
        )

        expect(
          poam,
        ).toContain(
          'targetOrganizationId',
        )

        expect(
          combined,
        ).toContain(
          'complianceWorkspaceView',
        )
      },
    )

    it(
      'provides server backed search filters grouping sorting and paging in both portfolios',
      () => {
        for (
          const marker
          of [
            'WorkspaceSearchToolbar',
            'Group By',
            'TablePagination',
            'sortDirection',
          ]
        ) {
          expect(
            findings,
          ).toContain(
            marker,
          )

          expect(
            poam,
          ).toContain(
            marker,
          )
        }

        expect(
          findings,
        ).toContain(
          'getFindingInventory(',
        )

        expect(
          poam,
        ).toContain(
          'getPoamInventory(',
        )
      },
    )

    it(
      'uses canonical server backed detail and history rather than placeholders',
      () => {
        for (
          const marker
          of [
            'getFindingDetail(',
            'getFindingLinks(',
            'getFindingHistory(',
          ]
        ) {
          expect(
            findingDetail,
          ).toContain(
            marker,
          )
        }

        for (
          const marker
          of [
            'getPoamPlan(',
            'getPoamItems(',
            'getPoamHistory(',
          ]
        ) {
          expect(
            poamDetail,
          ).toContain(
            marker,
          )
        }
      },
    )

    it(
      'deep links Findings and POA&M through canonical Compliance Operations URLs',
      () => {
        expect(
          findings,
        ).toContain(
          '`/compliance/findings/finding/${findingId}`',
        )

        expect(
          poam,
        ).toContain(
          '`/compliance/findings/poam/${planId}`',
        )

        expect(
          poamDetail,
        ).toContain(
          '`/compliance/findings/finding/${item.findingId}`',
        )
      },
    )

    it(
      'keeps responsive layout primitives and accessible workspace navigation',
      () => {
        expect(
          combined,
        ).toContain(
          'aria-label="Findings and POA&M workspace views"',
        )

        expect(
          findingDetail,
        ).toContain(
          'aria-label="Finding breadcrumb"',
        )

        expect(
          poamDetail,
        ).toContain(
          'aria-label="POA&M breadcrumb"',
        )

        expect(
          findings,
        ).toContain(
          "xs:",
        )

        expect(
          poam,
        ).toContain(
          "xs:",
        )
      },
    )
  },
)
