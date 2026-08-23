import type { DashboardWidgetDefinition } from "./dashboardWidgets";

export const defaultDashboardWidgets:
    DashboardWidgetDefinition[] =
[
    {
        id: "assessment-progress",
        title: "Assessment Progress",
        size: "medium"
    },
    {
        id: "evidence-health",
        title: "Evidence Health",
        size: "medium"
    },
    {
        id: "open-findings",
        title: "Open Findings",
        size: "small"
    },
    {
        id: "open-tasks",
        title: "Open Tasks",
        size: "small"
    }
];
