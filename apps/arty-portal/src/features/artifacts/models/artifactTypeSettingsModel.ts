import type {
  ArtifactTypeDefinition,
  ArtifactTypeScope,
} from '../../../services/api/artifactTypes'

export type {
  ArtifactTypeDefinition,
  ArtifactTypeScope,
}

export function sortArtifactTypes(
  artifactTypes:
    readonly ArtifactTypeDefinition[],
) {
  return artifactTypes
    .slice()
    .sort(
      (left, right) =>
        Number(
          right.isActive,
        ) -
          Number(
            left.isActive,
          ) ||
        left.name.localeCompare(
          right.name,
          undefined,
          {
            sensitivity:
              'base',
          },
        ),
    )
}

export function filterArtifactTypes(
  artifactTypes:
    readonly ArtifactTypeDefinition[],
  includeInactive = false,
) {
  return sortArtifactTypes(
    artifactTypes.filter(
      artifactType =>
        includeInactive ||
        artifactType.isActive,
    ),
  )
}

export function findArtifactTypeByStableKey(
  artifactTypes:
    readonly ArtifactTypeDefinition[],
  stableKey: string,
) {
  const normalized =
    stableKey
      .trim()
      .toLocaleLowerCase()

  return (
    artifactTypes.find(
      artifactType =>
        artifactType.stableKey
          .toLocaleLowerCase() ===
        normalized,
    ) ??
    null
  )
}

export function artifactTypeScopeLabel(
  scope: ArtifactTypeScope,
) {
  return scope ===
    'Provider'
    ? 'Provider'
    : 'Organization'
}
