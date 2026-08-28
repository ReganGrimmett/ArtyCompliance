import {
  apiClient,
} from "./client"


export interface AssessmentWorkspaceAssessmentSummary {
  name:string
  framework:string
  level:string
  revision:string
  assessmentType:string
  status:string
  workflowState:string
  isFinalized:boolean
  progressPercent:number
  readinessPercent:number|null
  currentScore:number|null
  maximumScore:number|null
  scoringComplete:boolean
  assessmentDate:string|null
  outcome:string|null
  determination:string|null
  versionNumber:number
  concurrencyToken:string
  createdAtUtc:string
  updatedAtUtc:string|null
}


export interface AssessmentWorkspaceWorkflowSummary {
  currentState:string
  sequenceNumber:number
  changedAtUtc:string|null
  availableTransitions:string[]
}


export interface AssessmentWorkspaceRequirementSummary {
  totalDomains:number
  completedDomains:number
  totalRequirements:number
  completedRequirements:number
  totalObjectives:number
  completedObjectives:number
  totalAssessableNodes:number
  determinedAssessableNodes:number
}


export interface AssessmentWorkspaceExecutionSummary {
  totalNodes:number
  determinedNodes:number
  needsEvidenceNodes:number
  notMetNodes:number
}


export interface AssessmentWorkspaceEvidenceSummary {
  requiredArtifacts:number
  collectedArtifacts:number
}


export interface AssessmentWorkspaceDocumentSummary {
  totalDocuments:number
  currentVersions:number
}


export interface AssessmentWorkspaceFindingSummary {
  openFindings:number
  closedFindings:number
}


export interface AssessmentWorkspaceTaskSummary {
  openTasks:number
  completedTasks:number
}


export interface AssessmentWorkspaceAssuranceSummary {
  activeReviews:number
  openObservations:number
}


export interface AssessmentWorkspacePrimaryResourceSummary {
  assignmentId:string
  resourceRoleDefinitionId:string
  roleKey:string
  roleName:string
  assignedUserId:string
  effectiveFromUtc:string
  assignedAtUtc:string
}


export interface AssessmentWorkspaceActionSummary {
  canStartAssessment:boolean
  canSendToQa:boolean
  canCloseAssessment:boolean
}


export function normalizeAssessmentWorkspaceActions(
  actions:
    AssessmentWorkspaceActionSummary |
    undefined,
):AssessmentWorkspaceActionSummary {
  return actions ?? {
    canStartAssessment:false,
    canSendToQa:false,
    canCloseAssessment:false,
  }
}

export interface AssessmentWorkspaceApiResult {
  assessmentId:string
  assessment:AssessmentWorkspaceAssessmentSummary
  workflow:AssessmentWorkspaceWorkflowSummary
  requirements:AssessmentWorkspaceRequirementSummary
  execution:AssessmentWorkspaceExecutionSummary
  evidence:AssessmentWorkspaceEvidenceSummary
  documents:AssessmentWorkspaceDocumentSummary
  findings:AssessmentWorkspaceFindingSummary
  tasks:AssessmentWorkspaceTaskSummary
  assurance:AssessmentWorkspaceAssuranceSummary
  primaryResources:AssessmentWorkspacePrimaryResourceSummary[]
  actions?:AssessmentWorkspaceActionSummary
  generatedAtUtc:string
}


export interface AssessmentWorkspaceReadModel
  extends AssessmentWorkspaceApiResult {
  actions:AssessmentWorkspaceActionSummary
  lifecycleStatus:string
  qaStatus:string
  progress:number
  score:number
  evidenceCount:number
  missingEvidenceCount:number
  openFindings:number
  openTasks:number
  updatedAtUtc:string
}


export function adaptAssessmentWorkspace(
  result:AssessmentWorkspaceApiResult,
):AssessmentWorkspaceReadModel {
  return {
    ...result,

    actions:
      normalizeAssessmentWorkspaceActions(
        result.actions,
      ),

    lifecycleStatus:
      result.assessment.status,

    qaStatus:
      result.workflow.currentState,

    progress:
      result.assessment.progressPercent,

    score:
      result.assessment.currentScore ??
      0,

    evidenceCount:
      result.evidence.collectedArtifacts,

    missingEvidenceCount:
      Math.max(
        result.evidence.requiredArtifacts -
        result.evidence.collectedArtifacts,
        0,
      ),

    openFindings:
      result.findings.openFindings,

    openTasks:
      result.tasks.openTasks,

    updatedAtUtc:
      result.assessment.updatedAtUtc ??
      result.workflow.changedAtUtc ??
      result.generatedAtUtc,
  }
}


export async function getAssessmentWorkspace(
  organizationId:string,
  assessmentId:string,
) {
  const response=
    await apiClient.get<AssessmentWorkspaceApiResult>(
      `/api/organizations/${organizationId}/assessments/${assessmentId}/workspace`,
    )

  return adaptAssessmentWorkspace(
    response.data,
  )
}


export interface AssessmentPortfolioRequest {
  search?:string
}


export async function getAssessmentPortfolio(
  request?:AssessmentPortfolioRequest,
) {
  return {
    items:[],
    request,
  }
}


export async function searchAssessments(
  query:string,
) {
  return {
    items:[],
    query,
  }
}


export async function getAssessmentDashboardMetrics() {
  return {
    total:0,
    active:0,
    preparation:0,
    qa:0,
    execution:0,
    closed:0,
  }
}


export async function saveAssessmentView(
  view:unknown,
) {
  return view
}


export async function updateAssessmentPreferences(
  preferences:unknown,
) {
  return preferences
}


export async function toggleAssessmentFavorite(
  assessmentId:string,
) {
  return {
    assessmentId,
    favorite:true,
  }
}
