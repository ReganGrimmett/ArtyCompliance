import type {
  ArtifactApplicabilityDefinition,
} from '../../../services/api/artifactApplicabilityConfiguration'

import type {
  OrganizationArtifactApplicabilitySelection,
  OrganizationArtifactApplicabilitySelectionInput,
} from '../../../services/api/organizationArtifacts'

export type OrganizationArtifactApplicabilityDraft =
  Record<
    string,
    string[]
  >

export function createOrganizationArtifactApplicabilityDraft(
  selections:
    readonly OrganizationArtifactApplicabilitySelection[],
): OrganizationArtifactApplicabilityDraft {
  return Object.fromEntries(
    selections.map(
      selection => [
        selection.definitionId,
        selection.values.map(
          value =>
            value.valueId,
        ),
      ],
    ),
  )
}

export function setOrganizationArtifactApplicabilitySelection(
  draft:
    OrganizationArtifactApplicabilityDraft,
  definitionId: string,
  valueIds:
    readonly string[],
): OrganizationArtifactApplicabilityDraft {
  const normalized =
    Array.from(
      new Set(
        valueIds
          .map(
            value =>
              value.trim(),
          )
          .filter(Boolean),
      ),
    )
      .sort()

  const next = {
    ...draft,
  }

  if (
    normalized.length ===
    0
  ) {
    delete next[
      definitionId
    ]

    return next
  }

  next[
    definitionId
  ] =
    normalized

  return next
}

export function buildOrganizationArtifactApplicabilitySelectionInputs(
  draft:
    OrganizationArtifactApplicabilityDraft,
): OrganizationArtifactApplicabilitySelectionInput[] {
  return Object
    .entries(
      draft,
    )
    .filter(
      (
        [
          definitionId,
          valueIds,
        ],
      ) =>
        Boolean(
          definitionId.trim(),
        ) &&
        valueIds.length >
          0,
    )
    .sort(
      (
        [left],
        [right],
      ) =>
        left.localeCompare(
          right,
        ),
    )
    .map(
      (
        [
          definitionId,
          valueIds,
        ],
      ) => ({
        definitionId,
        valueIds:
          valueIds
            .slice()
            .sort(),
      }),
    )
}

export function countUnavailableArtifactApplicabilitySelections(
  selections:
    readonly OrganizationArtifactApplicabilitySelection[],
  definitions:
    readonly ArtifactApplicabilityDefinition[],
) {
  const availableDefinitions =
    new Map(
      definitions
        .filter(
          definition =>
            definition.isActive &&
            !definition.isArchived,
        )
        .map(
          definition => [
            definition.id,
            definition,
          ],
        ),
    )

  let unavailable =
    0

  for (
    const selection
    of selections
  ) {
    const definition =
      availableDefinitions.get(
        selection.definitionId,
      )

    if (!definition) {
      unavailable +=
        selection.values.length

      continue
    }

    const availableValueIds =
      new Set(
        definition.values
          .filter(
            value =>
              value.isActive &&
              !value.isArchived,
          )
          .map(
            value =>
              value.id,
          ),
      )

    unavailable +=
      selection.values.filter(
        value =>
          !availableValueIds.has(
            value.valueId,
          ),
      ).length
  }

  return unavailable
}
