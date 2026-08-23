import type { AssessmentSummary } from "../../services/api/assessments";

export type AssessmentSortField =
    | "name"
    | "status"
    | "framework"
    | "progress";

export type AssessmentListFilters = {
    search: string;
    status: string;
};

export function filterAssessments(
    assessments: readonly AssessmentSummary[],
    filters: AssessmentListFilters,
) {
    const search =
        filters.search.trim().toLowerCase();

    return assessments.filter(item => {
        const matchesSearch =
            !search ||
            item.name.toLowerCase().includes(search) ||
            item.framework.toLowerCase().includes(search);

        const matchesStatus =
            !filters.status ||
            item.status === filters.status;

        return matchesSearch && matchesStatus;
    });
}

export function sortAssessments(
    assessments: readonly AssessmentSummary[],
    field: AssessmentSortField,
) {
    return [...assessments].sort((a, b) => {
        if (field === "progress") {
            return (
                b.progressPercent -
                a.progressPercent
            );
        }

        return String(a[field])
            .localeCompare(
                String(b[field]),
            );
    });
}
