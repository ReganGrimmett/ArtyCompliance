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
