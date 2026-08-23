export type AssessmentWorkspaceSummaryInput = {
    name: string;
    framework?: string | null;
    level?: string | number | null;
    status?: string | null;
    progress?: number | null;
    assessmentDate?: string | null;
};

export type AssessmentWorkspaceSummary = {
    title: string;
    subtitle: string;
    status: string;
    progress: number;
    dateLabel: string;
};

export function buildAssessmentWorkspaceSummary(
    assessment: AssessmentWorkspaceSummaryInput,
): AssessmentWorkspaceSummary {
    return {
        title:
            assessment.name.trim(),

        subtitle:
            [
                assessment.framework,
                assessment.level
                    ? `Level ${assessment.level}`
                    : null,
            ]
                .filter(Boolean)
                .join(" / "),

        status:
            assessment.status?.trim()
            || "Unknown",

        progress:
            Math.min(
                100,
                Math.max(
                    0,
                    assessment.progress ?? 0,
                ),
            ),

        dateLabel:
            assessment.assessmentDate
            || "Not scheduled",
    };
}
