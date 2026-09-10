import {
  apiClient,
} from './client'

export type AssessmentObjectiveStatus =
  | 'NotSet'
  | 'Complete'
  | 'NeedsDocumentation'
  | 'NeedsTechnicalUpdate'
  | 'NeedsArtifact'
  | 'NeedMoreInformation'

export type AssessmentObjectiveTrendingDetermination =
  | 'NotSet'
  | 'Met'
  | 'NotMet'
  | 'NotApplicable'

export type AssessmentObjectiveFinalDetermination =
  | 'NotSet'
  | 'Met'
  | 'NotMet'
  | 'NotApplicable'

export type AssessmentObjectiveRichTextDocument = {
  schemaVersion: number
  contentJson: string
}

export type AssessmentObjectiveOperationalCapabilities = {
  canView: boolean
  canEditPreparationStatus: boolean
  canEditTrendingDetermination: boolean
  canEditImplementationStatement: boolean
  canEditSummaryNotes: boolean
  canEditC3PaoEvidenceStatus: boolean
  canSetFinalDetermination: boolean
  canEditC3PaoAssessmentNotes: boolean
  canViewArtifacts: boolean
  canViewDocuments: boolean
  canCreateFinding: boolean
  canCreatePoam: boolean
  canCreateTask: boolean
  canViewHistory: boolean
}

export type AssessmentObjectiveOperationalWorkspace = {
  assessmentId: string
  assessmentFrameworkNodeId: string
  objectiveCode: string
  objectiveStatement: string | null
  controlCode: string | null
  controlStatement: string | null
  frameworkSource: string
  preparationStatuses: AssessmentObjectiveStatus[]
  trendingDetermination:
    AssessmentObjectiveTrendingDetermination | null
  implementationStatement:
    AssessmentObjectiveRichTextDocument | null
  summaryNotes:
    AssessmentObjectiveRichTextDocument | null
  c3PaoEvidenceStatuses: AssessmentObjectiveStatus[]
  finalDetermination:
    AssessmentObjectiveFinalDetermination
  c3PaoAssessmentNotes:
    AssessmentObjectiveRichTextDocument | null
  updatedByUserId: string | null
  updatedAtUtc: string | null
  operationalConcurrencyToken: string | null
  assessmentConcurrencyToken: string
  executionConcurrencyToken: string | null
  capabilities:
    AssessmentObjectiveOperationalCapabilities
}

export type AssessmentObjectiveOperationalHistoryItem = {
  id: string
  eventType: string
  beforeJson: string | null
  afterJson: string
  changedByUserId: string
  actorOrganizationId: string | null
  targetOrganizationId: string
  accessPath: string
  designation: string | null
  accessGrantId: string | null
  occurredAtUtc: string
}

type OperationalConcurrencyRequest = {
  expectedOperationalConcurrencyToken:
    string | null
}

type ObjectiveNarrativeEditLeaseRequest = {
  editLeaseToken:
    string
  editLeaseClientInstanceId:
    string
}

export type UpdateAssessmentObjectivePreparationStatusesRequest =
  OperationalConcurrencyRequest & {
    preparationStatuses:
      AssessmentObjectiveStatus[]
  }

export type UpdateAssessmentObjectiveTrendingRequest =
  OperationalConcurrencyRequest & {
    trendingDetermination:
      AssessmentObjectiveTrendingDetermination | null
  }

export type UpdateAssessmentObjectiveImplementationStatementRequest =
  OperationalConcurrencyRequest &
  ObjectiveNarrativeEditLeaseRequest & {
    implementationStatement:
      AssessmentObjectiveRichTextDocument | null
  }

export type UpdateAssessmentObjectiveSummaryNotesRequest =
  OperationalConcurrencyRequest &
  ObjectiveNarrativeEditLeaseRequest & {
    summaryNotes:
      AssessmentObjectiveRichTextDocument | null
  }

export type UpdateAssessmentObjectiveC3PaoEvidenceStatusesRequest =
  OperationalConcurrencyRequest & {
    c3PaoEvidenceStatuses:
      AssessmentObjectiveStatus[]
  }

export type UpdateAssessmentObjectiveFinalDeterminationRequest = {
  expectedAssessmentConcurrencyToken: string
  expectedExecutionConcurrencyToken:
    string | null
  expectedOperationalConcurrencyToken:
    string | null
  finalDetermination:
    AssessmentObjectiveFinalDetermination
}

export type UpdateAssessmentObjectiveC3PaoAssessmentNotesRequest =
  OperationalConcurrencyRequest &
  ObjectiveNarrativeEditLeaseRequest & {
    c3PaoAssessmentNotes:
      AssessmentObjectiveRichTextDocument | null
  }

function objectiveBase(
  organizationId: string,
  assessmentId: string,
  assessmentNodeId: string,
) {
  return `/api/organizations/${organizationId}/assessments/${assessmentId}/execution/nodes/${assessmentNodeId}/objective`
}

export async function getAssessmentObjectiveOperationalWorkspace(
  organizationId: string,
  assessmentId: string,
  assessmentNodeId: string,
) {
  const response =
    await apiClient.get<
      AssessmentObjectiveOperationalWorkspace
    >(
      objectiveBase(
        organizationId,
        assessmentId,
        assessmentNodeId,
      ),
    )

  return response.data
}

export async function updateAssessmentObjectivePreparationStatuses(
  organizationId: string,
  assessmentId: string,
  assessmentNodeId: string,
  request:
    UpdateAssessmentObjectivePreparationStatusesRequest,
) {
  const response =
    await apiClient.put<
      AssessmentObjectiveOperationalWorkspace
    >(
      `${objectiveBase(
        organizationId,
        assessmentId,
        assessmentNodeId,
      )}/preparation-statuses`,
      request,
    )

  return response.data
}

export async function updateAssessmentObjectiveTrending(
  organizationId: string,
  assessmentId: string,
  assessmentNodeId: string,
  request:
    UpdateAssessmentObjectiveTrendingRequest,
) {
  const response =
    await apiClient.put<
      AssessmentObjectiveOperationalWorkspace
    >(
      `${objectiveBase(
        organizationId,
        assessmentId,
        assessmentNodeId,
      )}/trending`,
      request,
    )

  return response.data
}

export async function updateAssessmentObjectiveImplementationStatement(
  organizationId: string,
  assessmentId: string,
  assessmentNodeId: string,
  request:
    UpdateAssessmentObjectiveImplementationStatementRequest,
) {
  const response =
    await apiClient.put<
      AssessmentObjectiveOperationalWorkspace
    >(
      `${objectiveBase(
        organizationId,
        assessmentId,
        assessmentNodeId,
      )}/implementation-statement`,
      request,
    )

  return response.data
}

export async function updateAssessmentObjectiveSummaryNotes(
  organizationId: string,
  assessmentId: string,
  assessmentNodeId: string,
  request:
    UpdateAssessmentObjectiveSummaryNotesRequest,
) {
  const response =
    await apiClient.put<
      AssessmentObjectiveOperationalWorkspace
    >(
      `${objectiveBase(
        organizationId,
        assessmentId,
        assessmentNodeId,
      )}/summary-notes`,
      request,
    )

  return response.data
}

export async function updateAssessmentObjectiveC3PaoEvidenceStatuses(
  organizationId: string,
  assessmentId: string,
  assessmentNodeId: string,
  request:
    UpdateAssessmentObjectiveC3PaoEvidenceStatusesRequest,
) {
  const response =
    await apiClient.put<
      AssessmentObjectiveOperationalWorkspace
    >(
      `${objectiveBase(
        organizationId,
        assessmentId,
        assessmentNodeId,
      )}/c3pao-evidence-statuses`,
      request,
    )

  return response.data
}

export async function updateAssessmentObjectiveFinalDetermination(
  organizationId: string,
  assessmentId: string,
  assessmentNodeId: string,
  request:
    UpdateAssessmentObjectiveFinalDeterminationRequest,
) {
  const response =
    await apiClient.put<
      AssessmentObjectiveOperationalWorkspace
    >(
      `${objectiveBase(
        organizationId,
        assessmentId,
        assessmentNodeId,
      )}/final-determination`,
      request,
    )

  return response.data
}

export async function updateAssessmentObjectiveC3PaoAssessmentNotes(
  organizationId: string,
  assessmentId: string,
  assessmentNodeId: string,
  request:
    UpdateAssessmentObjectiveC3PaoAssessmentNotesRequest,
) {
  const response =
    await apiClient.put<
      AssessmentObjectiveOperationalWorkspace
    >(
      `${objectiveBase(
        organizationId,
        assessmentId,
        assessmentNodeId,
      )}/c3pao-assessment-notes`,
      request,
    )

  return response.data
}

export async function getAssessmentObjectiveOperationalHistory(
  organizationId: string,
  assessmentId: string,
  assessmentNodeId: string,
) {
  const response =
    await apiClient.get<
      AssessmentObjectiveOperationalHistoryItem[]
    >(
      `${objectiveBase(
        organizationId,
        assessmentId,
        assessmentNodeId,
      )}/history`,
    )

  return response.data
}
