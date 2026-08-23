export interface RouteMetadata {
    title: string;
    workspace: string;
}

export const routeMetadata:
    Record<string, RouteMetadata> =
{
    "/dashboard": {
        title: "Dashboard",
        workspace: "Global"
    },

    "/assessments": {
        title: "Assessments",
        workspace: "Assessment Management"
    },

    "/artifacts": {
        title: "Artifacts / Evidence",
        workspace: "Evidence Management"
    },

    "/reports": {
        title: "Reporting & Analytics",
        workspace: "Analytics"
    }
};
