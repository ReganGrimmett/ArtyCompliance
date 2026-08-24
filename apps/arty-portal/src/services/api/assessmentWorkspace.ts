import { apiClient } from "./client";

export interface AssessmentWorkspaceReadModel {
    assessmentId: string;
    lifecycleStatus: string;
    qaStatus: string;
    progress: number;
    score: number;
    evidenceCount: number;
    missingEvidenceCount: number;
    openFindings: number;
    openTasks: number;
    updatedAtUtc: string;
}

export async function getAssessmentWorkspace(
    organizationId: string,
    assessmentId: string
) {
    const response =
        await apiClient.get<AssessmentWorkspaceReadModel>(
            `/api/organizations/${organizationId}/assessments/${assessmentId}/workspace`
        );

    return response.data;
}

export interface AssessmentPortfolioRequest {
  search?: string
}

export async function getAssessmentPortfolio(
  request?: AssessmentPortfolioRequest,
) {
  return {
    items: [],
    request,
  }
}

export async function searchAssessments(
  query:string,
) {
  return {
    items: [],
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
