export type ArtifactInventorySortDirection =
  'asc' |
  'desc'

export type ArtifactInventorySortField =
  'name' |
  'artifactType' |
  'framework' |
  'objectiveMappingCount' |
  'assessmentUseCount' |
  'collectionMethod' |
  'lastUpdated' |
  'status'

export type ArtifactAssessmentUsageFilter =
  'used' |
  'unused'

export type ArtifactUpdatedRange =
  '7d' |
  '30d' |
  '90d'

export type ArtifactApplicabilityFilterSelections =
  Record<
    string,
    string[]
  >

export type OrganizationArtifactFilters = {
  status?: string
  artifactType?: string
  framework?: string
  collectionType?: string
  assessmentsUsing?:
    ArtifactAssessmentUsageFilter
  updatedRange?: ArtifactUpdatedRange
  sourceType?: string
  applicability?:
    ArtifactApplicabilityFilterSelections
}

export type ArtifactInventoryFilterOptions = {
  statuses: string[]
  artifactTypes: string[]
  frameworks: string[]
  collectionTypes: string[]
}

export type ArtifactInventoryFilters = {
  search: string
  status: string[]
  sourceType: string[]
}

export type ArtifactInventorySort = {
  field:
    ArtifactInventorySortField
  direction:
    ArtifactInventorySortDirection
}

export const emptyOrganizationArtifactFilters:
  OrganizationArtifactFilters = {}

export const emptyArtifactInventoryFilters:
  ArtifactInventoryFilters = {
    search:
      '',
    status:
      [],
    sourceType:
      [],
  }

export const defaultArtifactInventorySort:
  ArtifactInventorySort = {
    field:
      'name',
    direction:
      'asc',
  }

export function setArtifactApplicabilityFilter(
  filters:
    OrganizationArtifactFilters,
  definitionStableKey: string,
  valueStableKeys:
    readonly string[],
): OrganizationArtifactFilters {
  const normalizedDefinition =
    definitionStableKey
      .trim()
      .toLowerCase()

  if (!normalizedDefinition) {
    return filters
  }

  const normalizedValues =
    Array.from(
      new Set(
        valueStableKeys
          .map(
            value =>
              value
                .trim()
                .toLowerCase(),
          )
          .filter(Boolean),
      ),
    )
      .sort()

  const applicability = {
    ...(
      filters.applicability ??
      {}
    ),
  }

  if (
    normalizedValues.length ===
    0
  ) {
    delete applicability[
      normalizedDefinition
    ]
  } else {
    applicability[
      normalizedDefinition
    ] =
      normalizedValues
  }

  const withoutApplicability = {
    ...filters,
  }

  delete withoutApplicability.applicability

  if (
    Object.keys(
      applicability,
    ).length ===
    0
  ) {
    return withoutApplicability
  }

  return {
    ...withoutApplicability,
    applicability,
  }
}

export function buildArtifactApplicabilityFilterTokens(
  filters:
    OrganizationArtifactFilters,
) {
  return Object
    .entries(
      filters.applicability ??
      {},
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
    .flatMap(
      (
        [
          definitionStableKey,
          valueStableKeys,
        ],
      ) =>
        valueStableKeys
          .slice()
          .sort()
          .map(
            valueStableKey =>
              `${definitionStableKey}:${valueStableKey}`,
          ),
    )
}
