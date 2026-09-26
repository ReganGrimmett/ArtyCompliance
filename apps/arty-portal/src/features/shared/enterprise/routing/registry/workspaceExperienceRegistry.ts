export interface WorkspaceExperienceDefinition {

id:string

route:string

label:string

scope:"shared"|"provider"|"organization"

permission:string

}


export const workspaceExperienceRegistry:

WorkspaceExperienceDefinition[]=[

{
id:"dashboard",
route:"/dashboard",
label:"Dashboard",
scope:"shared",
permission:"View",
},

{
id:"assessments",
route:"/assessments",
label:"Assessments",
scope:"shared",
permission:"View",
},

{
id:"organizations",
route:"/organizations",
label:"Organizations",
scope:"provider",
permission:"Provider",
},

{
id:"artifacts",
route:"/artifacts",
label:"Artifacts / Evidence",
scope:"shared",
permission:"View",
},

{
id:"findings",
route:"/compliance/compliance/findings",
label:"Findings / POA&M",
scope:"shared",
permission:"View",
},

{
id:"tasks",
route:"/compliance/tasks",
label:"Tasks / My Tasks",
scope:"shared",
permission:"View",
},

{
id:"provider-operations",
route:"/provider-operations",
label:"Provider Operations",
scope:"provider",
permission:"Provider",
},

{
id:"reports",
route:"/reports",
label:"Reporting & Analytics",
scope:"shared",
permission:"View",
},

{
id:"calendar",
route:"/calendar",
label:"Calendar",
scope:"shared",
permission:"View",
},

{
id:"notifications",
route:"/notifications",
label:"Notifications",
scope:"shared",
permission:"View",
},

]
