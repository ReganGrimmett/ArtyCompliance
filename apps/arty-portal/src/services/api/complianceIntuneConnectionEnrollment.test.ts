import {
  beforeEach,
  describe,
  expect,
  it,
  vi,
} from 'vitest'

import {
  activateComplianceIntuneEnrollment,
  downloadComplianceIntuneOnboardingPackage,
  getCurrentComplianceIntuneEnrollment,
  listComplianceIntuneMicrosoftSources,
} from './complianceIntuneConnectionEnrollment'

const transport =
  vi.hoisted(
    () => ({
      get:
        vi.fn(),

      post:
        vi.fn(),
    }),
  )

vi.mock(
  './client',
  () => ({
    apiClient:
      transport,
  }),
)

const organizationId =
  '11111111-1111-4111-8111-111111111111'

const enrollmentId =
  '22222222-2222-4222-8222-222222222222'

const concurrencyToken =
  '33333333-3333-4333-8333-333333333333'

const sourceId =
  '44444444-4444-4444-8444-444444444444'

const connectionId =
  '55555555-5555-4555-8555-555555555555'

const connectionVersionId =
  '66666666-6666-4666-8666-666666666666'

function state(
  overrides:
    Record<string, unknown> =
      {},
) {
  return {
    enrollmentId,
    targetOrganizationId:
      organizationId,
    artyInstanceId:
      '77777777-7777-4777-8777-777777777777',
    connectorType:
      'microsoft.intune.endpoint',
    status:
      'Pending',
    isCurrent:
      true,
    identityProviderId:
      '88888888-8888-4888-8888-888888888888',
    enterpriseApplicationId:
      '99999999-9999-4999-8999-999999999999',
    directoryTenantId:
      'aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa',
    clientId:
      'bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb',
    servicePrincipalId:
      'cccccccc-cccc-4ccc-8ccc-cccccccccccc',
    sourceConnectionId:
      connectionId,
    sourceConnectionVersionId:
      connectionVersionId,
    cloudEnvironment:
      'Commercial',
    requiredPermissions:
      [
        'DeviceManagementManagedDevices.Read.All',
      ],
    packageFingerprint:
      'A'.repeat(
        64,
      ),
    issuedAtUtc:
      '2026-09-26T18:00:00Z',
    expiresAtUtc:
      '2026-09-26T19:00:00Z',
    submittedAtUtc:
      null,
    consumedAtUtc:
      null,
    revokedAtUtc:
      null,
    failedCompletionAttempts:
      0,
    intuneConnectionId:
      null,
    intuneConnectionVersionId:
      null,
    concurrencyToken,
    ...overrides,
  }
}

beforeEach(
  () =>
    vi.resetAllMocks(),
)

describe(
  'Compliance Intune enrollment client',
  () => {
    it(
      'hydrates no-current state from 204 without inventing enrollment state',
      async () => {
        transport.get.mockResolvedValue({
          status:
            204,

          data:
            null,

          headers:
            {},
        })

        await expect(
          getCurrentComplianceIntuneEnrollment(
            organizationId,
          ),
        ).resolves.toBeNull()

        expect(
          transport.get,
        ).toHaveBeenCalledWith(
          expect.stringContaining(
            '/current',
          ),
          expect.any(
            Object,
          ),
        )
      },
    )

    it(
      'parses the current organization-bound enrollment and rejects cross-target state',
      async () => {
        transport.get.mockResolvedValueOnce({
          status:
            200,

          data:
            state(),

          headers:
            {},
        })

        const result =
          await getCurrentComplianceIntuneEnrollment(
            organizationId,
          )

        expect(
          result?.status,
        ).toBe(
          'Pending',
        )

        transport.get.mockResolvedValueOnce({
          status:
            200,

          data:
            state({
              targetOrganizationId:
                'dddddddd-dddd-4ddd-8ddd-dddddddddddd',
            }),

          headers:
            {},
        })

        await expect(
          getCurrentComplianceIntuneEnrollment(
            organizationId,
          ),
        ).rejects.toThrow(
          'different Organization',
        )
      },
    )

    it(
      'loads only structured eligible Microsoft Enterprise Application sources',
      async () => {
        transport.get.mockResolvedValue({
          status:
            200,

          data: [
            {
              microsoftSourceId:
                sourceId,

              applicationName:
                'Arty Enterprise Application',

              cloudEnvironment:
                'Commercial',

              versionNumber:
                4,
            },
          ],

          headers:
            {},
        })

        const result =
          await listComplianceIntuneMicrosoftSources(
            organizationId,
          )

        expect(
          result,
        ).toHaveLength(
          1,
        )

        expect(
          result[0].applicationName,
        ).toBe(
          'Arty Enterprise Application',
        )
      },
    )

    it(
      'downloads only the governed ZIP package and retains server enrollment metadata',
      async () => {
        const blob =
          new Blob(
            [
              'PK-fixture',
            ],
            {
              type:
                'application/zip',
            },
          )

        transport.post.mockResolvedValue({
          status:
            200,

          data:
            blob,

          headers: {
            'content-type':
              'application/zip',

            'content-disposition':
              'attachment; filename="Arty-Intune-Onboarding.zip"',

            'x-arty-enrollment-id':
              enrollmentId,

            'x-arty-enrollment-expires-at':
              '2026-09-26T19:00:00Z',

            'x-arty-package-sha256':
              'A'.repeat(
                64,
              ),
          },
        })

        const result =
          await downloadComplianceIntuneOnboardingPackage(
            organizationId,
            sourceId,
          )

        expect(
          result.fileName,
        ).toBe(
          'Arty-Intune-Onboarding.zip',
        )

        expect(
          result.enrollmentId,
        ).toBe(
          enrollmentId,
        )

        expect(
          transport.post,
        ).toHaveBeenCalledWith(
          expect.stringContaining(
            '/package',
          ),
          {
            microsoftSourceId:
              sourceId,
          },
          expect.objectContaining({
            responseType:
              'blob',
          }),
        )
      },
    )

    it(
      'activates with the current concurrency token and requires canonical connection identity on success',
      async () => {
        transport.post.mockResolvedValue({
          status:
            200,

          data:
            state({
              status:
                'Activated',

              isCurrent:
                false,

              intuneConnectionId:
                connectionId,

              intuneConnectionVersionId:
                connectionVersionId,
            }),

          headers:
            {},
        })

        const result =
          await activateComplianceIntuneEnrollment(
            organizationId,
            enrollmentId,
            concurrencyToken,
          )

        expect(
          result.status,
        ).toBe(
          'Activated',
        )

        expect(
          transport.post,
        ).toHaveBeenCalledWith(
          expect.stringContaining(
            `/${enrollmentId}/activate`,
          ),
          {
            expectedConcurrencyToken:
              concurrencyToken,
          },
          expect.any(
            Object,
          ),
        )
      },
    )
  },
)