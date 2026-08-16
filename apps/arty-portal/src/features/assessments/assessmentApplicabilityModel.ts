export type ApplicabilityNode = {
  isAssessable: boolean
  canonicalType: string
}

export function isApplicabilityNode(
  node:
    ApplicabilityNode |
    null |
    undefined,
) {
  return Boolean(
    node?.isAssessable &&
    (
      node.canonicalType ===
        'Control' ||
      node.canonicalType ===
        'Requirement'
    ),
  )
}

export function resolveEffectiveTechnologyIds(
  baselineTechnologyIds:
    readonly string[],
  hasOverride: boolean,
  overrideTechnologyIds:
    readonly string[],
) {
  return hasOverride
    ? [...overrideTechnologyIds]
    : [...baselineTechnologyIds]
}