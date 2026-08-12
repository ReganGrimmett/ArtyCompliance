import {
  beforeEach,
  describe,
  expect,
  vi,
  test,
} from 'vitest'

import type {
  ArtyWorkspace,
} from './ArtySessionContext'

import {
  orderWorkspacesByPreference,
  readPreferredWorkspaceKey,
  rememberWorkspace,
  workspaceKey,
} from './workspacePreferences'

function createStorage(): Storage {
  const values =
    new Map<string, string>()

  return {
    get length() {
      return values.size
    },

    clear() {
      values.clear()
    },

    getItem(key) {
      return values.get(key) ?? null
    },

    key(index) {
      return (
        [...values.keys()][index] ??
        null
      )
    },

    removeItem(key) {
      values.delete(key)
    },

    setItem(key, value) {
      values.set(
        key,
        value,
      )
    },
  }
}

function createWorkspace(
  name: string,
  accessPath = 'DirectMember',
  accessGrantId: string | null = null,
): ArtyWorkspace {
  return {
    targetOrganizationId:
      crypto.randomUUID(),

    targetOrganizationName:
      name,

    targetOrganizationSlug:
      name
        .toLowerCase()
        .replaceAll(' ', '-'),

    actorOrganizationId:
      null,

    actorOrganizationName:
      null,

    role:
      'Member',

    accessPath,

    designation:
      null,

    accessGrantId,
  }
}

describe(
  'workspace preferences',
  () => {
    beforeEach(() => {
      vi.stubGlobal(
        'localStorage',
        createStorage(),
      )
    })

    test(
      'workspace key includes organization, path, and grant',
      () => {
        const workspace =
          createWorkspace(
            'Customer',
            'ExternalGrant',
            'grant-123',
          )

        expect(
          workspaceKey(
            workspace,
          ),
        ).toBe(
          [
            workspace.targetOrganizationId,
            'ExternalGrant',
            'grant-123',
          ].join('|'),
        )
      },
    )

    test(
      'most recently selected workspace becomes preferred',
      () => {
        const accountId =
          'account-1'

        const first =
          createWorkspace(
            'First',
          )

        const second =
          createWorkspace(
            'Second',
          )

        rememberWorkspace(
          accountId,
          first,
        )

        rememberWorkspace(
          accountId,
          second,
        )

        expect(
          readPreferredWorkspaceKey(
            accountId,
          ),
        ).toBe(
          workspaceKey(
            second,
          ),
        )
      },
    )

    test(
      'selecting the same workspace does not duplicate it',
      () => {
        const accountId =
          'account-2'

        const workspace =
          createWorkspace(
            'Customer',
          )

        rememberWorkspace(
          accountId,
          workspace,
        )

        rememberWorkspace(
          accountId,
          workspace,
        )

        const stored =
          JSON.parse(
            localStorage.getItem(
              `arty.recentWorkspaces.${accountId}`,
            ) ?? '[]',
          ) as string[]

        expect(
          stored,
        ).toEqual([
          workspaceKey(
            workspace,
          ),
        ])
      },
    )

    test(
      'recent workspace is ordered before alphabetical workspaces',
      () => {
        const accountId =
          'account-3'

        const alpha =
          createWorkspace(
            'Alpha',
          )

        const beta =
          createWorkspace(
            'Beta',
          )

        const zulu =
          createWorkspace(
            'Zulu',
          )

        rememberWorkspace(
          accountId,
          zulu,
        )

        const ordered =
          orderWorkspacesByPreference(
            accountId,
            [
              beta,
              zulu,
              alpha,
            ],
          )

        expect(
          ordered.map(
            workspace =>
              workspace.targetOrganizationName,
          ),
        ).toEqual([
          'Zulu',
          'Alpha',
          'Beta',
        ])
      },
    )

    test(
      'recent workspace history is bounded to five entries',
      () => {
        const accountId =
          'account-4'

        const workspaces =
          Array.from(
            { length: 7 },
            (_, index) =>
              createWorkspace(
                `Workspace ${index}`,
              ),
          )

        for (
          const workspace
          of workspaces
        ) {
          rememberWorkspace(
            accountId,
            workspace,
          )
        }

        const stored =
          JSON.parse(
            localStorage.getItem(
              `arty.recentWorkspaces.${accountId}`,
            ) ?? '[]',
          ) as string[]

        expect(
          stored,
        ).toHaveLength(5)

        expect(
          stored[0],
        ).toBe(
          workspaceKey(
            workspaces[6],
          ),
        )
      },
    )
  },
)
