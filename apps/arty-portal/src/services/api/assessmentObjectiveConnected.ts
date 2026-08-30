import {
  apiClient,
} from './client'

export type AssessmentObjectiveConnectedSection<T> = {
  canView: boolean
  items: T[]
}

export type AssessmentObjectiveArtifactProjection = {
  relationshipId: string
  assessmentArtifactRequirementId: string
  artifactId: string | null
  name: string
  artifactType: string
  relationshipType: string
  referenceMode: string
  isCollected: boolean
  versionNumber: number | null
  status: string
  source: string | null
  createdBy: string | null
  collectionDateUtc: string | null
  updatedAtUtc: string | null
}

export type AssessmentObjectiveDocumentProjection = {
  mappingId: string
  managedDocumentId: string
  managedDocumentVersionId: string | null
  title: string
  documentType: string
  ownerOrganizationId: string | null
  versionNumber: number | null
  workflowState: string
  relationshipType: string
  targetStableKey: string | null
  pageStart: number | null
  pageEnd: number | null
  sectionAnchor: string | null
  bindingMode: string
  updatedAtUtc: string | null
  concurrencyToken: string
}

export type AssessmentObjectiveFindingProjection = {
  findingId: string
  referenceCode: string
  findingTypeKey: string
  title: string
  statement: string
  severityKey: string | null
  lifecycleState: string
  createdAtUtc: string
  updatedAtUtc: string | null
  resolvedAtUtc: string | null
  closedAtUtc: string | null
  concurrencyToken: string
}

export type AssessmentObjectiveTaskProjection = {
  workItemId: string
  workItemKey: string
  title: string
  description: string | null
  status: string
  priority: string
  ownerUserId: string | null
  ownerResourceRoleDefinitionId: string | null
  startAtUtc: string | null
  dueAtUtc: string | null
  completedAtUtc: string | null
  createdAtUtc: string
  updatedAtUtc: string | null
  concurrencyToken: string
}

export type AssessmentObjectiveConnectedCounts = {
  artifactCount: number
  documentCount: number
  findingCount: number
  taskCount: number
}

export type AssessmentObjectiveConnectedWorkspace = {
  assessmentId: string
  assessmentFrameworkNodeId: string
  logicalNodeId: string
  artifacts:
    AssessmentObjectiveConnectedSection<
      AssessmentObjectiveArtifactProjection
    >
  documentation:
    AssessmentObjectiveConnectedSection<
      AssessmentObjectiveDocumentProjection
    >
  findings:
    AssessmentObjectiveConnectedSection<
      AssessmentObjectiveFindingProjection
    >
  tasks:
    AssessmentObjectiveConnectedSection<
      AssessmentObjectiveTaskProjection
    >
  counts:
    AssessmentObjectiveConnectedCounts
}

export type AssessmentObjectiveConnectedCapabilities = {
  canViewArtifacts: boolean
  canViewDocumentation: boolean
  canViewFindings: boolean
  canCreateFinding: boolean
  canViewPoam: boolean
  canCreatePoam: boolean
  canViewTasks: boolean
  canCreateTask: boolean
  canAssignTask: boolean
  canViewHistory: boolean
}

export type AssessmentObjectiveDiscussion = {
  sourceAvailable: boolean
  discussion: string | null
  furtherDiscussion: string | null
  discussionEmptyState: string
  furtherDiscussionEmptyState: string
  emptyState: string
}

export type AssessmentObjectivePoamPlanOption = {
  planId: string
  planKey: string
  title: string
  status: string
  concurrencyToken: string
}

export type AssessmentObjectivePoamProjection = {
  planId: string
  planKey: string
  planTitle: string
  planStatus: string
  itemId: string
  findingId: string | null
  assessmentFrameworkNodeId: string
  requirementStableKey: string | null
  title: string
  deficiency: string
  remediationPlan: string
  status: string
  eligibilityState: string
  eligibilityReasonCode: string | null
  responsibleUserId: string | null
  responsibleParty: string | null
  targetCompletionDateUtc: string | null
  actualCompletionDateUtc: string | null
  updatedAtUtc: string | null
  concurrencyToken: string
}

export type AssessmentObjectiveAggregateHistoryItem = {
  id: string
  source: string
  entityType: string
  entityId: string
  action: string
  beforeJson: string | null
  afterJson: string | null
  detailJson: string | null
  actorUserId: string | null
  actorDisplayName: string | null
  actorOrganizationId: string | null
  actorOrganizationName: string | null
  targetOrganizationId: string | null
  targetOrganizationName: string | null
  accessPath: string | null
  designation: string | null
  accessGrantId: string | null
  occurredAtUtc: string
}

export type CreateAssessmentObjectiveFindingRequest = {
  referenceCode: string | null
  findingTypeKey: string
  title: string
  statement: string
  impact: string | null
  recommendation: string | null
  severityKey: string | null
  sourceType: string
  sourceReference: string | null
}

export type AssessmentObjectiveFindingCreateResult = {
  findingId: string
  assessmentId: string
  assessmentFrameworkNodeId: string | null
  referenceCode: string
  findingTypeKey: string
  lifecycleState: string
  determinationSnapshot: string | null
  isArchived: boolean
  concurrencyToken: string
}

export type CreateAssessmentObjectivePoamItemRequest = {
  expectedPlanConcurrencyToken: string
  findingId: string | null
  title: string
  deficiency: string
  remediationPlan: string
  responsibleUserId: string | null
  responsibleParty: string | null
  targetCompletionDateUtc: string | null
  sortOrder: number
}

export type CreateAssessmentObjectiveTaskRequest = {
  workItemKey: string | null
  title: string
  description: string | null
  priority:
    | 'Low'
    | 'Normal'
    | 'High'
    | 'Critical'
  ownerUserId: string | null
  ownerResourceRoleDefinitionId: string | null
  startAtUtc: string | null
  dueAtUtc: string | null
}

export type AssessmentObjectiveTaskCreateResult = {
  workItemId: string
  assessmentFrameworkNodeId: string
  workItemLinkId: string
  workItemKey: string
  title: string
  status: string
  priority: string
  ownerUserId: string | null
  dueAtUtc: string | null
  concurrencyToken: string
}

function objectiveConnectedBase(
  organizationId: string,
  assessmentId: string,
  assessmentNodeId: string,
) {
  return `/api/organizations/${organizationId}/assessments/${assessmentId}/execution/nodes/${assessmentNodeId}/objective`
}

export async function getAssessmentObjectiveConnectedWorkspace(
  organizationId: string,
  assessmentId: string,
  assessmentNodeId: string,
) {
  const response =
    await apiClient.get<
      AssessmentObjectiveConnectedWorkspace
    >(
      `${objectiveConnectedBase(
        organizationId,
        assessmentId,
        assessmentNodeId,
      )}/connected`,
    )

  return response.data
}

export async function getAssessmentObjectiveConnectedCapabilities(
  organizationId: string,
  assessmentId: string,
  assessmentNodeId: string,
) {
  const response =
    await apiClient.get<
      AssessmentObjectiveConnectedCapabilities
    >(
      `${objectiveConnectedBase(
        organizationId,
        assessmentId,
        assessmentNodeId,
      )}/capabilities`,
    )

  return response.data
}

export async function getAssessmentObjectiveDiscussion(
  organizationId: string,
  assessmentId: string,
  assessmentNodeId: string,
) {
  const response =
    await apiClient.get<
      AssessmentObjectiveDiscussion
    >(
      `${objectiveConnectedBase(
        organizationId,
        assessmentId,
        assessmentNodeId,
      )}/discussion`,
    )

  return response.data
}

export async function getAssessmentObjectivePoamPlanOptions(
  organizationId: string,
  assessmentId: string,
  assessmentNodeId: string,
) {
  const response =
    await apiClient.get<
      AssessmentObjectivePoamPlanOption[]
    >(
      `${objectiveConnectedBase(
        organizationId,
        assessmentId,
        assessmentNodeId,
      )}/poam/plans`,
    )

  return response.data
}

export async function getAssessmentObjectivePoam(
  organizationId: string,
  assessmentId: string,
  assessmentNodeId: string,
) {
  const response =
    await apiClient.get<
      AssessmentObjectivePoamProjection[]
    >(
      `${objectiveConnectedBase(
        organizationId,
        assessmentId,
        assessmentNodeId,
      )}/poam`,
    )

  return response.data
}

export async function getAssessmentObjectiveAggregateHistory(
  organizationId: string,
  assessmentId: string,
  assessmentNodeId: string,
  limit = 200,
) {
  const response =
    await apiClient.get<
      AssessmentObjectiveAggregateHistoryItem[]
    >(
      `${objectiveConnectedBase(
        organizationId,
        assessmentId,
        assessmentNodeId,
      )}/history/aggregate`,
      {
        params: {
          limit,
        },
      },
    )

  return response.data
}

export async function createAssessmentObjectiveFinding(
  organizationId: string,
  assessmentId: string,
  assessmentNodeId: string,
  request:
    CreateAssessmentObjectiveFindingRequest,
) {
  const response =
    await apiClient.post<
      AssessmentObjectiveFindingCreateResult
    >(
      `${objectiveConnectedBase(
        organizationId,
        assessmentId,
        assessmentNodeId,
      )}/findings`,
      request,
    )

  return response.data
}

export async function createAssessmentObjectivePoamItem(
  organizationId: string,
  assessmentId: string,
  assessmentNodeId: string,
  planId: string,
  request:
    CreateAssessmentObjectivePoamItemRequest,
) {
  const response =
    await apiClient.post<
      Record<string, unknown>
    >(
      `${objectiveConnectedBase(
        organizationId,
        assessmentId,
        assessmentNodeId,
      )}/poam/${planId}/items`,
      request,
    )

  return response.data
}

export async function createAssessmentObjectiveTask(
  organizationId: string,
  assessmentId: string,
  assessmentNodeId: string,
  request:
    CreateAssessmentObjectiveTaskRequest,
) {
  const response =
    await apiClient.post<
      AssessmentObjectiveTaskCreateResult
    >(
      `${objectiveConnectedBase(
        organizationId,
        assessmentId,
        assessmentNodeId,
      )}/tasks`,
      request,
    )

  return response.data
}
