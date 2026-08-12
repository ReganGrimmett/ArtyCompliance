import {
  describe,
  expect,
  test,
} from 'vitest'

import type {
  ArtyWorkspace,
} from './ArtySessionContext'

import {
  workspaceAccessKind,
  workspaceAccessLabel,
  workspaceAccessSource,
} from './workspacePresentation'

function workspace(
  overrides:
    Partial<ArtyWorkspace> = {},
): ArtyWorkspace {
  return {
    targetOrganizationId:
      'target-org',

    targetOrganizationName:
      'Target Organization',

    targetOrganizationSlug:
      'target-organization',

    actorOrganizationId:
      null,

    actorOrganizationName:
      null,

    role:
      'Member',

    accessPath:
      'DirectMember',

    designation:
      null,

    accessGrantId:
      null,

    ...overrides,
  }
}

describe(
  'workspace access presentation',
  () => {
    test(
      'direct membership is presented as direct access',
      () => {
        const value =
          workspace()

        expect(
          workspaceAccessKind(
            value,
          ),
        ).toBe('Direct')

        expect(
          workspaceAccessLabel(
            value,
          ),
        ).toBe(
          'Direct member',
        )

        expect(
          workspaceAccessSource(
            value,
          ),
        ).toBe('Member')
      },
    )

    test(
      'provider delegation identifies provider and designation',
      () => {
        const value =
          workspace({
            accessPath:
              'ProviderDelegated',

            actorOrganizationId:
              'provider-org',

            actorOrganizationName:
              'Provider Company',

            role:
              'Consultant',

            designation:
              'Consultant',

            accessGrantId:
              'grant-1',
          })

        expect(
          workspaceAccessKind(
            value,
          ),
        ).toBe('Provider')

        expect(
          workspaceAccessLabel(
            value,
          ),
        ).toBe(
          'Provider access / Consultant',
        )

        expect(
          workspaceAccessSource(
            value,
          ),
        ).toBe(
          'via Provider Company',
        )
      },
    )

    test(
      'external grant is clearly identified as independent access',
      () => {
        const value =
          workspace({
            accessPath:
              'ExternalGrant',

            role:
              'External Assessor',

            designation:
              'Assessor',

            accessGrantId:
              'grant-2',
          })

        expect(
          workspaceAccessKind(
            value,
          ),
        ).toBe('External')

        expect(
          workspaceAccessLabel(
            value,
          ),
        ).toBe(
          'External access / Assessor',
        )

        expect(
          workspaceAccessSource(
            value,
          ),
        ).toBe(
          'Independent external access',
        )
      },
    )
  },
)
