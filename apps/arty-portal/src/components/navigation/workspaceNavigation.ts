export interface WorkspaceNavigationItem {
    label: string;
    path: string;
    permission?: string;
}

export const workspaceNavigation:
    WorkspaceNavigationItem[] =
[
    {
        label: "Dashboard",
        path: "/dashboard"
    },
    {
        label: "Organizations",
        path: "/organizations"
    },
    {
        label: "Assessments",
        path: "/assessments"
    },
    {
        label: "Artifacts / Evidence",
        path: "/artifacts"
    },
    {
        label: "Tasks / My Tasks",
        path: "/compliance/tasks"
    },
    {
        label: "Findings / POA&M",
        path: "/compliance/compliance/findings"
    },
    {
        label: "Reporting & Analytics",
        path: "/reports"
    },
    {
        label: "Provider Operations",
        path: "/provider"
    },
    {
        label: "Service Agreements",
        path: "/agreements"
    },
    {
        label: "Calendar",
        path: "/calendar"
    },
    {
        label: "Notifications",
        path: "/notifications"
    }
];
