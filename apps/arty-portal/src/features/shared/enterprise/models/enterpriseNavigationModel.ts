export type NavigationScope =
"provider"
|
"organization"
|
"shared"


export interface EnterpriseNavigationItem {

id:string

label:string

route:string

scope:NavigationScope

permission:string

}


export const enterpriseNavigationItems:

EnterpriseNavigationItem[]=[

{
id:"dashboard",
label:"Dashboard",
route:"/dashboard",
scope:"shared",
permission:"View",
},

{
id:"assessments",
label:"Assessments",
route:"/assessments",
scope:"shared",
permission:"View",
},

{
id:"organizations",
label:"Organizations",
route:"/organizations",
scope:"provider",
permission:"Provider",
},

{
id:"provider-operations",
label:"Provider Operations",
route:"/provider-operations",
scope:"provider",
permission:"Provider",
},

{
id:"artifacts",
label:"Artifacts / Evidence",
route:"/artifacts",
scope:"shared",
permission:"View",
},

{
id:"findings",
label:"Findings / POA&M",
route:"/compliance/compliance/findings",
scope:"shared",
permission:"View",
},

{
id:"tasks",
label:"Tasks / My Tasks",
route:"/compliance/tasks",
scope:"shared",
permission:"View",
},

{
id:"reporting",
label:"Reporting & Analytics",
route:"/reports",
scope:"shared",
permission:"View",
},

{
id:"notifications",
label:"Notifications",
route:"/notifications",
scope:"shared",
permission:"View",
},

]
