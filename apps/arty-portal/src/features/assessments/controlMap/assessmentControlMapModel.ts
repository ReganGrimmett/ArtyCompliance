import type {
  AssessmentExecutionNode,
  AssessmentExecutionWorkspace,
} from '../../../services/api/assessmentExecution'

import {
  buildAssessmentRequirementHierarchy,
  getAssessmentRequirementRollup,
  requirementPreparationProgress,
  resolveRequirementStatus,
} from '../requirements/models/assessmentRequirementsExperienceModel'

import { readAssessmentControlMapOpenTasks } from './assessmentControlMapOpenTasks'

export type AssessmentControlMapStatus =
  ReturnType<
    typeof resolveRequirementStatus
  >

export type AssessmentControlMapEvidenceRequest = {
  id: string
  assessmentId: string
  requirementNodeId?:
    | string
    | null
  status: string
  assignedToUserId?:
    | string
    | null
  updatedAtUtc?:
    | string
    | null
}

export type AssessmentControlMapObjective = {
  assessmentFrameworkNodeId: string
  frameworkNodeId: string
  logicalNodeId: string
  controlAssessmentNodeId: string
  familyAssessmentNodeId: string
  code: string
  shortCode: string
  title: string
  sortOrder: number
  status: AssessmentControlMapStatus
  trendingDetermination:
    | string
    | null
  preparationStatuses: string[]
  assignedAssessorUserId:
    | string
    | null
  assessmentMethods: string[]
  findingCount: number
  workItemCount: number
  /** Direct open tasks on this exact Assessment node, not a descendant sum. */
  openWorkItemCount?: number | null
  evidenceRequirementCount: number
  collectedEvidenceCount: number
  updatedAtUtc:
    | string
    | null
}

export type AssessmentControlMapControl = {
  assessmentFrameworkNodeId: string
  frameworkNodeId: string
  logicalNodeId: string
  familyAssessmentNodeId: string
  code: string
  shortCode: string
  title: string
  sortOrder: number
  status: AssessmentControlMapStatus
  progressPercent: number
  objectiveCount: number
  objectiveIds: string[]
  findingCount: number
  workItemCount: number
  /** Direct open tasks on this exact Assessment node, not a descendant sum. */
  openWorkItemCount?: number | null
  evidenceRequirementCount: number
  collectedEvidenceCount: number
  evidenceRequestStatuses: string[]
}

export type AssessmentControlMapFamily = {
  assessmentFrameworkNodeId: string
  frameworkNodeId: string
  logicalNodeId: string
  code: string
  title: string
  sortOrder: number
  status: AssessmentControlMapStatus
  progressPercent: number
  controlCount: number
  objectiveCount: number
  controlIds: string[]
  findingCount: number
  workItemCount: number
  /** Direct open tasks on this exact Assessment node, not a descendant sum. */
  openWorkItemCount?: number | null
  evidenceRequirementCount: number
  collectedEvidenceCount: number
  evidenceRequestStatuses: string[]
}

export type AssessmentControlMapCurrentLocation = {
  assessmentFrameworkNodeId: string
  familyAssessmentNodeId:
    | string
    | null
  controlAssessmentNodeId:
    | string
    | null
  objectiveAssessmentNodeId:
    | string
    | null
}

export type AssessmentControlMapProjection = {
  openTasksAvailable?: boolean
  scope: {
    organizationId: string
    assessmentId: string
    assessmentName: string
    frameworkId: string
    frameworkVersionId: string
    frameworkName: string
    frameworkLevel: string
    frameworkRevision: string
    frameworkSelectionMode:
      'assessment-pinned'
  }
  metrics: {
    familyCount: number
    controlCount: number
    objectiveCount: number
    completionPercent: number
    trendingMetCount: number
    needsEvidenceCount: number
    trendingNotMetCount: number
    inProgressCount: number
    notStartedCount: number
  }
  families:
    AssessmentControlMapFamily[]
  controls:
    AssessmentControlMapControl[]
  objectives:
    AssessmentControlMapObjective[]
  currentLocation:
    AssessmentControlMapCurrentLocation |
    null
}

export type BuildAssessmentControlMapProjectionInput = {
  organizationId: string
  assessmentId: string
  execution:
    AssessmentExecutionWorkspace
  currentAssessmentNodeId?:
    | string
    | null
  openTasksPermitted?: boolean
  evidenceRequests?:
    readonly AssessmentControlMapEvidenceRequest[]
}

function requiredIdentity(
  value:
    | string
    | null
    | undefined,
  label: string,
) {
  const normalized =
    value?.trim() ?? ''

  if (!normalized) {
    throw new Error(
      `${label} is required for the current Assessment Control Map.`,
    )
  }

  return normalized
}

function normalizedType(
  value: string,
) {
  return value
    .trim()
    .toLowerCase()
}

function isFamilyNode(
  node: AssessmentExecutionNode,
) {
  const type =
    normalizedType(
      node.canonicalType,
    )

  return (
    type === 'domain' ||
    type === 'family'
  )
}

function isControlNode(
  node: AssessmentExecutionNode,
) {
  const type =
    normalizedType(
      node.canonicalType,
    )

  return (
    type === 'control' ||
    type === 'requirement'
  )
}

function isObjectiveNode(
  node: AssessmentExecutionNode,
) {
  const type =
    normalizedType(
      node.canonicalType,
    )

  return (
    type === 'objective' ||
    type === 'subobjective'
  )
}

function compareNodes(
  left: AssessmentExecutionNode,
  right: AssessmentExecutionNode,
) {
  return (
    left.sortOrder -
      right.sortOrder ||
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
    )
  )
}

function shortControlCode(
  code: string,
) {
  const trimmed =
    code.trim()

  const cmmcMatch =
    trimmed.match(
      /(?:^|[-\s])(\d+(?:\.\d+){2,})$/,
    )

  return (
    cmmcMatch?.[1] ??
    trimmed
  )
}

function shortObjectiveCode(
  code: string,
) {
  const trimmed =
    code.trim()

  const bracket =
    trimmed.match(
      /(\[[^\]]+\])$/,
    )

  return (
    bracket?.[1] ??
    trimmed
  )
}

function uniqueSorted(
  values:
    readonly (
      | string
      | null
      | undefined
    )[],
) {
  return Array.from(
    new Set(
      values
        .map(
          value =>
            value?.trim() ??
            '',
        )
        .filter(
          Boolean,
        ),
    ),
  ).sort(
    (
      left,
      right,
    ) =>
      left.localeCompare(
        right,
        undefined,
        {
          numeric:
            true,
          sensitivity:
            'base',
        },
      ),
  )
}

function nearestAncestor(
  node:
    AssessmentExecutionNode,
  nodesById:
    ReadonlyMap<
      string,
      AssessmentExecutionNode
    >,
  predicate:
    (
      candidate:
        AssessmentExecutionNode,
    ) => boolean,
) {
  const visited =
    new Set<string>()

  let parentId =
    node.parentAssessmentNodeId

  while (parentId) {
    if (
      visited.has(
        parentId,
      )
    ) {
      throw new Error(
        `Assessment Control Map hierarchy contains a cycle at '${parentId}'.`,
      )
    }

    visited.add(
      parentId,
    )

    const parent =
      nodesById.get(
        parentId,
      )

    if (!parent) {
      throw new Error(
        `Assessment Control Map hierarchy references missing parent '${parentId}'.`,
      )
    }

    if (
      predicate(
        parent,
      )
    ) {
      return parent
    }

    parentId =
      parent.parentAssessmentNodeId
  }

  return null
}

function validateExecutionScope(
  assessmentId: string,
  execution:
    AssessmentExecutionWorkspace,
) {
  if (
    execution.assessmentId !==
    assessmentId
  ) {
    throw new Error(
      'The Control Map execution projection does not belong to the current Assessment.',
    )
  }

  requiredIdentity(
    execution.frameworkId,
    'Current Assessment Framework',
  )

  requiredIdentity(
    execution.frameworkVersionId,
    'Current Assessment Framework Version',
  )

  const nodeIds =
    new Set<string>()

  for (
    const node
    of execution.nodes
  ) {
    const id =
      requiredIdentity(
        node.assessmentFrameworkNodeId,
        'Assessment Framework Node identifier',
      )

    if (
      nodeIds.has(
        id,
      )
    ) {
      throw new Error(
        `Duplicate Assessment Framework Node '${id}' was returned for the current Assessment.`,
      )
    }

    nodeIds.add(
      id,
    )
  }

  for (
    const node
    of execution.nodes
  ) {
    if (
      node.parentAssessmentNodeId &&
      !nodeIds.has(
        node.parentAssessmentNodeId,
      )
    ) {
      throw new Error(
        `Assessment Framework Node '${node.assessmentFrameworkNodeId}' references a parent outside the current Assessment.`,
      )
    }
  }
}

function validateEvidenceScope(
  assessmentId: string,
  evidenceRequests:
    readonly AssessmentControlMapEvidenceRequest[],
  nodesById:
    ReadonlyMap<
      string,
      AssessmentExecutionNode
    >,
) {
  for (
    const request
    of evidenceRequests
  ) {
    if (
      request.assessmentId !==
      assessmentId
    ) {
      throw new Error(
        `Evidence Request '${request.id}' does not belong to the current Assessment.`,
      )
    }

    const requirementNodeId =
      request.requirementNodeId
        ?.trim()

    if (!requirementNodeId) {
      continue
    }

    const requirement =
      nodesById.get(
        requirementNodeId,
      )

    if (
      !requirement ||
      !isControlNode(
        requirement,
      )
    ) {
      throw new Error(
        `Evidence Request '${request.id}' references a Control outside the current Assessment projection.`,
      )
    }
  }
}

function evidenceStatusesForControl(
  controlId: string,
  evidenceRequests:
    readonly AssessmentControlMapEvidenceRequest[],
) {
  return uniqueSorted(
    evidenceRequests
      .filter(
        request =>
          request
            .requirementNodeId ===
          controlId,
      )
      .map(
        request =>
          request.status,
      ),
  )
}

function currentLocation(
  currentAssessmentNodeId:
    | string
    | null
    | undefined,
  nodesById:
    ReadonlyMap<
      string,
      AssessmentExecutionNode
    >,
): AssessmentControlMapCurrentLocation | null {
  const nodeId =
    currentAssessmentNodeId
      ?.trim()

  if (!nodeId) {
    return null
  }

  const node =
    nodesById.get(
      nodeId,
    )

  if (!node) {
    throw new Error(
      'The requested Control Map location is outside the current Assessment.',
    )
  }

  const family =
    isFamilyNode(
      node,
    )
      ? node
      : nearestAncestor(
          node,
          nodesById,
          isFamilyNode,
        )

  const control =
    isControlNode(
      node,
    )
      ? node
      : nearestAncestor(
          node,
          nodesById,
          isControlNode,
        )

  const objective =
    isObjectiveNode(
      node,
    )
      ? node
      : null

  return {
    assessmentFrameworkNodeId:
      node.assessmentFrameworkNodeId,

    familyAssessmentNodeId:
      family
        ?.assessmentFrameworkNodeId ??
      null,

    controlAssessmentNodeId:
      control
        ?.assessmentFrameworkNodeId ??
      null,

    objectiveAssessmentNodeId:
      objective
        ?.assessmentFrameworkNodeId ??
      null,
  }
}

export function buildAssessmentControlMapProjection({
  organizationId,
  assessmentId,
  execution,
  currentAssessmentNodeId,
  evidenceRequests = [],
  openTasksPermitted = false,
}: BuildAssessmentControlMapProjectionInput):
  AssessmentControlMapProjection {
  const currentOrganizationId =
    requiredIdentity(
      organizationId,
      'Target Organization identifier',
    )

  const currentAssessmentId =
    requiredIdentity(
      assessmentId,
      'Current Assessment identifier',
    )

  validateExecutionScope(
    currentAssessmentId,
    execution,
  )

  const frameworkId =
    requiredIdentity(
      execution.frameworkId,
      'Current Assessment Framework',
    )

  const frameworkVersionId =
    requiredIdentity(
      execution.frameworkVersionId,
      'Current Assessment Framework Version',
    )

  const nodes =
    [...execution.nodes]

  const openTasks = readAssessmentControlMapOpenTasks(execution, openTasksPermitted)

  const nodesById =
    new Map(
      nodes.map(
        node => [
          node.assessmentFrameworkNodeId,
          node,
        ],
      ),
    )

  validateEvidenceScope(
    currentAssessmentId,
    evidenceRequests,
    nodesById,
  )

  /*
   * This is the same canonical hierarchy and rollup model consumed by
   * the Assessment Requirements workspace. The Control Map does not
   * invent an independent status/progress calculation.
   */
  const hierarchy =
    buildAssessmentRequirementHierarchy(
      nodes,
    )

  const familyNodes =
    nodes
      .filter(
        isFamilyNode,
      )
      .sort(
        compareNodes,
      )

  const controlNodes =
    nodes
      .filter(
        isControlNode,
      )
      .sort(
        compareNodes,
      )

  const objectiveNodes =
    nodes
      .filter(
        isObjectiveNode,
      )
      .sort(
        compareNodes,
      )

  const controlsByFamily =
    new Map<
      string,
      AssessmentExecutionNode[]
    >()

  const objectivesByControl =
    new Map<
      string,
      AssessmentExecutionNode[]
    >()

  const familyByControl =
    new Map<
      string,
      AssessmentExecutionNode
    >()

  for (
    const control
    of controlNodes
  ) {
    const family =
      nearestAncestor(
        control,
        nodesById,
        isFamilyNode,
      )

    if (!family) {
      throw new Error(
        `Control '${control.code}' does not resolve to a Family or Domain inside the current Assessment.`,
      )
    }

    familyByControl.set(
      control.assessmentFrameworkNodeId,
      family,
    )

    const controls =
      controlsByFamily.get(
        family.assessmentFrameworkNodeId,
      ) ??
      []

    controls.push(
      control,
    )

    controlsByFamily.set(
      family.assessmentFrameworkNodeId,
      controls,
    )
  }

  const controlByObjective =
    new Map<
      string,
      AssessmentExecutionNode
    >()

  const familyByObjective =
    new Map<
      string,
      AssessmentExecutionNode
    >()

  for (
    const objective
    of objectiveNodes
  ) {
    const control =
      nearestAncestor(
        objective,
        nodesById,
        isControlNode,
      )

    const family =
      nearestAncestor(
        objective,
        nodesById,
        isFamilyNode,
      )

    if (
      !control ||
      !family
    ) {
      throw new Error(
        `Objective '${objective.code}' does not resolve to the required current Assessment Family/Control hierarchy.`,
      )
    }

    controlByObjective.set(
      objective.assessmentFrameworkNodeId,
      control,
    )

    familyByObjective.set(
      objective.assessmentFrameworkNodeId,
      family,
    )

    const objectives =
      objectivesByControl.get(
        control.assessmentFrameworkNodeId,
      ) ??
      []

    objectives.push(
      objective,
    )

    objectivesByControl.set(
      control.assessmentFrameworkNodeId,
      objectives,
    )
  }

  const objectives:
    AssessmentControlMapObjective[] =
    objectiveNodes.map(
      node => {
        const control =
          controlByObjective.get(
            node.assessmentFrameworkNodeId,
          )

        const family =
          familyByObjective.get(
            node.assessmentFrameworkNodeId,
          )

        if (
          !control ||
          !family
        ) {
          throw new Error(
            `Objective '${node.code}' lost its current Assessment hierarchy context.`,
          )
        }

        return {
          assessmentFrameworkNodeId:
            node.assessmentFrameworkNodeId,

          frameworkNodeId:
            node.frameworkNodeId,

          logicalNodeId:
            node.logicalNodeId,

          controlAssessmentNodeId:
            control.assessmentFrameworkNodeId,

          familyAssessmentNodeId:
            family.assessmentFrameworkNodeId,

          code:
            node.code,

          shortCode:
            shortObjectiveCode(
              node.code,
            ),

          title:
            node.title,

          sortOrder:
            node.sortOrder,

          status:
            resolveRequirementStatus(
              node,
            ),

          trendingDetermination:
            node.trendingDetermination ??
            null,

          preparationStatuses:
            [
              ...(
                node.preparationStatuses ??
                []
              ),
            ],

          assignedAssessorUserId:
            node.assignedAssessorUserId ??
            null,

          assessmentMethods:
            [
              ...(
                node.assessmentMethods ??
                []
              ),
            ],

          findingCount:
            node.findingCount,

          workItemCount:
            node.workItemCount,

          openWorkItemCount:
            openTasks.counts.get(node.assessmentFrameworkNodeId) ?? null,

          evidenceRequirementCount:
            node.evidenceRequirementCount,

          collectedEvidenceCount:
            node.collectedEvidenceCount,

          updatedAtUtc:
            node.updatedAtUtc ??
            null,
        }
      },
    )

  const controls:
    AssessmentControlMapControl[] =
    controlNodes.map(
      node => {
        const family =
          familyByControl.get(
            node.assessmentFrameworkNodeId,
          )

        if (!family) {
          throw new Error(
            `Control '${node.code}' lost its current Assessment Family context.`,
          )
        }

        const controlObjectives =
          objectivesByControl.get(
            node.assessmentFrameworkNodeId,
          ) ??
          []

        const rollup =
          getAssessmentRequirementRollup(
            hierarchy,
            node,
          )

        return {
          assessmentFrameworkNodeId:
            node.assessmentFrameworkNodeId,

          frameworkNodeId:
            node.frameworkNodeId,

          logicalNodeId:
            node.logicalNodeId,

          familyAssessmentNodeId:
            family.assessmentFrameworkNodeId,

          code:
            node.code,

          shortCode:
            shortControlCode(
              node.code,
            ),

          title:
            node.title,

          sortOrder:
            node.sortOrder,

          status:
            rollup.primaryStatus,

          progressPercent:
            requirementPreparationProgress(
              controlObjectives,
            ),

          objectiveCount:
            controlObjectives.length,

          objectiveIds:
            controlObjectives.map(
              objective =>
                objective
                  .assessmentFrameworkNodeId,
            ),

          findingCount:
            rollup.findingCount,

          workItemCount:
            rollup.workItemCount,

          openWorkItemCount:
            openTasks.counts.get(node.assessmentFrameworkNodeId) ?? null,

          evidenceRequirementCount:
            rollup.evidenceRequirementCount,

          collectedEvidenceCount:
            rollup.collectedEvidenceCount,

          evidenceRequestStatuses:
            evidenceStatusesForControl(
              node.assessmentFrameworkNodeId,
              evidenceRequests,
            ),
        }
      },
    )

  const familyControlsById =
    new Map(
      controls.map(
        control => [
          control.assessmentFrameworkNodeId,
          control,
        ],
      ),
    )

  const families:
    AssessmentControlMapFamily[] =
    familyNodes.map(
      node => {
        const familyControlNodes =
          controlsByFamily.get(
            node.assessmentFrameworkNodeId,
          ) ??
          []

        const familyObjectives =
          objectiveNodes.filter(
            objective =>
              familyByObjective
                .get(
                  objective
                    .assessmentFrameworkNodeId,
                )
                ?.assessmentFrameworkNodeId ===
              node.assessmentFrameworkNodeId,
          )

        const rollup =
          getAssessmentRequirementRollup(
            hierarchy,
            node,
          )

        const controlIds =
          familyControlNodes.map(
            control =>
              control
                .assessmentFrameworkNodeId,
          )

        return {
          assessmentFrameworkNodeId:
            node.assessmentFrameworkNodeId,

          frameworkNodeId:
            node.frameworkNodeId,

          logicalNodeId:
            node.logicalNodeId,

          code:
            node.code,

          title:
            node.title,

          sortOrder:
            node.sortOrder,

          status:
            rollup.primaryStatus,

          progressPercent:
            requirementPreparationProgress(
              familyObjectives,
            ),

          controlCount:
            familyControlNodes.length,

          objectiveCount:
            familyObjectives.length,

          controlIds,

          findingCount:
            rollup.findingCount,

          workItemCount:
            rollup.workItemCount,

          openWorkItemCount:
            openTasks.counts.get(node.assessmentFrameworkNodeId) ?? null,

          evidenceRequirementCount:
            rollup.evidenceRequirementCount,

          collectedEvidenceCount:
            rollup.collectedEvidenceCount,

          evidenceRequestStatuses:
            uniqueSorted(
              controlIds.flatMap(
                controlId =>
                  familyControlIds(
                    controlId,
                    familyControlsById,
                  ),
              ),
            ),
        }
      },
    )

  const trendingMetCount =
    objectives.filter(
      objective =>
        objective.status ===
          'trending-met' ||
        objective.status ===
          'met',
    ).length

  const needsEvidenceCount =
    objectives.filter(
      objective =>
        objective.status ===
        'needs-evidence',
    ).length

  const trendingNotMetCount =
    objectives.filter(
      objective =>
        objective.status ===
          'trending-not-met' ||
        objective.status ===
          'not-met',
    ).length

  const inProgressCount =
    objectives.filter(
      objective =>
        objective.status ===
        'in-progress',
    ).length

  const notStartedCount =
    objectives.filter(
      objective =>
        objective.status ===
          'not-started' ||
        objective.status ===
          'not-applicable',
    ).length

  return {
    openTasksAvailable: openTasks.available,
    scope: {
      organizationId:
        currentOrganizationId,

      assessmentId:
        currentAssessmentId,

      assessmentName:
        execution.assessmentName,

      frameworkId,

      frameworkVersionId,

      frameworkName:
        execution.framework,

      frameworkLevel:
        execution.level,

      frameworkRevision:
        execution.revision,

      /*
       * Current architecture assigns one canonical Framework Version
       * to this Assessment. The UI may display this identity but may
       * not use the global Framework Library as an arbitrary map
       * selector.
       */
      frameworkSelectionMode:
        'assessment-pinned',
    },

    metrics: {
      familyCount:
        families.length,

      controlCount:
        controls.length,

      objectiveCount:
        objectives.length,

      completionPercent:
        execution.progressPercent,

      trendingMetCount,

      needsEvidenceCount,

      trendingNotMetCount,

      inProgressCount,

      notStartedCount,
    },

    families,

    controls,

    objectives,

    currentLocation:
      currentLocation(
        currentAssessmentNodeId,
        nodesById,
      ),
  }
}

function familyControlIds(
  controlId: string,
  controlsById:
    ReadonlyMap<
      string,
      AssessmentControlMapControl
    >,
) {
  return (
    controlsById.get(
      controlId,
    )
      ?.evidenceRequestStatuses ??
    []
  )
}
