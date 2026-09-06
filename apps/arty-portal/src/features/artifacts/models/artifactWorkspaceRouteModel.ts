export type ArtifactWorkspaceTab =
  | 'overview'
  | 'control-mappings'
  | 'assessments-using'
  | 'details'
  | 'versions'
  | 'automation'
  | 'history'

export const artifactWorkspaceTabs:
readonly ArtifactWorkspaceTab[] = [
  'overview',
  'control-mappings',
  'assessments-using',
  'details',
  'versions',
  'automation',
  'history',
]

export function getArtifactWorkspaceTabs(
  collectionMethod:
    string |
    null |
    undefined,
): readonly ArtifactWorkspaceTab[] {
  const automatic =
    collectionMethod
      ?.trim()
      .toLowerCase() ===
    'automatic'

  return artifactWorkspaceTabs
    .filter(
      tab =>
        tab !==
          'automation' ||
        automatic,
    )
}

export function buildArtifactWorkspaceRoute(
  artifactId: string,
  tab:
    ArtifactWorkspaceTab =
      'overview',
) {
  const base =
    `/artifacts/${encodeURIComponent(
      artifactId,
    )}`

  return tab ===
    'overview'
    ? base
    : `${base}?tab=${tab}`
}

export function resolveArtifactWorkspaceTab(
  value:
    string |
    null |
    undefined,
  collectionMethod?:
    string |
    null,
): ArtifactWorkspaceTab {
  const candidate =
    artifactWorkspaceTabs.includes(
      value as
        ArtifactWorkspaceTab,
    )
      ? value as
          ArtifactWorkspaceTab
      : 'overview'

  if (
    candidate ===
      'automation' &&
    collectionMethod
      ?.trim()
      .toLowerCase() !==
      'automatic'
  ) {
    return 'overview'
  }

  return candidate
}
