export type DashboardMetricStatus =
    | "healthy"
    | "attention"
    | "critical"


export interface DashboardMetric {

    id:string

    title:string

    value:string

    description:string

    status:DashboardMetricStatus

}


export interface DashboardWidget {

    id:string

    title:string

    type:
        | "metric"
        | "workspace"
        | "activity"
        | "readiness"

    size:
        | "small"
        | "medium"
        | "large"

}


export const dashboardMetricPreview:
DashboardMetric[]=[
    {
        id:"assessment-readiness",
        title:"Assessment Readiness",
        value:"78%",
        description:"Current preparation readiness across active assessments.",
        status:"attention",
    },
    {
        id:"evidence-health",
        title:"Evidence Health",
        value:"92%",
        description:"Evidence collection and review readiness.",
        status:"healthy",
    },
    {
        id:"open-findings",
        title:"Open Findings",
        value:"12",
        description:"Active findings requiring remediation tracking.",
        status:"attention",
    },
]


export const enterpriseDashboardWidgets:
DashboardWidget[]=[
    {
        id:"metrics",
        title:"Operational Metrics",
        type:"metric",
        size:"large",
    },
    {
        id:"workspaces",
        title:"Compliance Workspaces",
        type:"workspace",
        size:"large",
    },
    {
        id:"activity",
        title:"Recent Activity",
        type:"activity",
        size:"medium",
    },
    {
        id:"readiness",
        title:"Readiness Overview",
        type:"readiness",
        size:"medium",
    },
]
