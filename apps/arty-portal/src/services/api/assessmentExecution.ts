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
  evidenceRequirementCount: number
  collectedEvidenceCount: number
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