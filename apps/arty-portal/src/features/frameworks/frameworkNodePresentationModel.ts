export type FrameworkPresentationNode = {
  canonicalType: string
  displayType: string
}

export function isCmmcFrameworkPresentation(
  code: string,
) {
  return code
    .trim()
    .toUpperCase()
    .startsWith('CMMC')
}

export function frameworkNodePresentationType(
  node: FrameworkPresentationNode,
  cmmc: boolean,
) {
  const displayType =
    node.displayType.trim()

  if (!cmmc) {
    return (
      displayType ||
      node.canonicalType
    )
  }

  if (
    node.canonicalType ===
      'Requirement' ||
    node.canonicalType ===
      'Control'
  ) {
    return 'Control'
  }

  if (
    node.canonicalType ===
      'Objective' ||
    node.canonicalType ===
      'SubObjective'
  ) {
    return 'Objective'
  }

  return (
    displayType ||
    node.canonicalType
  )
}