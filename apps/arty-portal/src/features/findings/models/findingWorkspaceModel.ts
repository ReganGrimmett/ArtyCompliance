export type FindingWorkspaceSummary = {

    totalFindings:number

    openFindings:number

    criticalFindings:number

    highRiskFindings:number

    overdueRemediations:number

    acceptedRiskItems:number

}



export type FindingWorkspacePreviewItem = {

    id:string

    title:string

    severity:string

    status:string

}



export type PoamMilestonePreviewItem = {

    id:string

    milestone:string

    status:string

    dueDate:string

}



export type FindingRiskSummaryPreview = {

    label:string

    value:number

}



export const findingWorkspacePreview:
FindingWorkspacePreviewItem[] =
[
    {
        id:"finding-1",
        title:"Sample finding",
        severity:"High",
        status:"Open",
    },
]



export const poamMilestonePreview:
PoamMilestonePreviewItem[] =
[
    {
        id:"milestone-1",
        milestone:"Remediation milestone",
        dueDate:"",
        status:"Planned",
    },
]



export const findingRiskSummaryPreview:
FindingRiskSummaryPreview[] =
[
    {
        label:"Critical",
        value:0,
    },
    {
        label:"High",
        value:0,
    },
]



export function findingRiskLabel(
summary:FindingWorkspaceSummary,
){

if(summary.criticalFindings > 0){

return "Critical risk requires attention"

}


if(summary.overdueRemediations > 0){

return "Remediation overdue"

}


return "Risk posture stable"

}
