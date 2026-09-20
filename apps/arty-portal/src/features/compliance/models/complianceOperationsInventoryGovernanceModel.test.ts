import {
  describe,
  expect,
  it,
} from 'vitest'

import {
  complianceServiceAccountSubtypes,
  normalizedExpectedSystems,
  optionalUtcDateFromInput,
  serviceAccountGovernanceSnapshot,
  softwareProductConcurrencyToken,
  softwareProductGovernanceStatus,
  softwareVersionGovernanceTargets,
} from './complianceOperationsInventoryGovernanceModel'

import type {
  ComplianceOperationsInventoryDetailResponse,
} from '../../../services/api/complianceOperationsInventoryDetail'

const id =
  '11111111-1111-4111-8111-111111111111'

const token =
  '22222222-2222-4222-8222-222222222222'

function detail(
  area:
    ComplianceOperationsInventoryDetailResponse['area'],
  data:
    Record<string, unknown>,
): ComplianceOperationsInventoryDetailResponse {
  return {
    area,
    recordId:
      id,
    summary: {
      title:
        'Record',
      subtitle:
        null,
      status:
        null,
      classification:
        null,
      lastObservedAtUtc:
        null,
    },
    sections: [],
    data,
  }
}

describe(
  'Compliance Operations inventory governance model',
  () => {
    it(
      'extracts a safe Service Account governance snapshot',
      () => {
        const result =
          serviceAccountGovernanceSnapshot(
            detail(
              'service-accounts',
              {
                concurrencyToken:
                  token,
                purpose:
                  'API automation',
                businessOwner: {
                  visible:
                    true,
                  userId:
                    id,
                  displayName:
                    'Business Owner',
                  userPrincipalName:
                    'owner@example.test',
                },
                technicalOwner: {
                  visible:
                    true,
                  userId:
                    token,
                  displayName:
                    'Technical Owner',
                },
                associatedApplicationService:
                  'Arty API',
                reviewCadence:
                  'Quarterly',
                expectedSystems: [
                  'Azure',
                  'Entra',
                ],
                detectionStatus:
                  'Likely Service Account',
              },
            ),
          )

        expect(
          result?.concurrencyToken,
        ).toBe(
          token,
        )

        expect(
          result?.confirmationReady,
        ).toBe(
          true,
        )

        expect(
          result?.expectedSystems,
        ).toEqual([
          'Azure',
          'Entra',
        ])
      },
    )

    it(
      'fails confirmation readiness closed when owners are hidden',
      () => {
        const result =
          serviceAccountGovernanceSnapshot(
            detail(
              'service-accounts',
              {
                concurrencyToken:
                  token,
                purpose:
                  'Automation',
                businessOwner: {
                  visible:
                    false,
                },
                technicalOwner: {
                  visible:
                    false,
                },
                associatedApplicationService:
                  'App',
                reviewCadence:
                  'Monthly',
              },
            ),
          )

        expect(
          result?.confirmationReady,
        ).toBe(
          false,
        )

        expect(
          result?.businessOwner,
        ).toBeNull()
      },
    )

    it(
      'rejects malformed Service Account concurrency tokens',
      () => {
        expect(
          serviceAccountGovernanceSnapshot(
            detail(
              'service-accounts',
              {
                concurrencyToken:
                  'not-a-guid',
              },
            ),
          )?.concurrencyToken,
        ).toBeNull()
      },
    )

    it(
      'extracts Software product concurrency and governance status',
      () => {
        const value =
          detail(
            'software',
            {
              overview: {
                concurrencyToken:
                  token,
                governanceStatus:
                  'Review Required',
              },
            },
          )

        expect(
          softwareProductConcurrencyToken(
            value,
          ),
        ).toBe(
          token,
        )

        expect(
          softwareProductGovernanceStatus(
            value,
          ),
        ).toBe(
          'Review Required',
        )
      },
    )

    it(
      'retains only Software versions with canonical identifiers and concurrency',
      () => {
        const versions =
          softwareVersionGovernanceTargets(
            detail(
              'software',
              {
                versions: [
                  {
                    versionId:
                      id,
                    displayVersion:
                      '1.0',
                    governanceStatus:
                      'Review Required',
                    concurrencyToken:
                      token,
                  },
                  {
                    versionId:
                      id,
                    displayVersion:
                      'bad',
                    concurrencyToken:
                      'invalid',
                  },
                ],
              },
            ),
          )

        expect(
          versions,
        ).toHaveLength(
          1,
        )

        expect(
          versions[0]
            .displayVersion,
        ).toBe(
          '1.0',
        )
      },
    )

    it(
      'normalizes unique expected systems',
      () => {
        expect(
          normalizedExpectedSystems(
            'Entra, Azure, Entra,  Defender ',
          ),
        ).toEqual([
          'Entra',
          'Azure',
          'Defender',
        ])
      },
    )

    it(
      'converts date-only governance input to UTC',
      () => {
        expect(
          optionalUtcDateFromInput(
            '2026-10-15',
          ),
        ).toBe(
          '2026-10-15T00:00:00.000Z',
        )

        expect(
          optionalUtcDateFromInput(
            '',
          ),
        ).toBeNull()
      },
    )

    it(
      'rejects invalid governance dates',
      () => {
        expect(
          () =>
            optionalUtcDateFromInput(
              'not-a-date',
            ),
        ).toThrow(
          'invalid',
        )
      },
    )

    it(
      'keeps the canonical Service Account subtype catalog',
      () => {
        expect(
          complianceServiceAccountSubtypes,
        ).toEqual([
          'Break-Glass Account',
          'Automation Account',
          'Application Account',
          'Integration Account',
          'Shared Technical Account',
          'Other',
        ])
      },
    )
  },
)
