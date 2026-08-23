export interface AssessmentSavedView {
    id: string;
    name: string;
    filters: {
        status?: string;
        lifecycle?: string;
        framework?: string;
    };
}

export const defaultAssessmentViews:
    AssessmentSavedView[] =
[
    {
        id: "all",
        name: "All Assessments",
        filters: {}
    },
    {
        id: "active",
        name: "Active",
        filters: {
            lifecycle: "Active"
        }
    },
    {
        id: "qa",
        name: "QA Review",
        filters: {
            lifecycle: "QA"
        }
    },
    {
        id: "closed",
        name: "Closed",
        filters: {
            lifecycle: "Closed"
        }
    }
];
