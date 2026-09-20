import {
  describe,
  expect,
  it,
} from 'vitest'

import source
  from './complianceOperationsInventoryDetail.ts?raw'

import {
  parseComplianceOperationsInventoryDetail,
} from './complianceOperationsInventoryDetail'

const id =
  '11111111-1111-4111-8111-111111111111'

const now =
  '2026-09-19T20:00:00Z'

describe(
  'Compliance Operations inventory detail API client',
  () => {
    it(
      'parses the canonical identity for all six detail areas',
      () => {
        const samples =
          [
            [
              'users',
              {
                overview: {
                  id,
                  displayName:
                    'Alex User',
                  userType:
                    'Member',
                  status:
                    'Enabled',
                  classificationKey:
                    'CUI',
                  lastObservedAtUtc:
                    now,
                },
                identity: {
                  userPrincipalName:
                    'alex@example.test',
                },
              },
              'Alex User',
            ],
            [
              'devices',
              {
                overview: {
                  id,
                  displayName:
                    'DEVICE-01',
                  classificationKey:
                    'CUI',
                  lastObservedAtUtc:
                    now,
                },
                identityAndHardware: {
                  hostName:
                    'DEVICE-01',
                  operatingSystem:
                    'Windows',
                  complianceState:
                    'Compliant',
                },
              },
              'DEVICE-01',
            ],
            [
              'groups',
              {
                overview: {
                  id,
                  displayName:
                    'Security Team',
                  groupType:
                    'Security',
                  membershipType:
                    'Assigned',
                  isSecurityEnabled:
                    true,
                  lastObservedAtUtc:
                    now,
                },
              },
              'Security Team',
            ],
            [
              'privileged-access',
              {
                overview: {
                  assignmentId:
                    id,
                  roleDisplayName:
                    'Global Reader',
                  assignmentState:
                    'Active',
                  lastObservedAtUtc:
                    now,
                },
                user: {
                  displayName:
                    'Alex User',
                  userPrincipalName:
                    'alex@example.test',
                },
              },
              'Alex User',
            ],
            [
              'service-accounts',
              {
                profileId:
                  id,
                displayName:
                  'svc-api',
                userPrincipalName:
                  'svc-api@example.test',
                detectionStatus:
                  'Confirmed',
                isActive:
                  true,
                candidateSignals: [
                  'source-type',
                ],
                updatedAtUtc:
                  now,
              },
              'svc-api',
            ],
            [
              'software',
              {
                overview: {
                  productId:
                    id,
                  normalizedKey:
                    'microsoft edge',
                  displayName:
                    'Microsoft Edge',
                  publisher:
                    'Microsoft',
                  governanceStatus:
                    'Authorized',
                  lastObservedAtUtc:
                    now,
                },
              },
              'Microsoft Edge',
            ],
          ] as const

        for (
          const [
            area,
            value,
            title,
          ]
          of samples
        ) {
          expect(
            parseComplianceOperationsInventoryDetail(
              area,
              id,
              value,
            ).summary.title,
          ).toBe(
            title,
          )
        }
      },
    )

    it(
      'rejects a response whose canonical identity differs from the requested record',
      () => {
        expect(
          () =>
            parseComplianceOperationsInventoryDetail(
              'users',
              id,
              {
                overview: {
                  id:
                    '22222222-2222-4222-8222-222222222222',
                  displayName:
                    'Wrong User',
                  userType:
                    'Member',
                  status:
                    'Enabled',
                  classificationKey:
                    'CUI',
                  lastObservedAtUtc:
                    now,
                },
                identity: {},
              },
            ),
        ).toThrow(
          'does not match',
        )
      },
    )

    it(
      'rejects malformed summary fields fail closed',
      () => {
        expect(
          () =>
            parseComplianceOperationsInventoryDetail(
              'devices',
              id,
              {
                overview: {
                  id,
                  displayName:
                    'DEVICE-01',
                  classificationKey:
                    'CUI',
                  lastObservedAtUtc:
                    'not-a-date',
                },
                identityAndHardware: {},
              },
            ),
        ).toThrow(
          'not a valid date',
        )
      },
    )

    it(
      'marks null related domains as permission restricted',
      () => {
        const result =
          parseComplianceOperationsInventoryDetail(
            'users',
            id,
            {
              overview: {
                id,
                displayName:
                  'Alex User',
                userType:
                  'Member',
                status:
                  'Enabled',
                classificationKey:
                  'CUI',
                lastObservedAtUtc:
                  now,
              },
              identity: {},
              groups:
                null,
            },
          )

        expect(
          result.sections.find(
            value =>
              value.key ===
              'groups',
          )?.availability,
        ).toBe(
          'restricted',
        )
      },
    )

    it(
      'marks genuinely absent projection sections unavailable without inventing data',
      () => {
        const result =
          parseComplianceOperationsInventoryDetail(
            'groups',
            id,
            {
              overview: {
                id,
                displayName:
                  'Security Team',
                groupType:
                  'Security',
                membershipType:
                  'Assigned',
                isSecurityEnabled:
                  true,
                lastObservedAtUtc:
                  now,
              },
            },
          )

        expect(
          result.sections.find(
            value =>
              value.key ===
              'sharepoint-access',
          )?.availability,
        ).toBe(
          'unavailable',
        )
      },
    )

    it(
      'authorizes the area before issuing the detail request',
      () => {
        const access =
          source.indexOf(
            'await getComplianceOperationsAccess(',
          )

        const authorize =
          source.indexOf(
            'canComplianceOperation(',
            access,
          )

        const request =
          source.indexOf(
            'await apiClient.get<unknown>',
            authorize,
          )

        expect(
          access,
        ).toBeGreaterThanOrEqual(
          0,
        )

        expect(
          authorize,
        ).toBeGreaterThan(
          access,
        )

        expect(
          request,
        ).toBeGreaterThan(
          authorize,
        )
      },
    )

    it(
      'binds detail reads to the target route and rejects stale workspace publication',
      () => {
        expect(
          source,
        ).toContain(
          '/api/compliance-operations/targets/${encodeURIComponent(',
        )

        expect(
          source,
        ).toContain(
          '/inventory/${definition.endpoint}/${encodeURIComponent(',
        )

        expect(
          source,
        ).toContain(
          'Compliance Operations workspace changed while inventory detail was loading.',
        )

        expect(
          source,
        ).toContain(
          'complianceScopeKey(',
        )
      },
    )
  },
)
