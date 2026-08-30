import type {
  AssessmentExecutionNode,
} from '../../../../services/api/assessmentExecution'


export type AssessmentRequirementHierarchyLevel =
  | 'domains'
  | 'controls'
  | 'objectives'
  | 'objective'


export type AssessmentRequirementNodeKind =
  | 'domain'
  | 'control'
  | 'objective'
  | 'other'


export type AssessmentRequirementViewMode =
  | 'cards'
  | 'table'


export type AssessmentRequirementCardSize =
  | 'small'
  | 'medium'
  | 'large'


export type AssessmentRequirementSort =
  | 'framework'
  | 'name'
  | 'progress'


export type AssessmentRequirementStatusKey =
  | 'not-started'
  | 'in-progress'
  | 'needs-evidence'
  | 'trending-met'
  | 'trending-not-met'
  | 'met'
  | 'not-met'
  | 'not-applicable'


export type AssessmentRequirementStatusFilter =
  | 'all'
  | 'not-started'
  | 'in-progress'
  | 'needs-evidence'
  | 'trending-met'
  | 'trending-not-met'


export interface AssessmentRequirementStatusCounts {
  notStarted: number
  inProgress: number
  needsEvidence: number
  trendingMet: number
  trendingNotMet: number
  met: number
  notMet: number
  notApplicable: number
}


export interface AssessmentRequirementRollup {
  controlCount: number
  objectiveCount: number
  assessedObjectiveCount: number
  progressPercent: number
  evidenceRequirementCount: number
  collectedEvidenceCount: number
  findingCount: number
  workItemCount: number
  primaryStatus: AssessmentRequirementStatusKey
  statuses: AssessmentRequirementStatusCounts
}


export interface AssessmentRequirementHierarchyItem {
  node: AssessmentExecutionNode
  rollup: AssessmentRequirementRollup
}


export interface AssessmentRequirementHierarchy {
  domains: AssessmentExecutionNode[]
  controlsByDomainId:
    Map<string, AssessmentExecutionNode[]>
  objectivesByControlId:
    Map<string, AssessmentExecutionNode[]>
  domainByControlId:
    Map<string, string>
  controlByObjectiveId:
    Map<string, string>
  nodeById:
    Map<string, AssessmentExecutionNode>
  childrenById:
    Map<string, AssessmentExecutionNode[]>
}


export interface AssessmentRequirementSelection {
  domainId: string | null
  controlId: string | null
  objectiveId: string | null
}


function normalizedTypeToken(
  node: AssessmentExecutionNode,
) {
  return `${node.canonicalType} ${node.displayType}`
    .trim()
    .toLowerCase()
    .replace(
      /[^a-z0-9]+/g,
      ' ',
    )
}


export function resolveRequirementNodeKind(
  node: AssessmentExecutionNode,
): AssessmentRequirementNodeKind {
  const token =
    normalizedTypeToken(
      node,
    )

  if (
    token.includes(
      'objective',
    )
  ) {
    return 'objective'
  }

  if (
    token.includes(
      'domain',
    ) ||
    token.includes(
      'family',
    )
  ) {
    return 'domain'
  }

  if (
    token.includes(
      'control',
    ) ||
    token.includes(
      'requirement',
    ) ||
    token.includes(
      'practice',
    )
  ) {
    return 'control'
  }

  return 'other'
}


function nodeSort(
  left: AssessmentExecutionNode,
  right: AssessmentExecutionNode,
) {
  if (
    left.sortOrder !==
    right.sortOrder
  ) {
    return (
      left.sortOrder -
      right.sortOrder
    )
  }

  return left.code.localeCompare(
    right.code,
    undefined,
    {
      numeric:
        true,
    },
  )
}


function walkDescendants(
  rootId: string,
  childrenById:
    Map<string, AssessmentExecutionNode[]>,
) {
  const result:
    AssessmentExecutionNode[] =
      []

  const visited =
    new Set<string>()

  const visit =
    (
      parentId:
        string,
    ) => {
      const children =
        childrenById.get(
          parentId,
        ) ?? []

      children.forEach(
        child => {
          const childId =
            child.assessmentFrameworkNodeId

          if (
            visited.has(
              childId,
            )
          ) {
            return
          }

          visited.add(
            childId,
          )

          result.push(
            child,
          )

          visit(
            childId,
          )
        },
      )
    }

  visit(
    rootId,
  )

  return result
}


export function buildAssessmentRequirementHierarchy(
  nodes:
    AssessmentExecutionNode[],
): AssessmentRequirementHierarchy {
  const nodeById =
    new Map<
      string,
      AssessmentExecutionNode
    >()

  const childrenById =
    new Map<
      string,
      AssessmentExecutionNode[]
    >()

  nodes.forEach(
    node => {
      nodeById.set(
        node.assessmentFrameworkNodeId,
        node,
      )
    },
  )

  nodes.forEach(
    node => {
      const parentId =
        node.parentAssessmentNodeId

      if (
        !parentId
      ) {
        return
      }

      const current =
        childrenById.get(
          parentId,
        ) ?? []

      current.push(
        node,
      )

      current.sort(
        nodeSort,
      )

      childrenById.set(
        parentId,
        current,
      )
    },
  )

  const explicitDomains =
    nodes
      .filter(
        node =>
          resolveRequirementNodeKind(
            node,
          ) ===
          'domain',
      )
      .sort(
        nodeSort,
      )

  const domains =
    (
      explicitDomains.length >
      0
    )
      ? explicitDomains
      : nodes
          .filter(
            node =>
              !node
                .parentAssessmentNodeId,
          )
          .sort(
            nodeSort,
          )

  const controlsByDomainId =
    new Map<
      string,
      AssessmentExecutionNode[]
    >()

  const objectivesByControlId =
    new Map<
      string,
      AssessmentExecutionNode[]
    >()

  const domainByControlId =
    new Map<
      string,
      string
    >()

  const controlByObjectiveId =
    new Map<
      string,
      string
    >()

  domains.forEach(
    domain => {
      const domainId =
        domain
          .assessmentFrameworkNodeId

      const directChildren =
        childrenById.get(
          domainId,
        ) ?? []

      const descendants =
        walkDescendants(
          domainId,
          childrenById,
        )

      let controls =
        directChildren.filter(
          node =>
            resolveRequirementNodeKind(
              node,
            ) ===
            'control',
        )

      if (
        controls.length ===
        0
      ) {
        controls =
          descendants.filter(
            node =>
              resolveRequirementNodeKind(
                node,
              ) ===
              'control',
          )
      }

      if (
        controls.length ===
        0
      ) {
        controls =
          directChildren.filter(
            node =>
              resolveRequirementNodeKind(
                node,
              ) !==
              'objective',
          )
      }

      controls =
        [
          ...new Map(
            controls.map(
              node => [
                node
                  .assessmentFrameworkNodeId,
                node,
              ],
            ),
          ).values(),
        ].sort(
          nodeSort,
        )

      controlsByDomainId.set(
        domainId,
        controls,
      )

      controls.forEach(
        control => {
          const controlId =
            control
              .assessmentFrameworkNodeId

          domainByControlId.set(
            controlId,
            domainId,
          )

          const controlChildren =
            childrenById.get(
              controlId,
            ) ?? []

          const controlDescendants =
            walkDescendants(
              controlId,
              childrenById,
            )

          let objectives =
            controlChildren.filter(
              node =>
                resolveRequirementNodeKind(
                  node,
                ) ===
                'objective',
            )

          if (
            objectives.length ===
            0
          ) {
            objectives =
              controlDescendants.filter(
                node =>
                  resolveRequirementNodeKind(
                    node,
                  ) ===
                  'objective',
              )
          }

          if (
            objectives.length ===
            0
          ) {
            objectives =
              controlChildren
          }

          objectives =
            [
              ...new Map(
                objectives.map(
                  node => [
                    node
                      .assessmentFrameworkNodeId,
                    node,
                  ],
                ),
              ).values(),
            ].sort(
              nodeSort,
            )

          objectivesByControlId.set(
            controlId,
            objectives,
          )

          objectives.forEach(
            objective => {
              controlByObjectiveId.set(
                objective
                  .assessmentFrameworkNodeId,
                controlId,
              )
            },
          )
        },
      )
    },
  )

  return {
    domains,
    controlsByDomainId,
    objectivesByControlId,
    domainByControlId,
    controlByObjectiveId,
    nodeById,
    childrenById,
  }
}


function normalizedState(
  value:
    string |
    null |
    undefined,
) {
  return (
    value ?? ''
  )
    .trim()
    .toLowerCase()
    .replace(
      /[^a-z0-9]+/g,
      '',
    )
}


export function isRequirementPreparationComplete(
  node:
    AssessmentExecutionNode,
) {
  const statuses =
    (
      node.preparationStatuses ??
      []
    )
      .map(
        normalizedState,
      )
      .filter(
        Boolean,
      )

  return (
    statuses.length ===
      1 &&
    statuses[0] ===
      'complete'
  )
}


export function requirementPreparationProgress(
  nodes:
    AssessmentExecutionNode[],
) {
  if (
    nodes.length ===
    0
  ) {
    return 0
  }

  const completeCount =
    nodes.filter(
      isRequirementPreparationComplete,
    ).length

  return Math.round(
    (
      completeCount /
      nodes.length
    ) *
      100,
  )
}


export function resolveRequirementStatus(
  node:
    AssessmentExecutionNode,
): AssessmentRequirementStatusKey {
  /*
   * Formal determination is authoritative final truth.
   * Trending is preparation/preliminary state and must never
   * mask a formal C3PAO determination once one exists.
   */
  const determination =
    normalizedState(
      node.determination,
    )

  if (
    determination ===
      'notapplicable' ||
    determination ===
      'na'
  ) {
    return 'not-applicable'
  }

  if (
    determination ===
      'notmet'
  ) {
    return 'not-met'
  }

  if (
    determination ===
      'met'
  ) {
    return 'met'
  }

  const trending =
    normalizedState(
      node.trendingDetermination,
    )

  if (
    trending ===
      'notapplicable'
  ) {
    return 'not-applicable'
  }

  if (
    trending ===
      'notmet'
  ) {
    return 'trending-not-met'
  }

  if (
    trending ===
      'met'
  ) {
    return 'trending-met'
  }

  const preparationStatuses =
    (
      node.preparationStatuses ??
      []
    )
      .map(
        normalizedState,
      )
      .filter(
        Boolean,
      )

  if (
    preparationStatuses.length >
      0
  ) {
    return isRequirementPreparationComplete(
      node,
    )
      ? 'in-progress'
      : 'needs-evidence'
  }

  /*
   * Legacy state remains read-compatible only.
   * It is not the authoritative preparation model.
   */
  const states = [
    node.evaluationState,
    node.workflowState,
  ].map(
    normalizedState,
  )

  if (
    states.includes(
      'trendingnotmet',
    )
  ) {
    return 'trending-not-met'
  }

  if (
    states.includes(
      'needsevidence',
    )
  ) {
    return 'needs-evidence'
  }

  if (
    states.includes(
      'trendingmet',
    )
  ) {
    return 'trending-met'
  }

  if (
    states.some(
      state =>
        state ===
          'inprogress' ||
        state ===
          'started' ||
        state ===
          'active',
    )
  ) {
    return 'in-progress'
  }

  return 'not-started'
}

export function requirementStatusLabel(
  status:
    AssessmentRequirementStatusKey,
) {
  const labels:
    Record<
      AssessmentRequirementStatusKey,
      string
    > = {
      'not-started':
        'Not Started',
      'in-progress':
        'In Progress',
      'needs-evidence':
        'Needs Evidence',
      'trending-met':
        'Trending Met',
      'trending-not-met':
        'Trending Not Met',
      'met':
        'Met',
      'not-met':
        'Not Met',
      'not-applicable':
        'N/A',
    }

  return labels[
    status
  ]
}


function emptyStatusCounts():
AssessmentRequirementStatusCounts {
  return {
    notStarted:
      0,
    inProgress:
      0,
    needsEvidence:
      0,
    trendingMet:
      0,
    trendingNotMet:
      0,
    met:
      0,
    notMet:
      0,
    notApplicable:
      0,
  }
}


function incrementStatus(
  counts:
    AssessmentRequirementStatusCounts,
  status:
    AssessmentRequirementStatusKey,
) {
  switch (
    status
  ) {
    case 'not-started':
      counts.notStarted +=
        1
      break

    case 'in-progress':
      counts.inProgress +=
        1
      break

    case 'needs-evidence':
      counts.needsEvidence +=
        1
      break

    case 'trending-met':
      counts.trendingMet +=
        1
      break

    case 'trending-not-met':
      counts.trendingNotMet +=
        1
      break

    case 'met':
      counts.met +=
        1
      break

    case 'not-met':
      counts.notMet +=
        1
      break

    case 'not-applicable':
      counts.notApplicable +=
        1
      break
  }
}


function primaryStatus(
  counts:
    AssessmentRequirementStatusCounts,
  fallback:
    AssessmentRequirementStatusKey,
) {
  if (
    counts.notMet >
      0 ||
    counts.trendingNotMet >
      0
  ) {
    return 'trending-not-met'
  }

  if (
    counts.needsEvidence >
    0
  ) {
    return 'needs-evidence'
  }

  if (
    counts.inProgress >
    0
  ) {
    return 'in-progress'
  }

  if (
    counts.trendingMet >
      0 ||
    counts.met >
      0
  ) {
    return 'trending-met'
  }

  return fallback
}


function objectiveNodesFor(
  hierarchy:
    AssessmentRequirementHierarchy,
  node:
    AssessmentExecutionNode,
) {
  const nodeId =
    node
      .assessmentFrameworkNodeId

  const kind =
    resolveRequirementNodeKind(
      node,
    )

  if (
    kind ===
    'objective'
  ) {
    return [
      node,
    ]
  }

  if (
    kind ===
    'control'
  ) {
    return (
      hierarchy
        .objectivesByControlId
        .get(
          nodeId,
        ) ?? []
    )
  }

  if (
    kind ===
    'domain'
  ) {
    const controls =
      hierarchy
        .controlsByDomainId
        .get(
          nodeId,
        ) ?? []

    return controls.flatMap(
      control =>
        hierarchy
          .objectivesByControlId
          .get(
            control
              .assessmentFrameworkNodeId,
          ) ?? [],
    )
  }

  const descendants =
    walkDescendants(
      nodeId,
      hierarchy
        .childrenById,
    )

  const objectives =
    descendants.filter(
      descendant =>
        resolveRequirementNodeKind(
          descendant,
        ) ===
        'objective',
    )

  return (
    objectives.length >
      0
  )
    ? objectives
    : descendants.filter(
        descendant =>
          !hierarchy
            .childrenById
            .has(
              descendant
                .assessmentFrameworkNodeId,
            ),
      )
}


export function getAssessmentRequirementRollup(
  hierarchy:
    AssessmentRequirementHierarchy,
  node:
    AssessmentExecutionNode,
): AssessmentRequirementRollup {
  const nodeId =
    node
      .assessmentFrameworkNodeId

  const objectives =
    objectiveNodesFor(
      hierarchy,
      node,
    )

  const statuses =
    emptyStatusCounts()

  let assessedObjectiveCount =
    0

  let evidenceRequirementCount =
    0

  let collectedEvidenceCount =
    0

  let findingCount =
    0

  let workItemCount =
    0

  objectives.forEach(
    objective => {
      const status =
        resolveRequirementStatus(
          objective,
        )

      incrementStatus(
        statuses,
        status,
      )
    if (
      isRequirementPreparationComplete(
        objective,
      )
    ) {
      assessedObjectiveCount +=
        1
    }

      evidenceRequirementCount +=
        objective
          .evidenceRequirementCount

      collectedEvidenceCount +=
        objective
          .collectedEvidenceCount

      findingCount +=
        objective
          .findingCount

      workItemCount +=
        objective
          .workItemCount
    },
  )

  const objectiveCount =
    objectives.length

  const progressPercent =
    objectiveCount ===
    0
      ? (
          isRequirementPreparationComplete(
            node,
          )
            ? 100
            : 0
        )
      : requirementPreparationProgress(
          objectives,
        )

  return {
    controlCount:
      hierarchy
        .controlsByDomainId
        .get(
          nodeId,
        )
        ?.length ??
      (
        resolveRequirementNodeKind(
          node,
        ) ===
        'control'
          ? 1
          : 0
      ),
    objectiveCount,
    assessedObjectiveCount,
    progressPercent,
    evidenceRequirementCount,
    collectedEvidenceCount,
    findingCount,
    workItemCount,
    primaryStatus:
      primaryStatus(
        statuses,
        resolveRequirementStatus(
          node,
        ),
      ),
    statuses,
  }
}


function statusFilterCount(
  rollup:
    AssessmentRequirementRollup,
  filter:
    AssessmentRequirementStatusFilter,
) {
  switch (
    filter
  ) {
    case 'not-started':
      return rollup
        .statuses
        .notStarted

    case 'in-progress':
      return rollup
        .statuses
        .inProgress

    case 'needs-evidence':
      return rollup
        .statuses
        .needsEvidence

    case 'trending-met':
      return (
        rollup
          .statuses
          .trendingMet +
        rollup
          .statuses
          .met
      )

    case 'trending-not-met':
      return (
        rollup
          .statuses
          .trendingNotMet +
        rollup
          .statuses
          .notMet
      )

    case 'all':
      return 1
  }
}


export function filterAndSortAssessmentRequirementItems(
  hierarchy:
    AssessmentRequirementHierarchy,
  nodes:
    AssessmentExecutionNode[],
  options: {
    search: string
    status:
      AssessmentRequirementStatusFilter
    sort:
      AssessmentRequirementSort
  },
): AssessmentRequirementHierarchyItem[] {
  const search =
    options.search
      .trim()
      .toLowerCase()

  const result =
    nodes
      .map(
        node => ({
          node,
          rollup:
            getAssessmentRequirementRollup(
              hierarchy,
              node,
            ),
        }),
      )
      .filter(
        item => {
          const matchesSearch =
            search.length ===
              0 ||
            item
              .node
              .code
              .toLowerCase()
              .includes(
                search,
              ) ||
            item
              .node
              .title
              .toLowerCase()
              .includes(
                search,
              )

          const matchesStatus =
            options.status ===
              'all' ||
            statusFilterCount(
              item.rollup,
              options.status,
            ) >
              0

          return (
            matchesSearch &&
            matchesStatus
          )
        },
      )

  result.sort(
    (
      left,
      right,
    ) => {
      if (
        options.sort ===
        'name'
      ) {
        return left
          .node
          .title
          .localeCompare(
            right
              .node
              .title,
          )
      }

      if (
        options.sort ===
        'progress'
      ) {
        return (
          right
            .rollup
            .progressPercent -
          left
            .rollup
            .progressPercent
        )
      }

      return nodeSort(
        left.node,
        right.node,
      )
    },
  )

  return result
}


export function normalizeAssessmentRequirementSelection(
  hierarchy:
    AssessmentRequirementHierarchy,
  selection:
    AssessmentRequirementSelection,
): AssessmentRequirementSelection {
  let domainId =
    selection.domainId

  let controlId =
    selection.controlId

  let objectiveId =
    selection.objectiveId

  if (
    objectiveId &&
    !hierarchy
      .nodeById
      .has(
        objectiveId,
      )
  ) {
    objectiveId =
      null
  }

  if (
    objectiveId
  ) {
    const resolvedControlId =
      hierarchy
        .controlByObjectiveId
        .get(
          objectiveId,
        )

    if (
      !resolvedControlId
    ) {
      objectiveId =
        null
    } else {
      controlId =
        resolvedControlId
    }
  }

  if (
    controlId &&
    !hierarchy
      .nodeById
      .has(
        controlId,
      )
  ) {
    controlId =
      null

    objectiveId =
      null
  }

  if (
    controlId
  ) {
    const resolvedDomainId =
      hierarchy
        .domainByControlId
        .get(
          controlId,
        )

    if (
      !resolvedDomainId
    ) {
      controlId =
        null

      objectiveId =
        null
    } else {
      domainId =
        resolvedDomainId
    }
  }

  if (
    domainId &&
    !hierarchy
      .domains
      .some(
        domain =>
          domain
            .assessmentFrameworkNodeId ===
          domainId,
      )
  ) {
    domainId =
      null

    controlId =
      null

    objectiveId =
      null
  }

  return {
    domainId,
    controlId,
    objectiveId,
  }
}


export function resolveAssessmentRequirementLevel(
  selection:
    AssessmentRequirementSelection,
): AssessmentRequirementHierarchyLevel {
  if (
    selection.objectiveId
  ) {
    return 'objective'
  }

  if (
    selection.controlId
  ) {
    return 'objectives'
  }

  if (
    selection.domainId
  ) {
    return 'controls'
  }

  return 'domains'
}