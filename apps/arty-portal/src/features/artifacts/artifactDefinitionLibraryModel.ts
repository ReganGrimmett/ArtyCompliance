import type {
  ArtifactDefinitionRegistryState,
} from '../../services/api/artifactDefinitions'

export type ArtifactDefinitionLibraryFilters = {
  query: string
  status: string
  sourceType: string
}

export function artifactDefinitionDisplayName(
  key: string,
) {
  const normalized =
    key
      .trim()
      .split(/[._-]+/)
      .filter(Boolean)
      .map(
        part =>
          part.charAt(0).toUpperCase() +
          part.slice(1),
      )
      .join(' ')

  return normalized ||
    'Artifact definition'
}

export function filterArtifactDefinitions(
  definitions:
    readonly ArtifactDefinitionRegistryState[],
  filters:
    ArtifactDefinitionLibraryFilters,
) {
  const query =
    filters.query
      .trim()
      .toLocaleLowerCase()

  return definitions
    .filter(
      definition => {
        if (
          filters.status &&
          definition.status !==
            filters.status
        ) {
          return false
        }

        if (
          filters.sourceType &&
          definition.sourceType !==
            filters.sourceType
        ) {
          return false
        }

        if (!query) {
          return true
        }

        const searchable =
          [
            artifactDefinitionDisplayName(
              definition.key,
            ),
            definition.key,
            definition.status,
            definition.sourceType,
            definition.currentPublishedVersionNumber
              ?.toString() ??
              '',
          ]
            .join(' ')
            .toLocaleLowerCase()

        return searchable.includes(
          query,
        )
      },
    )
    .sort(
      (left, right) =>
        artifactDefinitionDisplayName(
          left.key,
        ).localeCompare(
          artifactDefinitionDisplayName(
            right.key,
          ),
          undefined,
          {
            sensitivity: 'base',
          },
        ),
    )
}
