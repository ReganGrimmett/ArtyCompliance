export type WorkspaceRouteScope =

"provider"
|
"organization"
|
"shared"



export interface WorkspaceRouteDefinition {

id:string

path:string

label:string

scope:WorkspaceRouteScope

permission:string

}



export const workspaceRouteDefinitions:

WorkspaceRouteDefinition[]=[

{
id:"dashboard",
path:"/dashboard",
label:"Dashboard",
scope:"shared",
permission:"View",
},

{
id:"assessments",
path:"/assessments",
label:"Assessments",
scope:"shared",
permission:"View",
},

{
id:"organizations",
path:"/organizations",
label:"Organizations",
scope:"provider",
permission:"Provider",
},

{
id:"provider-operations",
path:"/provider-operations",
label:"Provider Operations",
scope:"provider",
permission:"Provider",
},

{
id:"artifacts",
path:"/artifacts",
label:"Artifacts / Evidence",
scope:"shared",
permission:"View",
},

{
id:"findings",
path:"/compliance/compliance/findings",
label:"Findings / POA&M",
scope:"shared",
permission:"View",
},

{
id:"tasks",
path:"/compliance/tasks",
label:"Tasks / My Tasks",
scope:"shared",
permission:"View",
},

{
id:"reporting",
path:"/reports",
label:"Reporting & Analytics",
scope:"shared",
permission:"View",
},

{
id:"calendar",
path:"/calendar",
label:"Calendar",
scope:"shared",
permission:"View",
},

{
id:"notifications",
path:"/notifications",
label:"Notifications",
scope:"shared",
permission:"View",
},

]
