import {
  describe,
  expect,
  it,
} from 'vitest'

import actionsSource
  from './ComplianceOperationsInventoryGovernanceActions.tsx?raw'

import governanceApiSource
  from '../../../../services/api/complianceOperationsInventoryGovernance.ts?raw'

import {
  classificationGovernanceSnapshot,
  classificationTransitionRequiresReason,
  complianceDeviceClassificationKeys,
  complianceUserClassificationKeys,
} from '../../models/complianceOperationsInventoryGovernanceModel'

import type {
  ComplianceOperationsInventoryDetailResponse,
} from '../../../../services/api/complianceOperationsInventoryDetail'

const subjectId =
  '11111111-1111-4111-8111-111111111111'

const concurrencyToken =
  '22222222-2222-4222-8222-222222222222'

function detail(
  area:
    'users'
    | 'devices',
  classificationKey:
    string,
): ComplianceOperationsInventoryDetailResponse {
  return {
    area,
    recordId:
      subjectId,
    summary: {
      title:
        'Canonical asset',
      subtitle:
        null,
      status:
        null,
      classification:
        classificationKey,
      lastObservedAtUtc:
        '2026-09-24T00:00:00Z',
    },
    sections:
      [],
    data: {
      overview: {
        classificationKey,
        concurrencyToken,
      },
    },
  }
}

describe(
  'Compliance Operations classification governance GUI contract',
  () => {
    it(
      'uses the canonical User classification permission and endpoint',
      () => {
        expect(
          governanceApiSource,
        ).toContain(
          'setComplianceUserClassification',
        )

        expect(
          governanceApiSource,
        ).toContain(
          'P.usersClassify',
        )

        expect(
          governanceApiSource,
        ).toContain(
          '/compliance-operations/users/',
        )
      },
    )

    it(
      'uses the canonical Device classification permission and endpoint',
      () => {
        expect(
          governanceApiSource,
        ).toContain(
          'setComplianceDeviceClassification',
        )

        expect(
          governanceApiSource,
        ).toContain(
          'P.devicesClassify',
        )

        expect(
          governanceApiSource,
        ).toContain(
          '/compliance-operations/devices/',
        )
      },
    )

    it(
      'mirrors the stable canonical classification catalogs',
      () => {
        expect(
          complianceUserClassificationKeys,
        ).toEqual([
          'CUI',
          'SPA',
          'CRMA',
          'OOS',
          'Unclassified',
        ])

        expect(
          complianceDeviceClassificationKeys,
        ).toEqual([
          'CUI',
          'SPA',
          'CRMA',
          'SA',
          'OT',
          'GFE',
          'OOS',
          'Unclassified',
        ])
      },
    )

    it(
      'extracts the canonical detail concurrency token for classification mutation',
      () => {
        expect(
          classificationGovernanceSnapshot(
            detail(
              'users',
              'CUI',
            ),
          ),
        ).toMatchObject({
          area:
            'users',
          classificationKey:
            'CUI',
          concurrencyToken,
        })

        expect(
          classificationGovernanceSnapshot(
            detail(
              'devices',
              'GFE',
            ),
          ),
        ).toMatchObject({
          area:
            'devices',
          classificationKey:
            'GFE',
          concurrencyToken,
        })
      },
    )

    it(
      'requires justification whenever a transition enters or leaves OOS',
      () => {
        expect(
          classificationTransitionRequiresReason(
            'CUI',
            'OOS',
          ),
        ).toBe(
          true,
        )

        expect(
          classificationTransitionRequiresReason(
            'OOS',
            'SPA',
          ),
        ).toBe(
          true,
        )

        expect(
          classificationTransitionRequiresReason(
            'CUI',
            'SPA',
          ),
        ).toBe(
          false,
        )
      },
    )

    it(
      'exposes one permission-aware Asset Type editor and refreshes canonical detail after mutation',
      () => {
        for (
          const marker
          of [
            'Edit Asset Type',
            'Edit Asset Type Classification',
            'Asset Type Classification',
            'setComplianceUserClassification(',
            'setComplianceDeviceClassification(',
            'classificationReasonRequired',
            'props.onMutated()',
          ]
        ) {
          expect(
            actionsSource,
          ).toContain(
            marker,
          )
        }

        expect(
          actionsSource,
        ).not.toContain(
          'Business Owner User ID',
        )
      },
    )
  },
)