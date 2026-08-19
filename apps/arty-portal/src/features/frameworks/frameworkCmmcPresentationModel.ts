import type {
  FrameworkDetail,
  FrameworkNodeInput,
  FrameworkVersionDetail,
  FrameworkVersionSummary,
} from '../../services/api/frameworks'

export type FrameworkNodeCounts = {
  domains: number
  controls: number
  objectives: number
  other: number
}

export function isCmmcFramework(
  code: string,
) {
  return code
    .trim()
    .toUpperCase()
    .startsWith('CMMC-')
}

export function hasAssessmentObjectives(
  version: FrameworkVersionDetail,
) {
  return version.nodes.some(
    node =>
      node.canonicalType ===
        'Objective' ||
      node.canonicalType ===
        'SubObjective',
  )
}

function versionTimestamp(
  version: FrameworkVersionSummary,
) {
  const value =
    version.publishedAtUtc ??
    version.createdAtUtc

  const timestamp =
    Date.parse(value)

  return Number.isNaN(timestamp)
    ? 0
    : timestamp
}

export function orderedFrameworkVersions(
  framework: FrameworkDetail,
) {
  const currentId =
    framework.currentPublishedVersionId

  return framework.versions
    .slice()
    .sort(
      (left, right) => {
        if (
          left.id === currentId &&
          right.id !== currentId
        ) {
          return -1
        }

        if (
          right.id === currentId &&
          left.id !== currentId
        ) {
          return 1
        }

        const leftPublished =
          left.status === 'Published'

        const rightPublished =
          right.status === 'Published'

        if (
          leftPublished &&
          !rightPublished
        ) {
          return -1
        }

        if (
          rightPublished &&
          !leftPublished
        ) {
          return 1
        }

        return (
          versionTimestamp(right) -
          versionTimestamp(left)
        )
      },
    )
}

export async function
resolvePreferredFrameworkVersion(
  framework: FrameworkDetail,
  loadVersion:
    (
      versionId: string,
    ) =>
      Promise<FrameworkVersionDetail>,
) {
  const candidates =
    orderedFrameworkVersions(
      framework,
    )

  if (candidates.length === 0) {
    return null
  }

  const cmmc =
    isCmmcFramework(
      framework.code,
    )

  let first:
    FrameworkVersionDetail | null =
      null

  for (const candidate of candidates) {
    const version =
      await loadVersion(
        candidate.id,
      )

    first ??= version

    if (
      !cmmc ||
      hasAssessmentObjectives(
        version,
      )
    ) {
      return version
    }
  }

  throw new Error(
    `Framework ${framework.code} does not contain an objective-bearing published baseline. Run the built-in CMMC synchronization before using this framework.`,
  )
}

export function summarizeFrameworkNodes(
  nodes:
    readonly FrameworkNodeInput[],
): FrameworkNodeCounts {
  let domains = 0
  let controls = 0
  let objectives = 0
  let other = 0

  for (const node of nodes) {
    switch (
      node.canonicalType
    ) {
      case 'Domain':
      case 'Family':
        domains += 1
        break

      case 'Control':
      case 'Requirement':
        controls += 1
        break

      case 'Objective':
      case 'SubObjective':
        objectives += 1
        break

      default:
        other += 1
        break
    }
  }

  return {
    domains,
    controls,
    objectives,
    other,
  }
}

export function frameworkNodeIndent(
  depth: number,
) {
  return Math.max(
    0,
    Math.min(
      depth,
      4,
    ),
  ) * 3
}

export function frameworkNodeLabel(
  node:
    Pick<
      FrameworkNodeInput,
      | 'canonicalType'
      | 'code'
      | 'title'
    >,
) {
  let code =
    node.code.trim()

  if (
    node.canonicalType ===
      'Objective' ||
    node.canonicalType ===
      'SubObjective'
  ) {
    const suffix =
      code.match(
        /\[[^\]]+\]$/,
      )

    if (suffix) {
      code =
        suffix[0]
    }
  }

  return [
    code,
    node.title.trim(),
  ]
    .filter(Boolean)
    .join(' - ') ||
    'Framework node'
}
