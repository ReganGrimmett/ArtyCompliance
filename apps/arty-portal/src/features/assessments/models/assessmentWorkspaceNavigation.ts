export type AssessmentWorkspaceSection =
    | "overview"
    | "requirements"
    | "documents"
    | "ssp"
    | "evidence"
    | "findings"
    | "tasks"
    | "history"
    | "closure";

export interface AssessmentWorkspaceNavigationItem {
    id: AssessmentWorkspaceSection;
    label: string;
}

export const assessmentWorkspaceNavigation:
    AssessmentWorkspaceNavigationItem[] =
[
    {
        id: "overview",
        label: "Overview"
    },
    {
        id: "requirements",
        label: "Requirements"
    },
    {
        id: "documents",
        label: "Documents"
    },
    {
        id: "ssp",
        label: "SSP"
    },
    {
        id: "evidence",
        label: "Artifacts / Evidence"
    },
    {
        id: "findings",
        label: "Findings"
    },
    {
        id: "tasks",
        label: "Tasks"
    },
    {
        id: "history",
        label: "History"
    },
    {
        id: "closure",
        label: "Closure"
    }
];
