export type OrganizationRole =

"administrator"
|
"contributor"
|
"viewer"



export interface OrganizationRoleAssignment {

id:string

user:string

role:OrganizationRole

status:string

}



export const organizationRoleAssignments:

OrganizationRoleAssignment[]=[

{
id:"role-001",
user:"Security Officer",
role:"administrator",
status:"Active",
},

{
id:"role-002",
user:"System Owner",
role:"contributor",
status:"Active",
},

]



export interface EvidenceSubmission {

id:string

title:string

submittedBy:string

status:string

}



export const evidenceSubmissionPreview:

EvidenceSubmission[]=[

{
id:"evidence-001",
title:"Access Control Review",
submittedBy:"System Owner",
status:"Submitted",
},

{
id:"evidence-002",
title:"Configuration Review",
submittedBy:"Security Officer",
status:"Pending Review",
},

]



export interface OrganizationTaskOwnership {

id:string

task:string

owner:string

status:string

}



export const organizationTaskOwnershipPreview:

OrganizationTaskOwnership[]=[

{
id:"task-001",
task:"Complete evidence request",
owner:"Security Officer",
status:"Assigned",
},

{
id:"task-002",
task:"Review remediation update",
owner:"System Owner",
status:"In Progress",
},

]



export interface OrganizationAuditEntry {

id:string

action:string

actor:string

timestamp:string

}



export const organizationAuditPreview:

OrganizationAuditEntry[]=[

{
id:"audit-001",
action:"Role assigned",
actor:"Organization Administrator",
timestamp:"2026-08-25",
},

{
id:"audit-002",
action:"Evidence submitted",
actor:"System Owner",
timestamp:"2026-08-26",
},

]
