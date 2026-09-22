import {
  describe,
  expect,
  it,
} from 'vitest'

import type {
  ArtySecurityContext,
} from '../../../auth/ArtySessionContext'

import {
  artyPermissions,
} from '../../../auth/permissions'

import {
  complianceOperationsPermissions as P,
} from './complianceOperationsPermissions'

import {
  complianceOperationsRequestScope,
  complianceOperationsTargetKind,
} from './complianceOperationsSessionScope'

function context(
  overrides:
    Partial<ArtySecurityContext> = {},
): ArtySecurityContext {
  return {
    organizationId:
      '10000000-0000-0000-0000-000000000001',
    organizationName:
      'Target',
    targetOrganizationId:
      '10000000-0000-0000-0000-000000000001',
    targetOrganizationName:
      'Target',
    actorOrganizationId:
      '10000000-0000-0000-0000-000000000001',
    actorOrganizationName:
      'Target',
    role:
      'Member',
    accessPath:
      'DirectMember',
    designation:
      null,
    accessGrantId:
      null,
    token:
      'test-token',
    permissions: [
      P.workspaceView,
      P.inventoryViewOverview,
    ],
    ...overrides,
  }
}

describe(
  'Compliance Operations session target projection',
  () => {
    it(
      'keeps normal direct membership on Organization',
      () => {
        expect(
          complianceOperationsTargetKind(
            context(),
          ),
        ).toBe(
          'Organization',
        )
      },
    )

    it(
      'makes ProviderSelf explicit when direct provider-self authority exists',
      () => {
        expect(
          complianceOperationsTargetKind(
            context({
              permissions: [
                P.workspaceView,
                P.workspaceViewProviderSelf,
                artyPermissions.providerOperationsView,
                P.inventoryViewOverview,
              ],
            }),
          ),
        ).toBe(
          'ProviderSelf',
        )
      },
    )

    it(
      'falls back to Organization without canonical provider authority',
      () => {
        const value =
          context({
            permissions: [
              P.workspaceView,
              P.workspaceViewProviderSelf,
              P.inventoryViewOverview,
            ],
          })

        expect(
          artyPermissions
            .providerOperationsView,
        ).toBe(
          'provider.operations.view',
        )

        expect(
          complianceOperationsTargetKind(
            value,
          ),
        ).toBe(
          'Organization',
        )

        expect(
          complianceOperationsRequestScope(
            value,
            'workspace-session',
          )?.target.kind,
        ).toBe(
          'Organization',
        )
      },
    )
    it(
      'keeps provider delegation bound to the client Organization target',
      () => {
        const value =
          context({
            actorOrganizationId:
              '20000000-0000-0000-0000-000000000001',
            actorOrganizationName:
              'Provider',
            accessPath:
              'ProviderDelegated',
            designation:
              'Consultant',
            accessGrantId:
              '30000000-0000-0000-0000-000000000001',
          })

        const scope =
          complianceOperationsRequestScope(
            value,
            'workspace-session-1',
          )

        expect(
          scope?.target.kind,
        ).toBe(
          'Organization',
        )

        expect(
          scope?.accessGrantId,
        ).toBe(
          '30000000-0000-0000-0000-000000000001',
        )

        expect(
          scope?.actorOrganizationId,
        ).toBe(
          '20000000-0000-0000-0000-000000000001',
        )
      },
    )

    it(
      'fails closed without session identity or on unsupported external access',
      () => {
        expect(
          complianceOperationsRequestScope(
            context(),
            null,
          ),
        ).toBeNull()

        expect(
          complianceOperationsRequestScope(
            context({
              accessPath:
                'ExternalGrant',
            }),
            'workspace-session-1',
          ),
        ).toBeNull()
      },
    )
  },
)