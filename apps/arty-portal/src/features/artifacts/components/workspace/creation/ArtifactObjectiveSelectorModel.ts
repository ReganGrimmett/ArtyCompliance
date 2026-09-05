import type {
  FrameworkNode,
  FrameworkVersionDetail,
} from '../../../../../services/api/frameworks'

export type ArtifactFrameworkOption = {
  id: string
  name: string
  versionId: string | null
  versionLabel: string | null
}

export type ArtifactObjectiveOption = {
  id: string
  frameworkNodeId: string
  code: string
  title: string
  controlCode: string | null
  controlTitle: string | null
  domainTitle: string | null
  frameworkVersionId: string
}

function ancestorsOf(
  node: FrameworkNode,
  nodesById:
    ReadonlyMap<string, FrameworkNode>,
) {
  const ancestors:
    FrameworkNode[] =
    []

  const visited =
    new Set<string>()

  let parentId =
    node.parentNodeId

  while (
    parentId &&
    !visited.has(
      parentId,
    )
  ) {
    visited.add(
      parentId,
    )

    const parent =
      nodesById.get(
        parentId,
      )

    if (!parent) {
      break
    }

    ancestors.push(
      parent,
    )

    parentId =
      parent.parentNodeId
  }

  return ancestors
}

function isControlContext(
  node: FrameworkNode,
) {
  return (
    node.canonicalType ===
      'Control' ||
    node.canonicalType ===
      'Requirement'
  )
}

function isDomainContext(
  node: FrameworkNode,
) {
  return (
    node.canonicalType ===
      'Domain' ||
    node.canonicalType ===
      'Family'
  )
}

export function flattenFrameworkObjectives(
  version:
    FrameworkVersionDetail,
): ArtifactObjectiveOption[] {
  const nodesById =
    new Map(
      version.nodes.map(
        node => [
          node.id,
          node,
        ],
      ),
    )

  return version.nodes
    .filter(
      node =>
        (
          node.canonicalType ===
            'Objective' ||
          node.canonicalType ===
            'SubObjective'
        ) &&
        Boolean(
          node.logicalNodeId,
        ),
    )
    .map(
      node => {
        const ancestors =
          ancestorsOf(
            node,
            nodesById,
          )

        const control =
          ancestors.find(
            isControlContext,
          ) ??
          null

        const domain =
          ancestors.find(
            isDomainContext,
          ) ??
          null

        return {
          /*
           * Stable logical identity is the value that
           * survives framework version replacement.
           */
          id:
            node.logicalNodeId,

          frameworkNodeId:
            node.id,

          code:
            node.code,

          title:
            node.title,

          controlCode:
            control?.code ??
            null,

          controlTitle:
            control?.title ??
            null,

          domainTitle:
            domain?.title ??
            null,

          frameworkVersionId:
            version.id,
        }
      },
    )
    .sort(
      (left, right) =>
        left.code.localeCompare(
          right.code,
          undefined,
          {
            numeric:
              true,
            sensitivity:
              'base',
          },
        ) ||
        left.title.localeCompare(
          right.title,
          undefined,
          {
            sensitivity:
              'base',
          },
        ),
    )
}
