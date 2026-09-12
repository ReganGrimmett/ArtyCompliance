export type FrameworkWorkspaceTab =
  | 'overview'
  | 'hierarchy'
  | 'relationships'
  | 'usage'
  | 'versions'
  | 'settings'

export const frameworkWorkspaceTabs:
readonly FrameworkWorkspaceTab[] = [
  'overview',
  'hierarchy',
  'relationships',
  'usage',
  'versions',
  'settings',
]

export function resolveFrameworkWorkspaceTab(
  value:
    string |
    null |
    undefined,
): FrameworkWorkspaceTab {
  return frameworkWorkspaceTabs.includes(
    value as FrameworkWorkspaceTab,
  )
    ? value as FrameworkWorkspaceTab
    : 'overview'
}

export function frameworkWorkspaceTabLabel(
  tab: FrameworkWorkspaceTab,
) {
  switch (tab) {
    case 'overview':
      return 'Overview'

    case 'hierarchy':
      return 'Hierarchy'

    case 'relationships':
      return 'Relationships'

    case 'usage':
      return 'Usage'

    case 'versions':
      return 'Versions'

    case 'settings':
      return 'Settings'
  }
}

export function frameworkWorkspaceUrl(
  tab: FrameworkWorkspaceTab,
  frameworkId?: string | null,
  versionId?: string | null,
  nodeId?: string | null,
) {
  const params =
    new URLSearchParams()

  params.set(
    'tab',
    tab,
  )

  if (frameworkId) {
    params.set(
      'frameworkId',
      frameworkId,
    )
  }

  if (versionId) {
    params.set(
      'versionId',
      versionId,
    )
  }

  if (nodeId) {
    params.set(
      'nodeId',
      nodeId,
    )
  }

  return `/frameworks?${params.toString()}`
}