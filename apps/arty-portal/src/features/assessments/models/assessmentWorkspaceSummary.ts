export interface AssessmentWorkspaceSummary {
    assessmentId: string;
    lifecycleStatus: string;
    qaStatus: string;
    progress: number;
    score: number;
    evidenceCount: number;
    missingEvidenceCount: number;
    openFindings: number;
    openTasks: number;
}
