export type FindingSeverity =
"low"
|
"moderate"
|
"high"
|
"critical"


export type FindingStatus =
"open"
|
"remediation"
|
"verified"
|
"closed"


export interface FindingWorkspaceItem {

id:string

title:string

severity:FindingSeverity

status:FindingStatus

owner:string

assessment:string

}


export const findingWorkspacePreview:

FindingWorkspaceItem[]=[

{
id:"finding-001",
title:"Insufficient access review evidence",
severity:"high",
status:"remediation",
owner:"Security Team",
assessment:"CMMC Level 2 Assessment",
},

{
id:"finding-002",
title:"Configuration documentation gap",
severity:"moderate",
status:"open",
owner:"System Administrator",
assessment:"CMMC Level 2 Assessment",
},

]


export interface POAMMilestone {

id:string

findingId:string

milestone:string

dueDate:string

status:string

}


export const poamMilestonePreview:

POAMMilestone[]=[

{
id:"milestone-001",
findingId:"finding-001",
milestone:"Complete access review process",
dueDate:"2026-09-30",
status:"In Progress",
},

{
id:"milestone-002",
findingId:"finding-002",
milestone:"Update configuration documentation",
dueDate:"2026-10-15",
status:"Planned",
},

]


export interface RiskSummary {

label:string

value:string

}


export const findingRiskSummaryPreview:

RiskSummary[]=[

{
label:"Open Findings",
value:"14",
},

{
label:"Critical Findings",
value:"2",
},

{
label:"Remediation Progress",
value:"68%",
},

]
