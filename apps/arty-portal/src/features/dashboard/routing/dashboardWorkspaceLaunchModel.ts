export type DashboardLaunchTarget =
    | "assessments"
    | "documents"
    | "evidence"
    | "findings"
    | "reports"


export interface DashboardLaunchConfiguration {

    id:string

    title:string

    target:
        DashboardLaunchTarget

    description:string

    route:string

}


export const dashboardLaunchConfigurations:
DashboardLaunchConfiguration[]=[
    {
        id:"assessment-workspace",
        title:"Assessments",
        target:"assessments",
        description:"Open assessment portfolio workspace.",
        route:"/assessments",
    },
    {
        id:"evidence-workspace",
        title:"Evidence",
        target:"evidence",
        description:"Open evidence management workspace.",
        route:"/evidence",
    },
    {
        id:"document-workspace",
        title:"Documents",
        target:"documents",
        description:"Open governed document workspace.",
        route:"/documents",
    },
    {
        id:"findings-workspace",
        title:"Findings",
        target:"findings",
        description:"Open findings and remediation workspace.",
        route:"/findings",
    },
]
