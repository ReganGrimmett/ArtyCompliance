export type EnterpriseWorkspaceArea =
    | "assessments"
    | "evidence"
    | "documents"
    | "findings"
    | "reporting"
    | "provider-operations"
    | "tasks"
    | "calendar"
    | "notifications"


export interface EnterpriseWorkspaceDefinition {

    id:string

    title:string

    description:string

    area:EnterpriseWorkspaceArea

    supportsSearch:boolean

    supportsFiltering:boolean

    supportsSavedViews:boolean

}


export const enterpriseWorkspaceRegistry:
EnterpriseWorkspaceDefinition[] = [

{
    id:"assessments",
    title:"Assessments",
    description:"Assessment portfolio, execution, readiness, QA, and closure workflows.",
    area:"assessments",
    supportsSearch:true,
    supportsFiltering:true,
    supportsSavedViews:true,
},

{
    id:"evidence",
    title:"Evidence",
    description:"Artifact collection, evidence health, requests, and validation.",
    area:"evidence",
    supportsSearch:true,
    supportsFiltering:true,
    supportsSavedViews:true,
},

{
    id:"documents",
    title:"Documents",
    description:"Governed documents, SSP content, versions, and approvals.",
    area:"documents",
    supportsSearch:true,
    supportsFiltering:true,
    supportsSavedViews:true,
},

{
    id:"findings",
    title:"Findings",
    description:"Findings, remediation activities, and POA&M workflows.",
    area:"findings",
    supportsSearch:true,
    supportsFiltering:true,
    supportsSavedViews:true,
},

{
    id:"reporting",
    title:"Reporting",
    description:"Analytics, metrics, and compliance reporting.",
    area:"reporting",
    supportsSearch:true,
    supportsFiltering:true,
    supportsSavedViews:true,
},

{
    id:"provider-operations",
    title:"Provider Operations",
    description:"Provider delivery management and operational workflows.",
    area:"provider-operations",
    supportsSearch:true,
    supportsFiltering:true,
    supportsSavedViews:true,
},

{
    id:"tasks",
    title:"Tasks",
    description:"Personal and organization work execution.",
    area:"tasks",
    supportsSearch:true,
    supportsFiltering:true,
    supportsSavedViews:true,
},

{
    id:"calendar",
    title:"Calendar",
    description:"Assessment scheduling and operational planning.",
    area:"calendar",
    supportsSearch:true,
    supportsFiltering:true,
    supportsSavedViews:true,
},

{
    id:"notifications",
    title:"Notifications",
    description:"Alerts, automation events, and workflow notifications.",
    area:"notifications",
    supportsSearch:true,
    supportsFiltering:true,
    supportsSavedViews:true,
},

]


export function getWorkspaceDefinition(
    id:string,
){

    return enterpriseWorkspaceRegistry.find(
        workspace =>
            workspace.id===id,
    )

}
