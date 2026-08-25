export interface POAMWorkspaceItem {

id:string

finding:string

milestone:string

dueDate:string

status:string

}


export const poamWorkspacePreview:

POAMWorkspaceItem[]=[

{
id:"poam-001",
finding:"Missing MFA Enforcement",
milestone:"Implement Conditional Access",
dueDate:"2026-12-15",
status:"In Progress",
},

{
id:"poam-002",
finding:"Logging Configuration Gap",
milestone:"Deploy Audit Policy",
dueDate:"2026-11-30",
status:"Planned",
},

]
