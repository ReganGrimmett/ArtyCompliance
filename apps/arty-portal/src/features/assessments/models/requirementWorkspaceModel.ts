export interface AssessmentRequirement {

id:string

domain:string

control:string

objective:string

status:string

}


export const requirementWorkspacePreview:

AssessmentRequirement[]=[

{
id:"req-001",
domain:"Access Control",
control:"AC.L2-3.1.1",
objective:"Limit system access",
status:"Needs Evidence",
},

{
id:"req-002",
domain:"Audit",
control:"AU.L2-3.3.1",
objective:"Create audit records",
status:"Trending Met",
},

]
