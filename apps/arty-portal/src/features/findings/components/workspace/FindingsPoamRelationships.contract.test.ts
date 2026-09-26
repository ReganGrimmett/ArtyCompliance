import {
  describe,
  expect,
  it,
} from 'vitest'

import relationshipApi
  from '../../../../services/api/findingsPoamRelationships.ts?raw'

import panels
  from './FindingsPoamRelationshipPanels.tsx?raw'

import findingDetail
  from '../../FindingDetailWorkspacePage.tsx?raw'

import poamDetail
  from '../../../poam/components/workspace/POAMDetailWorkspacePage.tsx?raw'

import linkedRemediation
  from '../../../compliance/components/workspace/ComplianceOperationsLinkedRemediationButton.tsx?raw'

import changeReview
  from '../../../compliance/components/workspace/ComplianceOperationsChangeReviewDetailWorkspacePage.tsx?raw'

describe(
  'Findings / POA&M canonical relationship integration',
  () => {
    it(
      'loads Finding and POA&M relationships from target-scoped APIs',
      () => {
        expect(
          relationshipApi,
        ).toContain(
          '/findings/${findingId}/relationships',
        )

        expect(
          relationshipApi,
        ).toContain(
          '/poam/${planId}/relationships',
        )
      },
    )

    it(
      'resolves a linked POA&M item to its canonical plan route',
      () => {
        expect(
          relationshipApi,
        ).toContain(
          '/poam/items/${itemId}/route',
        )

        expect(
          linkedRemediation,
        ).toContain(
          'getPoamItemRoute(',
        )

        expect(
          linkedRemediation,
        ).toContain(
          '`/compliance/findings/poam/${planId}`',
        )
      },
    )

    it(
      'deep links canonical Change Reviews and Tasks',
      () => {
        expect(
          panels,
        ).toContain(
          '`/compliance/change-reviews/${review.id}`',
        )

        expect(
          panels,
        ).toContain(
          '`/compliance/tasks/${task.id}`',
        )
      },
    )

    it(
      'deep links canonical Finding POA&M and Device relationships',
      () => {
        expect(
          panels,
        ).toContain(
          '`/compliance/findings/poam/${poam.planId}`',
        )

        expect(
          panels,
        ).toContain(
          '`/compliance/findings/finding/${finding.findingId}`',
        )

        expect(
          panels,
        ).toContain(
          '`/compliance/inventory/devices/${device.deviceId}`',
        )
      },
    )

    it(
      'mounts Connected Work on both detail pages',
      () => {
        expect(
          findingDetail,
        ).toContain(
          '<FindingConnectedWorkPanel',
        )

        expect(
          poamDetail,
        ).toContain(
          '<PoamConnectedWorkPanel',
        )
      },
    )

    it(
      'routes Change Review Task and Finding remediation canonically',
      () => {
        expect(
          linkedRemediation,
        ).toContain(
          '`/compliance/tasks/${props.linkedWork.id}`',
        )

        expect(
          linkedRemediation,
        ).toContain(
          '`/compliance/findings/finding/${props.linkedWork.id}`',
        )
      },
    )

    it(
      'removes legacy Finding-only Change Review navigation',
      () => {
        expect(
          linkedRemediation,
        ).not.toContain(
          '`/findings/${',
        )

        expect(
          changeReview,
        ).toContain(
          'ComplianceOperationsLinkedRemediationButton',
        )

        expect(
          changeReview,
        ).not.toContain(
          '`/findings/${encodeURIComponent(',
        )
      },
    )

    it(
      'presents friendly identifiers rather than raw IDs as primary labels',
      () => {
        expect(
          panels,
        ).toContain(
          'review.friendlyNumber',
        )

        expect(
          panels,
        ).toContain(
          'task.workItemKey',
        )

        expect(
          panels,
        ).toContain(
          'poam.planKey',
        )

        expect(
          panels,
        ).toContain(
          'finding.referenceCode',
        )

        expect(
          panels,
        ).toContain(
          'device.displayName',
        )
      },
    )
  },
)
