import type {
  ArtyWorkspace,
} from './ArtySessionContext'

type WorkspaceAccessContext =
  Pick<
    ArtyWorkspace,
    | 'accessPath'
    | 'actorOrganizationName'
    | 'designation'
    | 'role'
  >

export function workspaceAccessLabel(
  workspace: WorkspaceAccessContext,
) {
  switch (workspace.accessPath) {
    case 'DirectMember':
      return 'Direct member'

    case 'ProviderDelegated':
      return workspace.designation
        ? `Provider access / ${workspace.designation}`
        : 'Provider access'

    case 'ExternalGrant':
      return workspace.designation
        ? `External access / ${workspace.designation}`
        : 'External access'

    default:
      return workspace.accessPath
  }
}

export function workspaceAccessSource(
  workspace: WorkspaceAccessContext,
) {
  if (
    workspace.accessPath ===
      'ProviderDelegated' &&
    workspace.actorOrganizationName
  ) {
    return `via ${workspace.actorOrganizationName}`
  }

  if (
    workspace.accessPath ===
      'ExternalGrant'
  ) {
    return 'Independent external access'
  }

  return workspace.role
}

export function workspaceAccessKind(
  workspace: WorkspaceAccessContext,
) {
  switch (workspace.accessPath) {
    case 'DirectMember':
      return 'Direct'

    case 'ProviderDelegated':
      return 'Provider'

    case 'ExternalGrant':
      return 'External'

    default:
      return workspace.accessPath
  }
}
