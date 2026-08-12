import type {
  ArtyWorkspace,
} from './ArtySessionContext'

const recentWorkspacePrefix =
  'arty.recentWorkspaces.'

const maxRecentWorkspaces = 5

export function workspaceKey(
  workspace: Pick<
    ArtyWorkspace,
    | 'targetOrganizationId'
    | 'accessPath'
    | 'accessGrantId'
  >,
) {
  return [
    workspace.targetOrganizationId,
    workspace.accessPath,
    workspace.accessGrantId ?? '',
  ].join('|')
}

export function readRecentWorkspaceKeys(
  accountId: string,
): string[] {
  if (!accountId) {
    return []
  }

  const stored =
    localStorage.getItem(
      `${recentWorkspacePrefix}${accountId}`,
    )

  if (!stored) {
    return []
  }

  try {
    const parsed =
      JSON.parse(stored) as unknown

    if (
      !Array.isArray(parsed) ||
      !parsed.every(
        value =>
          typeof value === 'string',
      )
    ) {
      return []
    }

    return parsed.slice(
      0,
      maxRecentWorkspaces,
    )
  } catch {
    return []
  }
}

export function readPreferredWorkspaceKey(
  accountId: string,
) {
  return (
    readRecentWorkspaceKeys(
      accountId,
    )[0] ?? null
  )
}

export function rememberWorkspace(
  accountId: string,
  workspace: Pick<
    ArtyWorkspace,
    | 'targetOrganizationId'
    | 'accessPath'
    | 'accessGrantId'
  >,
) {
  if (!accountId) {
    return
  }

  const selectedKey =
    workspaceKey(workspace)

  const existing =
    readRecentWorkspaceKeys(
      accountId,
    ).filter(
      key =>
        key !== selectedKey,
    )

  const updated = [
    selectedKey,
    ...existing,
  ].slice(
    0,
    maxRecentWorkspaces,
  )

  localStorage.setItem(
    `${recentWorkspacePrefix}${accountId}`,
    JSON.stringify(updated),
  )
}

export function orderWorkspacesByPreference(
  accountId: string,
  workspaces: ArtyWorkspace[],
) {
  const recentKeys =
    readRecentWorkspaceKeys(
      accountId,
    )

  const recentOrder =
    new Map(
      recentKeys.map(
        (key, index) =>
          [key, index],
      ),
    )

  return [...workspaces].sort(
    (left, right) => {
      const leftIndex =
        recentOrder.get(
          workspaceKey(left),
        )

      const rightIndex =
        recentOrder.get(
          workspaceKey(right),
        )

      if (
        leftIndex !== undefined ||
        rightIndex !== undefined
      ) {
        if (leftIndex === undefined) {
          return 1
        }

        if (rightIndex === undefined) {
          return -1
        }

        return leftIndex - rightIndex
      }

      return left.targetOrganizationName
        .localeCompare(
          right.targetOrganizationName,
        )
    },
  )
}
