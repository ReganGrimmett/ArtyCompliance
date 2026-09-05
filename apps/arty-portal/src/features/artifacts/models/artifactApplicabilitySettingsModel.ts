import type {
  ArtifactApplicabilityDefinition,
  ArtifactApplicabilityValue,
} from '../../../services/api/artifactApplicabilityConfiguration'

export function sortArtifactApplicabilityValues(
  values:
    readonly ArtifactApplicabilityValue[],
) {
  return values
    .slice()
    .sort(
      (left, right) =>
        left.displayOrder -
          right.displayOrder ||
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

export function sortArtifactApplicabilityDefinitions(
  definitions:
    readonly ArtifactApplicabilityDefinition[],
) {
  return definitions
    .slice()
    .sort(
      (left, right) =>
        left.displayOrder -
          right.displayOrder ||
        left.name.localeCompare(
          right.name,
          undefined,
          {
            sensitivity:
              'base',
          },
        ),
    )
    .map(
      definition => ({
        ...definition,
        values:
          sortArtifactApplicabilityValues(
            definition.values,
          ),
      }),
    )
}