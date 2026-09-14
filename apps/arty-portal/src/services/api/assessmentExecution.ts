import { apiClient } from './client'

export type AssessmentExecutionNode = {
  assessmentFrameworkNodeId: string
  parentAssessmentNodeId: string | null
  frameworkNodeId: string
  logicalNodeId: string
  nodeKey: string
  canonicalType: string
  displayType: string
  code: string
  title: string
  sortOrder: number
  isAssessable: boolean
  isScoreBearing: boolean
  allowNotApplicable: boolean
  rollupFromChildren: boolean
  inheritanceAllowed: boolean
  determination: string | null
  workflowState: string
  evaluationState: string
  responsibilityType: string
  inheritedFromOrganizationId: string | null
  sharedResponsibilityNotes: string | null
  scoreContribution: number
  implementationStatement: string | null
  assessmentNotes: string | null
  determinationRationale: string | null
  executionConcurrencyToken: string | null
  findingCount: number
  workItemCount: number
  /** Direct open tasks on this pinned node. Null/absent is not a known zero. */
  openWorkItemCount?: number | null
  evidenceRequirementCount: number
  collectedEvidenceCount: number
  assessmentMethods?: string[]
  preparationStatuses?: string[]
  trendingDetermination?: string | null
  assignedAssessorUserId?: string | null
  dueDateUtc?: string | null
  updatedByUserId?: string | null
  updatedAtUtc?: string | null
}

export type AssessmentExecutionWorkspace = {
  assessmentId: string
  assessmentName: string
  frameworkId: string | null
  frameworkVersionId: string | null
  framework: string
  level: string
  revision: string
  assessmentType: string
  status: string
  outcome: string | null
  progressPercent: number
  readinessPercent: number | null
  currentScore: number | null
  maximumScore: number | null
  scoringComplete: boolean
  isFinalized: boolean
  versionNumber: number
  assessmentConcurrencyToken: string
  nodes: AssessmentExecutionNode[]
  canViewOpenWorkItems?: boolean
  openWorkItemViewPermission?: string
}

export type AssessmentExecutionMutation = {
  assessmentId: string
  assessmentFrameworkNodeId: string
  determination: string | null
  workflowState: string
  evaluationState: string
  responsibilityType: string
  inheritedFromOrganizationId: string | null
  sharedResponsibilityNotes: string | null
  implementationStatement: string | null
  assessmentNotes: string | null
  determinationRationale: string | null
  scoreContribution: number
  assessmentProgressPercent: number
  assessmentReadinessPercent: number | null
  currentScore: number | null
  maximumScore: number | null
  scoringComplete: boolean
  assessmentVersionNumber: number
  assessmentConcurrencyToken: string
  executionConcurrencyToken: string
}

function executionBase(
  organizationId: string,
  assessmentId: string,
) {
  return `/api/organizations/${organizationId}/assessments/${assessmentId}/execution`
}

export async function getAssessmentExecution(
  organizationId: string,
  assessmentId: string,
) {
  const response =
    await apiClient.get<AssessmentExecutionWorkspace>(
      executionBase(
        organizationId,
        assessmentId,
      ),
    )

  return response.data
}

export async function updateAssessmentNarrative(
  organizationId: string,
  assessmentId: string,
  assessmentNodeId: string,
  request: {
    expectedAssessmentConcurrencyToken: string
    expectedExecutionConcurrencyToken: string | null
    implementationStatement: string | null
    assessmentNotes: string | null
  },
) {
  const response =
    await apiClient.put<AssessmentExecutionMutation>(
      `${executionBase(
        organizationId,
        assessmentId,
      )}/nodes/${assessmentNodeId}/narrative`,
      request,
    )

  return response.data
}

export async function updateAssessmentDetermination(
  organizationId: string,
  assessmentId: string,
  assessmentNodeId: string,
  request: {
    expectedAssessmentConcurrencyToken: string
    expectedExecutionConcurrencyToken: string | null
    evaluationState: string
    responsibilityType: string
    inheritedFromOrganizationId: string | null
    sharedResponsibilityNotes: string | null
    determinationRationale: string | null
  },
) {
  const response =
    await apiClient.put<AssessmentExecutionMutation>(
      `${executionBase(
        organizationId,
        assessmentId,
      )}/nodes/${assessmentNodeId}/determination`,
      request,
    )

  return response.data
}
export type AssessmentObjectiveWorkspace = {
  assessmentId: string
  assessmentFrameworkNodeId: string
  frameworkNodeId: string
  logicalNodeId: string
  parentAssessmentNodeId: string | null
  objectiveId: string
  objectiveTitle: string
  objectiveStatement: string | null
  controlId: string | null
  controlTitle: string | null
  controlStatement: string | null
  assessmentProcedureGuidance: string | null
  frameworkVersionId: string | null
  frameworkSource: string
  frameworkLevel: string
  frameworkVersion: string
  assessmentMethods: string[]
  workflowStatus: string
  evaluationState: string
  trendingDetermination: string | null
  finalDetermination: string | null
  assignedAssessorUserId: string | null
  dueDateUtc: string | null
  implementationStatement: string | null
  organizationFacingNotes: string | null
  updatedByUserId: string | null
  updatedAtUtc: string | null
  findingCount: number
  workItemCount: number
  evidenceRequirementCount: number
  collectedEvidenceCount: number
  assessmentVersionNumber: number
  assessmentConcurrencyToken: string
  executionConcurrencyToken: string | null
}

export type UpdateAssessmentObjectiveWorkspaceRequest = {
  expectedAssessmentConcurrencyToken: string
  expectedExecutionConcurrencyToken: string | null
  assessmentMethods: string[]
  trendingDetermination: string | null
  assignedAssessorUserId: string | null
  dueDateUtc: string | null
  implementationStatement: string | null
  organizationFacingNotes: string | null
}

export type AssessmentObjectiveAssessorNotes = {
  assessmentId: string
  assessmentFrameworkNodeId: string
  assessorNotes: string | null
  updatedByUserId: string | null
  updatedAtUtc: string | null
  assessmentVersionNumber: number
  assessmentConcurrencyToken: string
  executionConcurrencyToken: string | null
}

export type UpdateAssessmentObjectiveAssessorNotesRequest = {
  expectedAssessmentConcurrencyToken: string
  expectedExecutionConcurrencyToken: string | null
  assessorNotes: string | null
}

export type AssessmentObjectiveProviderInternalNotes = {
  targetOrganizationId: string
  assessmentId: string
  assessmentFrameworkNodeId: string
  providerOrganizationId: string
  notes: string | null
  updatedByUserId: string | null
  updatedAtUtc: string | null
  assessmentVersionNumber: number
  assessmentConcurrencyToken: string
  providerNoteConcurrencyToken: string | null
}

export type UpdateAssessmentObjectiveProviderInternalNotesRequest = {
  expectedAssessmentConcurrencyToken: string
  expectedProviderNoteConcurrencyToken: string | null
  notes: string | null
}

export type AssessmentObjectivePrivateNoteRevision = {
  revisionId: string
  notes: string | null
  actorUserId: string
  createdAtUtc: string
}

export async function getAssessmentObjectiveWorkspace(
  organizationId: string,
  assessmentId: string,
  assessmentNodeId: string,
) {
  const response =
    await apiClient.get<AssessmentObjectiveWorkspace>(
      `${executionBase(
        organizationId,
        assessmentId,
      )}/nodes/${assessmentNodeId}/workspace`,
    )

  return response.data
}

export async function updateAssessmentObjectiveWorkspace(
  organizationId: string,
  assessmentId: string,
  assessmentNodeId: string,
  request: UpdateAssessmentObjectiveWorkspaceRequest,
) {
  const response =
    await apiClient.put<AssessmentObjectiveWorkspace>(
      `${executionBase(
        organizationId,
        assessmentId,
      )}/nodes/${assessmentNodeId}/workspace`,
      request,
    )

  return response.data
}

export async function getAssessmentObjectiveAssessorNotes(
  organizationId: string,
  assessmentId: string,
  assessmentNodeId: string,
) {
  const response =
    await apiClient.get<AssessmentObjectiveAssessorNotes>(
      `${executionBase(
        organizationId,
        assessmentId,
      )}/nodes/${assessmentNodeId}/assessor-notes`,
    )

  return response.data
}

export async function updateAssessmentObjectiveAssessorNotes(
  organizationId: string,
  assessmentId: string,
  assessmentNodeId: string,
  request: UpdateAssessmentObjectiveAssessorNotesRequest,
) {
  const response =
    await apiClient.put<AssessmentObjectiveAssessorNotes>(
      `${executionBase(
        organizationId,
        assessmentId,
      )}/nodes/${assessmentNodeId}/assessor-notes`,
      request,
    )

  return response.data
}

export async function getAssessmentObjectiveAssessorNoteHistory(
  organizationId: string,
  assessmentId: string,
  assessmentNodeId: string,
) {
  const response =
    await apiClient.get<
      AssessmentObjectivePrivateNoteRevision[]
    >(
      `${executionBase(
        organizationId,
        assessmentId,
      )}/nodes/${assessmentNodeId}/assessor-notes/history`,
    )

  return response.data
}

export async function getAssessmentObjectiveProviderInternalNotes(
  organizationId: string,
  assessmentId: string,
  assessmentNodeId: string,
) {
  const response =
    await apiClient.get<
      AssessmentObjectiveProviderInternalNotes
    >(
      `${executionBase(
        organizationId,
        assessmentId,
      )}/nodes/${assessmentNodeId}/provider-internal-notes`,
    )

  return response.data
}

export async function updateAssessmentObjectiveProviderInternalNotes(
  organizationId: string,
  assessmentId: string,
  assessmentNodeId: string,
  request:
    UpdateAssessmentObjectiveProviderInternalNotesRequest,
) {
  const response =
    await apiClient.put<
      AssessmentObjectiveProviderInternalNotes
    >(
      `${executionBase(
        organizationId,
        assessmentId,
      )}/nodes/${assessmentNodeId}/provider-internal-notes`,
      request,
    )

  return response.data
}

export async function getAssessmentObjectiveProviderInternalNoteHistory(
  organizationId: string,
  assessmentId: string,
  assessmentNodeId: string,
) {
  const response =
    await apiClient.get<
      AssessmentObjectivePrivateNoteRevision[]
    >(
      `${executionBase(
        organizationId,
        assessmentId,
      )}/nodes/${assessmentNodeId}/provider-internal-notes/history`,
    )

  return response.data
}

export type AssessmentExecutionNodeHistory = {
  id: string
  assessmentId?: string
  assessmentFrameworkNodeId?: string
  action: string
  beforeJson?: string | null
  afterJson?: string | null
  userId?: string | null
  actorUserId?: string | null
  createdAtUtc: string
}

export async function getAssessmentExecutionNodeHistory(
  organizationId: string,
  assessmentId: string,
  assessmentNodeId: string,
) {
  const response =
    await apiClient.get<
      AssessmentExecutionNodeHistory[]
    >(
      `${executionBase(
        organizationId,
        assessmentId,
      )}/nodes/${assessmentNodeId}/history`,
    )

  return response.data
}
